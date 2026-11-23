// Migrated from Scripts/SnowEffects.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System.Collections.Generic;

namespace SantaDrift {

// Fixed pools: particles remain in world space after leaving the skis.
public partial class SnowEffects : Node3D
{
    private const int Capacity=768;
    private struct Flake {public Vector3 Position,Velocity;public float Life,Duration,Size;public Color Color;public bool Spark;}
    private readonly Flake[] _flakes=new Flake[Capacity];
    private readonly Dictionary<Sleigh,float> _accumulator=new();
    private readonly Dictionary<Sleigh,int> _landings=new();
    private readonly RandomNumberGenerator _rng=new(){Seed=241225};
    private MultiMesh _snow,_sparks;
    private int _cursor;
    public int ActiveCount {get;private set;}
    public int SpawnedCount {get;private set;}
    // Marques dels patins a la neu: dues cintes per trineu que s'esborren soles al cap d'uns segons.
    private const int MarkCapacity=1600;private const float MarkFade=1.5f;
    private static float MarkLife=>Race.LowPower?3.5f:5f;
    private struct Mark {public Vector3 Center,Dir;public float Life,Width,Length;public bool Fresh;}
    private readonly Mark[] _marks=new Mark[MarkCapacity];
    private readonly Dictionary<Sleigh,(Vector3 L,Vector3 R)> _runners=new();
    private MultiMesh _tracks;private int _markCursor;
    public int MarkCount {get;private set;}
    public override void _Ready()
    {
        MultiMesh Pool(bool spark)
        {
            var material=Art.Material(Colors.White);material.VertexColorUseAsAlbedo=true;
            if(spark)material.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
            PrimitiveMesh mesh=spark?new BoxMesh {Size=new(.16f,.1f,.35f)}:new SphereMesh {Radius=.1f,Height=.2f,RadialSegments=6,Rings=3};mesh.Material=material;
            var multi=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=mesh,InstanceCount=Capacity};
            AddChild(new MultiMeshInstance3D {Multimesh=multi,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            for(int i=0;i<Capacity;i++)multi.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(Vector3.Zero),Vector3.Zero));
            return multi;
        }
        _snow=Pool(false);_sparks=Pool(true);
        var strip=new BoxMesh {Size=new(1,.04f,1)};strip.Material=Art.Material(new Color("8fb4cc"));
        _tracks=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=strip,InstanceCount=MarkCapacity};
        AddChild(new MultiMeshInstance3D {Multimesh=_tracks,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    public void Reset()
    {
        System.Array.Clear(_flakes,0,_flakes.Length);_accumulator.Clear();_trail.Clear();_landings.Clear();ActiveCount=SpawnedCount=0;_cursor=0;
        System.Array.Clear(_marks,0,_marks.Length);_runners.Clear();_tracks.Instances.Clear();MarkCount=0;_markCursor=0;
        for(int i=0;i<Capacity;i++){var hidden=new Transform3D(Basis.Identity.Scaled(Vector3.Zero),Vector3.Zero);_snow.SetInstanceTransform(i,hidden);_sparks.SetInstanceTransform(i,hidden);}
    }
    private void Emit(Sleigh s,bool burst=false,float fixedSide=0)
    {
        bool spark=!burst&&(s.DriftTier>0||s.Boost>0);
        int i=_cursor++%Capacity;float side=fixedSide!=0?fixedSide:_rng.Randf()<.5f?-1:1;
        // k: com més de pressa va el trineu, més lluny i més amunt salta la neu.
        float k=Mathf.Clamp(s.Speed/22,.45f,1.3f);
        var right=s.Basis.X;var point=s.Position+right*(side*.67f)-s.Forward*.8f+Vector3.Up*.18f;
        var color=spark?Sleigh.TierColor(s.DriftTier>0?s.DriftTier:System.Math.Max(1,s.BoostTier)):new Color("e2f5ff");
        _flakes[i]=new Flake {Position=point,Velocity=-s.Forward*_rng.RandfRange(1.5f,4.5f)*k+right*side*_rng.RandfRange(.5f,burst?4:2.4f)+Vector3.Up*_rng.RandfRange(burst?.6f:1.2f,burst?3:3.2f)*(burst?1:k),Life=.6f,Duration=.6f,Size=_rng.RandfRange(burst?.55f:.7f,burst?1.8f:1.5f),Color=color,Spark=spark};
        SpawnedCount++;
    }
    private readonly Dictionary<Sleigh,float> _trail=new();
    // Estela màgica d'espurnes daurades sota els rens quan volen.
    private void EmitTrail(Sleigh s)
    {
        int i=_cursor++%Capacity;float side=_rng.Randf()<.5f?-1:1;
        var right=s.Basis.X;
        var point=s.Position+s.Forward*_rng.RandfRange(1.6f,3.6f)+right*side*_rng.RandfRange(.2f,.9f)+Vector3.Up*(s.VisualLift+.35f);
        var color=_rng.Randf()<.7f?new Color("ffd782"):Colors.White;
        _flakes[i]=new Flake {Position=point,Velocity=-s.Forward*_rng.RandfRange(2,5)+Vector3.Up*_rng.RandfRange(-.6f,.4f),Life=.9f,Duration=.9f,Size=_rng.RandfRange(.35f,.8f),Color=color,Spark=true};
        SpawnedCount++;
    }
    private void MarkRunners(Sleigh s,bool touching)
    {
        if(!touching){_runners.Remove(s);return;}
        var right=s.Basis.X;var back=s.Position-s.Forward*.9f+Vector3.Up*.05f;
        Vector3 l=back-right*.67f,r=back+right*.67f;
        if(!_runners.TryGetValue(s,out var last)){_runners[s]=(l,r);return;}
        float step=s.Drifting?.8f:1.5f;
        if(l.DistanceTo(last.L)<step&&r.DistanceTo(last.R)<step)return;
        float width=s.Drifting?.42f:.16f;
        AddMark(last.L,l,width);AddMark(last.R,r,width);_runners[s]=(l,r);
    }
    private void AddMark(Vector3 from,Vector3 to,float width)
    {
        var delta=to-from;float length=delta.Length();if(length<.05f||length>6)return;
        _marks[_markCursor++%MarkCapacity]=new Mark {Center=(from+to)*.5f,Dir=delta/length,Life=MarkLife,Width=width,Length=length+.12f,Fresh=true};
    }
    public void Tick(float dt,Race race)
    {
        bool active=race.Started&&race.Countdown<=0&&!race.Finished;
        foreach(var s in race.Racers)
        {
            _landings.TryGetValue(s,out int landed);
            if(s.LandingCount>landed)for(int n=0;n<24;n++)Emit(s,true);
            _landings[s]=s.LandingCount;
            MarkRunners(s,active&&s.FinishTime<0&&!s.Airborne&&s.VisualLift<.12f&&s.Speed>1.5f&&(!Race.LowPower||s==race.Player));
            if(active&&s.FinishTime<0&&s.Flight>.25f)
            {
                _trail.TryGetValue(s,out float trailTimer);trailTimer+=dt*55*s.Flight;
                while(trailTimer>=1){EmitTrail(s);trailTimer--;}_trail[s]=trailTimer;
            }
            if(!active||s.FinishTime>=0||s.Airborne||s.Speed<2||s.Stun>0||s.Flight>.6f)continue;
            _accumulator.TryGetValue(s,out float timer);bool mine=s==race.Player;timer+=dt*(s.Drifting||s.Boost>0?100:(mine?60:35)+s.OffRoad*70)*Mathf.Clamp(s.Speed/15,0,1);
            while(timer>=1){if(mine){Emit(s,false,-1);Emit(s,false,1);}else Emit(s);if(s.Drifting)Emit(s,true);timer--;}_accumulator[s]=timer;
        }
        MarkCount=0;
        for(int i=0;i<MarkCapacity;i++)
        {
            var m=_marks[i];if(m.Life<=0)continue;
            bool fresh=m.Fresh;m.Fresh=false;m.Life-=dt;_marks[i]=m;
            if(m.Life<=0){_tracks.Instances.Remove(i);continue;}
            MarkCount++;
            if(!fresh&&m.Life>MarkFade)continue;
            float w=System.Math.Max(.01f,m.Width*Mathf.Clamp(m.Life/MarkFade,0,1));
            var x=Vector3.Up.Cross(m.Dir).Normalized();var y=m.Dir.Cross(x);
            _tracks.SetInstanceTransform(i,new Transform3D(new Basis(x*w,y,m.Dir*m.Length),m.Center));
        }
        ActiveCount=0;
        for(int i=0;i<Capacity;i++)
        {
            var f=_flakes[i];var hide=new Transform3D(Basis.Identity.Scaled(Vector3.Zero),Vector3.Zero);
            if(f.Life<=0){_snow.SetInstanceTransform(i,hide);_sparks.SetInstanceTransform(i,hide);continue;}
            f.Life-=dt;f.Velocity+=Vector3.Down*5*dt;f.Position+=f.Velocity*dt;_flakes[i]=f;
            float size=f.Size*Mathf.Clamp(f.Life/f.Duration,0,1);ActiveCount++;
            var transform=new Transform3D(Basis.Identity.Scaled(Vector3.One*size),f.Position);
            if(f.Spark){_sparks.SetInstanceTransform(i,transform);_sparks.SetInstanceColor(i,f.Color);_snow.SetInstanceTransform(i,hide);}
            else {_snow.SetInstanceTransform(i,transform);_snow.SetInstanceColor(i,f.Color);_sparks.SetInstanceTransform(i,hide);}
        }
    }
}

}
