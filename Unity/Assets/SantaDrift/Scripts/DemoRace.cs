using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;

namespace SantaDrift.UnityDemo
{
    public sealed class DemoRace : MonoBehaviour
    {
        public const int TotalLaps=3;
        public WinterPalette Palette;
        public PolarTrack Track {get;private set;}
        public readonly List<SleighRacer> Racers=new List<SleighRacer>();
        public readonly List<PresentPickup> Pickups=new List<PresentPickup>();
        public readonly List<PresentShot> Projectiles=new List<PresentShot>();
        public SleighRacer Player=>Racers[0];
        public bool Started,Paused,Finished,Autoplay,Muted;
        public float Elapsed,Countdown,MessageTime;
        public string Message="";
        public Camera FollowCamera {get;private set;}
        public int Place=>Player.FinishTime>=0?System.Array.IndexOf(Standings,Player)+1:1+Racers.Count(r=>r!=Player&&(r.FinishTime>=0||r.Progress>Player.Progress));
        public SleighRacer[] Standings=>Racers.OrderBy(r=>r.FinishTime<0?1:0).ThenBy(r=>r.FinishTime<0?-r.Progress:r.Score).ThenBy(r=>r.FinishTime).ToArray();
        private Transform dynamicRoot;
        private AudioSource audioSource;
        private RaceHud hud;
        private bool initialized,testMode;
        private float aiFireTimer,qaTimer;
        private void Start(){Initialize();}
        public void Initialize(bool testing=false)
        {
            if(initialized)return;initialized=true;testMode=testing;
            Track=new PolarTrack();
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.66f,.79f,.88f);RenderSettings.fogStartDistance=115;RenderSettings.fogEndDistance=290;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.66f,.76f,.87f);RenderSettings.ambientIntensity=1;
            var sun=new GameObject("Winter afternoon sun").AddComponent<Light>();sun.transform.SetParent(transform,false);sun.type=LightType.Directional;sun.color=new Color(1,.91f,.78f);sun.intensity=1.15f;sun.transform.rotation=Quaternion.Euler(38,-32,0);sun.shadows=LightShadows.Soft;sun.shadowBias=.06f;
            var world=new GameObject("Polar Sprint · scenery").transform;world.SetParent(transform,false);WinterWorld.Build(world,Track,Palette);
            dynamicRoot=new GameObject("Race objects").transform;dynamicRoot.SetParent(transform,false);
            string[] names={"Tu","Neus","Nicolau","Espurna"};Material[] paints={Palette.Red,Palette.Teal,Palette.Purple,Palette.Orange};
            for(int i=0;i<4;i++)Racers.Add(new SleighRacer(dynamicRoot,names[i],i==0,paints[i],Palette));
            FollowCamera=new GameObject("Santa Drift Camera").AddComponent<Camera>();FollowCamera.transform.SetParent(transform,false);FollowCamera.fieldOfView=65;FollowCamera.nearClipPlane=.2f;FollowCamera.farClipPlane=340;FollowCamera.backgroundColor=new Color(.66f,.79f,.88f);FollowCamera.clearFlags=CameraClearFlags.SolidColor;
            FollowCamera.gameObject.AddComponent<AudioListener>();audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.volume=.25f;
            if(!testing)
            {
                hud=new GameObject("Santa Drift UI").AddComponent<RaceHud>();hud.Race=this;
                BuildSnowfall();
            }
            ResetRace();
            if(Application.absoluteURL.Contains("autoplay=1")){Autoplay=true;Begin();}
        }
        private void BuildSnowfall()
        {
            var go=new GameObject("Light snowfall");go.transform.SetParent(FollowCamera.transform,false);go.transform.localPosition=new Vector3(0,10,18);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.startLifetime=5;main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.035f,.09f);main.maxParticles=350;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(45,12,45);
            var emission=ps.emission;emission.rateOverTime=55;var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=.25f;velocity.y=-2.5f;velocity.z=.3f;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=Palette.Particle;renderer.shadowCastingMode=ShadowCastingMode.Off;ps.Play();
        }
        public void ResetRace()
        {
            foreach(var shot in Projectiles)WinterArt.Kill(shot.Visual.gameObject);Projectiles.Clear();
            foreach(var pickup in Pickups)WinterArt.Kill(pickup.Visual.gameObject);Pickups.Clear();
            for(int i=0;i<Racers.Count;i++)
            {
                int grid=i==0?3:i-1;
                Racers[i].Reset(Track,Track.Advance(0,-7-grid/2*8.5f),grid%2==0?-2.8f:2.8f);
            }
            for(int i=0;i<22;i++){float t=.12f+i*.038f;SpawnPickup(Track.Surface(t,i%2==0?-5:5),false,i%3==0?2:1);}
            Elapsed=0;Countdown=3;Started=Finished=Paused=false;MessageTime=0;aiFireTimer=2.6f;
            FollowCamera.transform.position=Player.Position-Player.Forward*10+Vector3.up*5.4f;FollowCamera.transform.LookAt(Player.Position+Player.Forward*6+Vector3.up);
        }
        public void Begin(){if(Finished)ResetRace();Started=true;Paused=false;}
        public void Toast(string text,float seconds){Message=text;MessageTime=seconds;}
        public void Play(AudioClip clip){if(!testMode&&!Muted&&clip)audioSource.PlayOneShot(clip);}
        private void Update()
        {
            if(!initialized)return;
            if(Input.GetKeyDown(KeyCode.Return)&&(!Started||Finished))Begin();
            if(Input.GetKeyDown(KeyCode.Escape)&&Started&&!Finished)Paused=!Paused;
            if(Input.GetKeyDown(KeyCode.M))Muted=!Muted;
            if(Started&&Countdown<=0&&!Paused&&!Finished)
            {
                if(Input.GetKeyDown(KeyCode.E))ThrowGift(Player);
                if(Input.GetKeyDown(KeyCode.R)&&Player.FinishTime<0){Player.Warp(Track);Toast("TRINEU RECOL·LOCAT",1);}
            }
            qaTimer+=Time.unscaledDeltaTime;if(qaTimer>.2f){qaTimer=0;WebBridge.Publish(this);}
        }
        private void FixedUpdate(){if(initialized)Step(Time.fixedDeltaTime,DriveControl.Keyboard());}
        public void Step(float dt,DriveControl playerInput)
        {
            if(Paused||!Started||Finished)return;
            MessageTime=Mathf.Max(0,MessageTime-dt);Countdown-=dt;if(Countdown>0)return;
            Elapsed+=dt;
            int substeps=Mathf.Max(1,Mathf.CeilToInt(dt*120));float step=dt/substeps;
            for(int sub=0;sub<substeps;sub++)
            {
                foreach(var racer in Racers)racer.Tick(step,racer.Player&&!Autoplay?playerInput:racer.AiControl(Track),this);
                SolveContacts();
            }
            for(int i=Projectiles.Count-1;i>=0;i--)if(!Projectiles[i].Tick(dt,this)){WinterArt.Kill(Projectiles[i].Visual.gameObject);Projectiles.RemoveAt(i);}
            for(int i=Pickups.Count-1;i>=0;i--)if(!Pickups[i].Tick(dt,this)){WinterArt.Kill(Pickups[i].Visual.gameObject);Pickups.RemoveAt(i);}
            aiFireTimer-=dt;
            if(aiFireTimer<=0)
            {
                aiFireTimer=3.7f;
                foreach(var racer in Racers.Where(r=>!r.Player&&r.Cargo>5))
                    if(Racers.Any(other=>other!=racer&&other.FinishTime<0&&Vector3.Distance(other.Position,racer.Position)<25&&Vector3.Dot((other.Position-racer.Position).normalized,racer.Forward)>.97f))ThrowGift(racer);
            }
            if(Racers.All(r=>r.FinishTime>=0)){Finished=true;Toast("REPARTIMENT COMPLETAT!",6);}
        }
        private void LateUpdate()
        {
            if(!initialized)return;float dt=Time.unscaledDeltaTime;
            Vector3 desired=Player.Position-Player.Forward*(10+Player.Speed*.045f)+Vector3.up*5.4f;
            FollowCamera.transform.position=Vector3.Lerp(FollowCamera.transform.position,desired,1-Mathf.Exp(-5*dt));
            FollowCamera.transform.LookAt(Player.Position+Player.Forward*7+Vector3.up*1.1f);
            FollowCamera.fieldOfView=Mathf.Lerp(FollowCamera.fieldOfView,Player.Boost>0?76:65,dt*4);
        }
        public bool ThrowGift(SleighRacer owner)
        {
            if(!Started||Countdown>0||Paused||owner.FinishTime>=0||owner.Stun>0||owner.Cargo<=0||Projectiles.Any(s=>s.Owner==owner&&s.Age<.45f))return false;
            owner.SetCargo(owner.Cargo-1);owner.Shots++;
            var visual=WinterArt.Present(dynamicRoot,owner.Position+owner.Forward*5+Vector3.up*.9f,.65f,owner.Paint,Palette);
            Projectiles.Add(new PresentShot {Owner=owner,Visual=visual,Direction=(owner.Forward+Vector3.up*Track.Forward(owner.T).y).normalized,Speed=38+owner.Speed*.4f});
            if(owner.Player)Play(Palette.Throw);return true;
        }
        public bool Impact(SleighRacer target,SleighRacer attacker)
        {
            if(!target.Hit())return false;int lost=Mathf.Min(3,target.Cargo);target.SetCargo(target.Cargo-lost);attacker.Hits++;
            for(int i=0;i<lost;i++)
            {
                Vector3 at=target.Position+Track.Forward(target.T)*(4+i*.7f)+Track.Right(target.T)*(i-1)*1.7f;
                SpawnPickup(Track.Ground(at),true,1);
            }
            if(attacker.Player){Toast("IMPACTE! · REGALS A LA NEU",1.4f);Play(Palette.Hit);}
            if(target.Player){Toast("T'HAN TOCAT! −"+lost+" REGALS",1.4f);Play(Palette.Hit);}
            return true;
        }
        public PresentPickup SpawnPickup(Vector3 at,bool dropped,int amount)
        {
            var pickup=new PresentPickup {Ground=at,Dropped=dropped,Amount=amount,Visual=WinterArt.Present(dynamicRoot,at+Vector3.up*.8f,dropped?.56f:.75f,dropped?Palette.Gold:Palette.Teal,Palette)};
            Pickups.Add(pickup);return pickup;
        }
        private void SolveContacts()
        {
            for(int i=0;i<Racers.Count;i++)for(int j=i+1;j<Racers.Count;j++)
            {
                var a=Racers[i];var b=Racers[j];if(a.FinishTime>=0||b.FinishTime>=0||Mathf.Abs(a.Position.y-b.Position.y)>2||Vector3.Distance(a.Position,b.Position)>7)continue;
                Vector3 a0=a.Position-a.Forward*.7f,a1=a.Position+a.Forward*3.5f,b0=b.Position-b.Forward*.7f,b1=b.Position+b.Forward*3.5f;
                Vector3 pa=(a0+a1)*.5f,pb=(b0+b1)*.5f;
                for(int k=0;k<3;k++){pa=Closest(a0,a1,pb);pb=Closest(b0,b1,pa);}
                Vector3 delta=pb-pa;delta.y=0;float distance=delta.magnitude;if(distance>=1.75f)continue;
                Vector3 normal=distance>.001f?delta/distance:Track.Right(a.T);
                float penetration=1.75f-distance;a.Position-=normal*penetration*.51f;b.Position+=normal*penetration*.51f;
                float closing=Vector3.Dot(a.Velocity-b.Velocity,normal);
                if(closing>0)
                {
                    a.Bump-=normal*closing*.5f;b.Bump+=normal*closing*.5f;
                    a.Speed=Mathf.Max(0,a.Speed-closing*.25f);b.Speed=Mathf.Min(35,b.Speed+closing*.18f);
                }
                a.Root.position=a.Position;b.Root.position=b.Position;
            }
        }
        private static Vector3 Closest(Vector3 a,Vector3 b,Vector3 p)=>a+(b-a)*Mathf.Clamp01(Vector3.Dot(p-a,b-a)/Mathf.Max(.001f,(b-a).sqrMagnitude));
        private void OnDestroy(){if(hud)WinterArt.Kill(hud.gameObject);}
    }
    public sealed class PresentShot
    {
        public Transform Visual;public SleighRacer Owner;public Vector3 Direction;public float Speed,Age;
        public bool Tick(float dt,DemoRace race)
        {
            Age+=dt;Vector3 before=Visual.position;Visual.position+=Direction*Speed*dt;Visual.Rotate(new Vector3(115,200,0)*dt,Space.Self);
            Vector3 line=Visual.position-before;
            foreach(var target in race.Racers)
            {
                if(target==Owner||target.FinishTime>=0||target.Immunity>0)continue;
                Vector3 center=target.Position+Vector3.up*.9f;
                float u=Mathf.Clamp01(Vector3.Dot(center-before,line)/Mathf.Max(.001f,line.sqrMagnitude));
                if(Vector3.Distance(center,before+line*u)<1.5f){race.Impact(target,Owner);return false;}
            }
            return Age<3;
        }
    }
    public sealed class PresentPickup
    {
        public Transform Visual;public Vector3 Ground;public bool Dropped;public int Amount;public float Age;
        public bool TryCollect(SleighRacer racer,DemoRace race)
        {
            if(Dropped&&Age<.65f||racer.FinishTime>=0||Vector3.Distance(racer.Position,Ground)>1.8f)return false;
            racer.SetCargo(racer.Cargo+Amount);if(racer.Player){race.Toast("+"+Amount+" REGALS!",.8f);race.Play(race.Palette.Bell);}return true;
        }
        public bool Tick(float dt,DemoRace race)
        {
            Age+=dt;Visual.position=Ground+Vector3.up*(.8f+Mathf.Sin(Age*3+Ground.x)*.13f);Visual.Rotate(Vector3.up*80*dt,Space.World);
            foreach(var racer in race.Racers)if(TryCollect(racer,race))return false;
            return !Dropped||Age<25;
        }
    }
}
