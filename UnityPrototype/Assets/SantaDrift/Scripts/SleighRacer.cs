using UnityEngine;
using System.Collections.Generic;

namespace SantaDrift.UnityDemo
{
    public sealed class SleighRacer
    {
        public readonly Transform Root,Model;
        public readonly string Name;
        public readonly bool Player;
        public readonly Material Paint;
        public Vector3 Position,Velocity,Bump;
        public float Heading,Speed,T,Progress,Stun,Immunity,Boost,Charge,FinishTime=-1;
        public int Cargo=20,Delivered,Laps,NextGate=1,BoostLevel,Shots,Hits;
        public bool Drifting;
        public int DriftLevel=>!Drifting?0:Charge>=2.4f?3:Charge>=1.5f?2:Charge>=.75f?1:0;
        public float Score=>FinishTime-Delivered;
        public Vector3 Forward=>Quaternion.Euler(0,Heading,0)*Vector3.forward;
        private float steer,driftSide,padCooldown,phase;
        private int shownCargo=-1;
        private readonly Transform cargoRoot;
        private readonly List<Transform> legs=new List<Transform>();
        private readonly List<GameObject> sparks=new List<GameObject>();
        private readonly ParticleSystem snow;
        private readonly WinterPalette palette;
        public SleighRacer(Transform parent,string name,bool player,Material paint,WinterPalette p)
        {
            Name=name;Player=player;Paint=paint;palette=p;
            Root=new GameObject(name+" · sleigh").transform;Root.SetParent(parent,false);
            Model=new GameObject("Body and driver").transform;Model.SetParent(Root,false);
            BuildBody();
            cargoRoot=new GameObject("Delivery presents").transform;cargoRoot.SetParent(Model,false);
            BuildAnimals();
            foreach(float x in new[]{-.67f,.67f})sparks.Add(WinterArt.Ball(Root,"Drift spark",new Vector3(x,.18f,-1.15f),Vector3.one*.22f,p.Ice));
            var emitter=new GameObject("Runner snow");emitter.transform.SetParent(Root,false);emitter.transform.localPosition=new Vector3(0,.15f,-1.1f);emitter.transform.localRotation=Quaternion.Euler(-25,180,0);
            snow=emitter.AddComponent<ParticleSystem>();snow.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=snow.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.25f,.65f);main.startSpeed=new ParticleSystem.MinMaxCurve(1,3);
            main.startSize=new ParticleSystem.MinMaxCurve(.06f,.2f);main.startColor=Color.white;main.maxParticles=100;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.6f;
            var emission=snow.emission;emission.rateOverTime=0;var shape=snow.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(1.2f,.05f,.05f);
            var renderer=snow.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=p.Particle;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(Application.isPlaying)snow.Play();
        }
        public void Reset(PolarTrack track,float angle,float lane)
        {
            Position=track.Surface(angle,lane);Heading=track.Rotation(angle).eulerAngles.y;T=angle;Velocity=Bump=Vector3.zero;
            Speed=Stun=Immunity=Boost=Charge=padCooldown=steer=0;Drifting=false;Laps=0;NextGate=1;Cargo=20;Delivered=0;FinishTime=-1;BoostLevel=Shots=Hits=0;
            Progress=-Mathf.Repeat(-angle,1);Root.SetPositionAndRotation(Position,Quaternion.Euler(0,Heading,0));UpdateCargo();
            snow.Clear();Animate(0);
        }
        public DriveControl AiControl(PolarTrack track)
        {
            float look=track.Advance(T,9+Speed*.28f);Vector3 desired=track.Surface(look,Mathf.Sin(T*18+Name.Length)*1.9f)-Position;desired.y=0;
            float target=Mathf.Atan2(desired.x,desired.z)*Mathf.Rad2Deg;
            float error=Mathf.DeltaAngle(Heading,target);
            return new DriveControl(Mathf.Clamp(error/32,-1,1),true,Mathf.Abs(error)>42&&Speed>17,false);
        }
        public void Tick(float dt,DriveControl input,DemoRace race)
        {
            if(FinishTime>=0){Animate(dt);return;}
            float previousT=T;
            Stun=Mathf.Max(0,Stun-dt);Immunity=Mathf.Max(0,Immunity-dt);Boost=Mathf.Max(0,Boost-dt);padCooldown=Mathf.Max(0,padCooldown-dt);
            if(Boost<=0)BoostLevel=0;
            steer=Mathf.MoveTowards(steer,input.Steer,dt*(input.Steer==0?8:5));
            bool wants=input.Drift&&Speed>7&&Stun<=0;
            if(wants&&!Drifting&&Mathf.Abs(steer)>.1f){Drifting=true;driftSide=Mathf.Sign(steer);}
            if(Drifting&&!wants)
            {
                int level=DriftLevel;
                if(!input.Drift&&Stun<=0&&Speed>7&&level>0)
                {
                    Boost=Mathf.Max(Boost,level==3?1.8f:level==2?1.2f:.7f);BoostLevel=level;
                    if(Player){race.Toast(level==3?"SUPERDERRAPATGE!":level==2?"IMPULS DAURAT!":"IMPULS BLAU!",1);race.Play(palette.Boost);}
                }
                Drifting=false;Charge=0;
            }
            if(Drifting)Charge=Mathf.Min(2.4f,Charge+dt);
            float limit=Boost>0?BoostLevel==3?38:BoostLevel==2?35:32:24;
            float lane=race.Track.Lane(Position,T);if(Mathf.Abs(lane)>PolarTrack.HalfWidth)limit=Mathf.Min(limit,15);
            float acceleration=input.Brake?-25:input.Accelerate?13:-5;
            if(Boost>0)acceleration=32;
            if(Stun>0){Speed=0;acceleration=0;Drifting=false;Charge=0;}
            Speed=Mathf.Clamp(Speed+acceleration*dt,0,limit);
            Heading+=(Drifting?steer*.72f+driftSide*.42f:steer)*72*Mathf.Clamp01(Speed/10)*dt;
            Velocity=Vector3.Lerp(Velocity,Forward*Speed,1-Mathf.Exp(-(Drifting?3.2f:10)*dt));
            Position+=(Velocity+Bump)*dt;Bump*=Mathf.Exp(-5*dt);
            T=race.Track.Nearest(Position);lane=race.Track.Lane(Position,T);
            if(Mathf.Abs(lane)>PolarTrack.HalfWidth+1.8f)
            {
                Vector3 center=race.Track.Point(T);Position=center+race.Track.Right(T)*Mathf.Sign(lane)*(PolarTrack.HalfWidth+1.8f);
                Vector3 normal=race.Track.Right(T)*Mathf.Sign(lane);Velocity-=normal*Mathf.Max(0,Vector3.Dot(Velocity,normal));Speed*=Mathf.Pow(.98f,dt*120);
            }
            Position.y=race.Track.Point(T).y;
            if(padCooldown<=0&&Mathf.Abs(lane+5)<2)
                foreach(float pad in new[]{.21f,.58f,.83f})
                    if(Mathf.Abs(Mathf.DeltaAngle(T*360,pad*360))<3.5f){Boost=Mathf.Max(Boost,1);BoostLevel=Mathf.Max(1,BoostLevel);padCooldown=2;if(Player)race.Toast("IMPULS DE GEL!",.8f);}
            int gate=NextGate%4;float target=gate*.25f;
            float travelled=Mathf.Repeat(T-previousT,1),untilGate=Mathf.Repeat(target-previousT,1);
            if(travelled>0&&travelled<.1f&&untilGate<=travelled&&Vector3.Dot(Velocity,race.Track.Forward(T))>1)
            {
                NextGate++;
                if(gate==0&&++Laps==DemoRace.TotalLaps){FinishTime=race.Elapsed;Delivered=Cargo;Speed=Boost=Charge=0;Velocity=Vector3.zero;Drifting=false;if(Player)race.Play(palette.Bell);}
            }
            float last=(NextGate-1)*.25f;
            Progress=last+Mathf.Clamp(Mathf.DeltaAngle(Mathf.Repeat(last,1)*360,T*360)/360,-.1f,.25f);
            Root.SetPositionAndRotation(Position,Quaternion.Euler(0,Heading,0));Animate(dt);
        }
        public bool Hit()
        {
            if(Immunity>0||FinishTime>=0)return false;
            Immunity=2.7f;Stun=1;Boost=Charge=0;Speed=0;Velocity=Vector3.zero;Drifting=false;return true;
        }
        public void SetCargo(int value){Cargo=Mathf.Max(0,value);UpdateCargo();}
        public void Warp(PolarTrack track){Position=track.Surface(T);Heading=track.Rotation(T).eulerAngles.y;Velocity=Bump=Vector3.zero;Speed=Boost=Charge=0;Drifting=false;}
        private void UpdateCargo()
        {
            if(shownCargo==Cargo)return;shownCargo=Cargo;
            for(int i=cargoRoot.childCount-1;i>=0;i--)WinterArt.Kill(cargoRoot.GetChild(i).gameObject);
            for(int i=0;i<Mathf.Min(8,(Cargo+2)/3);i++)WinterArt.Present(cargoRoot,new Vector3((i%2-.5f)*.51f,.95f+i/4*.42f,-.56f-(i/2%2)*.43f),.42f,i%2==0?palette.Teal:palette.Red,palette);
        }
        private void Animate(float dt)
        {
            phase+=dt*Speed*1.2f;
            Model.localRotation=Quaternion.Euler(0,Drifting?-driftSide*12:0,Drifting?-driftSide*7:0);
            Model.localPosition=Vector3.up*Mathf.Sin(phase)*Mathf.Min(Speed/20,1)*.025f;
            foreach(var leg in legs)leg.localRotation=Quaternion.Euler(Mathf.Sin(phase+leg.GetSiblingIndex()%2*Mathf.PI)*Mathf.Min(Speed/15,1)*23,0,0);
            var emission=snow.emission;emission.rateOverTime=Stun>0?0:Drifting?85:Speed>5?22:0;
            foreach(var spark in sparks)
            {
                spark.SetActive(DriftLevel>0||Boost>0);spark.GetComponent<Renderer>().sharedMaterial=(DriftLevel>0?DriftLevel:BoostLevel)>=3?palette.Red:(DriftLevel>0?DriftLevel:BoostLevel)==2?palette.Gold:palette.Ice;
                spark.transform.localScale=Vector3.one*(.17f+DriftLevel*.06f);
            }
        }
        private void BuildBody()
        {
            WinterArt.Box(Model,"Sleigh hull",new Vector3(0,.45f,0),new Vector3(1.5f,.35f,2.35f),Paint);
            WinterArt.Box(Model,"Rear seat",new Vector3(0,.85f,-1),new Vector3(1.5f,.65f,.2f),Paint);
            foreach(float x in new[]{-.75f,.75f})
            {
                WinterArt.Box(Model,"Side wall",new Vector3(x,.72f,-.1f),new Vector3(.14f,.6f,1.95f),Paint);
                WinterArt.Box(Model,"Gold trim",new Vector3(x,.99f,-.1f),new Vector3(.17f,.08f,2),palette.Gold);
                WinterArt.Box(Model,"Runner",new Vector3(x*.85f,.12f,0),new Vector3(.12f,.12f,3),palette.Gold);
                var nose=WinterArt.Box(Model,"Curled runner",new Vector3(x*.85f,.3f,1.45f),new Vector3(.12f,.5f,.12f),palette.Gold);nose.transform.localRotation=Quaternion.Euler(30,0,0);
            }
            WinterArt.Ball(Model,"Santa coat",new Vector3(0,1.04f,.15f),new Vector3(.85f,.85f,.75f),palette.Red);
            WinterArt.Box(Model,"Santa belt",new Vector3(0,1.01f,.49f),new Vector3(.7f,.12f,.1f),palette.Dark);
            WinterArt.Box(Model,"Buckle",new Vector3(0,1.01f,.56f),new Vector3(.14f,.14f,.06f),palette.Gold);
            WinterArt.Ball(Model,"Santa face",new Vector3(0,1.66f,.16f),Vector3.one*.56f,palette.Skin);
            WinterArt.Ball(Model,"Snow white beard",new Vector3(0,1.48f,.4f),new Vector3(.52f,.55f,.24f),palette.White);
            foreach(float x in new[]{-.1f,.1f})WinterArt.Ball(Model,"Eye",new Vector3(x,1.72f,.42f),Vector3.one*.065f,palette.Dark);
            WinterArt.MeshObject(Model,"Santa hat",WinterArt.ConeMesh(),new Vector3(0,1.86f,.16f),new Vector3(.3f,.58f,.3f),palette.Red);
            WinterArt.Box(Model,"Hat fur",new Vector3(0,1.86f,.16f),new Vector3(.6f,.1f,.52f),palette.White);
            WinterArt.Ball(Model,"Pom pom",new Vector3(0,2.44f,.16f),Vector3.one*.18f,palette.White);
            foreach(float x in new[]{-.43f,.43f})
            {
                WinterArt.Box(Model,"Arm",new Vector3(x,1.17f,.43f),new Vector3(.22f,.23f,.65f),palette.Red);
                WinterArt.Ball(Model,"Mitten",new Vector3(x,1.17f,.77f),Vector3.one*.22f,palette.White);
            }
        }
        private void BuildAnimals()
        {
            foreach(float x in new[]{-.67f,.67f})
            {
                var animal=new GameObject("Reindeer").transform;animal.SetParent(Root,false);animal.localPosition=new Vector3(x,0,2.95f);
                WinterArt.Ball(animal,"Body",new Vector3(0,.95f,0),new Vector3(.6f,.8f,1.35f),palette.Wood);
                WinterArt.Ball(animal,"Chest",new Vector3(0,.95f,.43f),new Vector3(.55f,.65f,.3f),palette.Skin);
                WinterArt.Box(animal,"Harness",new Vector3(0,1,.24f),new Vector3(.66f,.18f,.15f),Paint);
                WinterArt.Ball(animal,"Neck",new Vector3(0,1.21f,.5f),new Vector3(.4f,.75f,.42f),palette.Wood);
                WinterArt.Ball(animal,"Head",new Vector3(0,1.53f,.7f),new Vector3(.42f,.48f,.55f),palette.Wood);
                WinterArt.Ball(animal,"Muzzle",new Vector3(0,1.45f,1.02f),new Vector3(.37f,.3f,.5f),palette.Skin);
                WinterArt.Ball(animal,"Nose",new Vector3(0,1.5f,1.26f),Vector3.one*.18f,x<0?palette.Red:palette.Dark);
                foreach(float side in new[]{-1f,1f})
                {
                    WinterArt.Ball(animal,"Eye",new Vector3(side*.2f,1.61f,.85f),Vector3.one*.07f,palette.Dark);
                    WinterArt.Rod(animal,new Vector3(side*.13f,1.7f,.64f),new Vector3(side*.3f,2.28f,.59f),.065f,palette.Gold);
                    WinterArt.Rod(animal,new Vector3(side*.23f,2.05f,.62f),new Vector3(side*.48f,2.19f,.78f),.05f,palette.Gold);
                    WinterArt.Rod(animal,new Vector3(side*.3f,2.23f,.59f),new Vector3(side*.44f,2.48f,.53f),.045f,palette.Gold);
                    for(int n=0;n<2;n++)
                    {
                        var leg=new GameObject("Leg").transform;leg.SetParent(animal,false);leg.localPosition=new Vector3(side*.22f,.77f,n==0?-.4f:.35f);legs.Add(leg);
                        WinterArt.Box(leg,"Shin",new Vector3(0,-.32f,0),new Vector3(.1f,.64f,.11f),palette.Wood);
                        WinterArt.Box(leg,"Hoof",new Vector3(0,-.67f,.03f),new Vector3(.16f,.14f,.22f),palette.Dark);
                    }
                }
                WinterArt.Rod(Root,new Vector3(x,.5f,1.25f),new Vector3(x,1.05f,3),.045f,palette.Gold);
                WinterArt.Rod(Root,new Vector3(x*.65f,1.16f,.77f),new Vector3(x,1.2f,3.15f),.025f,palette.Dark);
            }
        }
    }
}
