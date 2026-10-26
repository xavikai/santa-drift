// Dust Runners: els dos motors que estiren la nau (abans, els animals del trineu).
using Godot;
using System.Collections.Generic;
namespace SantaDrift {

// Two hovering engines tow the cockpit, facing local -Z.
// Dogs=false: turbines bessones (escapament taronja). Dogs=true: reactors de plasma (blau).
public partial class DraftTeam : Node3D
{
    public bool Dogs;
    public Color HarnessColor=Art.Red;
    public int AnimalCount=>_engines.Count;
    private float _phase;
    private readonly List<(Node3D root,Node3D flame,Node3D intake)> _engines=new();
    public override void _Ready()=>Build();
    public void SetStyle(bool dogs,Color paint)
    {
        if(Dogs==dogs&&HarnessColor==paint&&AnimalCount==2)return;
        Dogs=dogs;HarnessColor=paint;Build();
    }
    private void Build()
    {
        foreach(var c in GetChildren()){RemoveChild(c);c.QueueFree();}_engines.Clear();
        for(int i=0;i<2;i++)BuildEngine(i);
        // Cables de remolc des de la cabina fins a cada motor.
        foreach(float x in new[]{-.95f,.95f})
        {
            Art.Rod(this,new(x*.35f,.75f,-1.3f),new(x,1.0f,-2.1f),.05f,Art.DarkMetal);
            Art.Rod(this,new(x*.3f,.55f,-1.4f),new(x,.85f,-2.1f),.035f,HarnessColor);
        }
        // Travessa rígida entre els dos motors.
        Art.Rod(this,new(-.95f,1.05f,-2.65f),new(.95f,1.05f,-2.65f),.09f,Art.Metal);
    }
    private void BuildEngine(int index)
    {
        float x=index==0?-.95f:.95f;
        var root=new Node3D {Name=$"Motor{index+1}",Position=new(x,1.05f,-3.0f)};AddChild(root);
        Color body=Dogs?new("3b4256"):new("5b5047");
        if(Dogs)
        {
            // Reactor de plasma: cos quadrat amb nucli blau.
            Art.Box(root,Vector3.Zero,new(.7f,.62f,2.0f),body);
            Art.Box(root,new(0,.36f,.1f),new(.5f,.1f,1.6f),HarnessColor);
            var core=Art.Box(root,new(0,0,-.2f),new(.74f,.18f,1.2f),new("5cc8ff"),true);
            ((StandardMaterial3D)core.MaterialOverride).EmissionEnergyMultiplier=1.6f;
        }
        else
        {
            // Turbina: cilindre llarg, morro d'admissió i aletes.
            var shell=Art.Mesh(root,new CylinderMesh{TopRadius=.38f,BottomRadius=.32f,Height=2.1f,RadialSegments=12},Vector3.Zero,body);
            shell.RotationDegrees=new(90,0,0);
            var band=Art.Mesh(root,new CylinderMesh{TopRadius=.4f,BottomRadius=.4f,Height=.35f,RadialSegments=12},new(0,0,-.35f),HarnessColor);
            band.RotationDegrees=new(90,0,0);
            Art.Box(root,new(0,.42f,.5f),new(.06f,.4f,.7f),HarnessColor);
        }
        foreach(int s in new[]{-1,1}){var fin=Art.Box(root,new(s*.4f,-.1f,.6f),new(.35f,.05f,.6f),Art.DarkMetal);fin.RotationDegrees=new(0,0,s*-20);}
        // Admissió frontal i flama posterior (s'animen amb la velocitat).
        var intake=new Node3D{Position=new(0,0,-1.08f)};root.AddChild(intake);
        Art.Mesh(intake,new TorusMesh{InnerRadius=.24f,OuterRadius=.34f,Rings=16,RingSegments=6},Vector3.Zero,Art.Metal).RotationDegrees=new(90,0,0);
        var fan=Art.Box(intake,new(0,0,.05f),new(.5f,.06f,.04f),Art.DarkMetal);
        Art.Box(intake,new(0,0,.05f),new(.06f,.5f,.04f),Art.DarkMetal);
        var flame=new Node3D{Position=new(0,0,1.15f)};root.AddChild(flame);
        var glow=Art.Mesh(flame,new CylinderMesh{TopRadius=0,BottomRadius=.26f,Height=1,RadialSegments=10},new(0,0,.5f),Dogs?new("63d4ff"):new("ff8a3d"),true);
        glow.RotationDegrees=new(90,0,0);
        ((StandardMaterial3D)glow.MaterialOverride).EmissionEnergyMultiplier=2.4f;
        glow.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        _engines.Add((root,flame,intake));
    }
    public void Animate(float dt,float speed,bool airborne,bool stopped)
    {
        float strength=stopped?0:Mathf.Clamp(speed/8,0,1);
        _phase+=dt*(4+speed*.4f);
        for(int i=0;i<_engines.Count;i++)
        {
            var rig=_engines[i];float phase=_phase+i*1.3f;
            // Els motors suren i es balancegen lleugerament, cadascun al seu ritme.
            rig.root.Position=new(i==0?-.95f:.95f,1.05f+Mathf.Sin(phase*1.7f)*.06f+(airborne?.15f:0),-3.0f);
            rig.root.Rotation=new(airborne?-.12f:0,0,Mathf.Sin(phase)*.05f);
            float flicker=.55f+strength*(.8f+Mathf.Sin(phase*9)*.15f);
            rig.flame.Scale=new(.8f+strength*.3f,.8f+strength*.3f,flicker*1.6f);
            rig.intake.Rotation=new(0,0,_phase*3);
        }
    }
}

}
