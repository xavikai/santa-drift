// Migrated from Scripts/DraftTeam.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System.Collections.Generic;
namespace SantaDrift {

// Two articulated animals pull the sleigh, facing local -Z.
public partial class DraftTeam : Node3D
{
    // 0 = rens, 1 = huskies, 2 = camells. Els animals nous van a continuació.
    public int Kind;
    private bool Dogs=>Kind==1;
    private bool Camels=>Kind==2;
    public Color HarnessColor=Art.Red;
    public int AnimalCount=>_animals.Count;
    // 0 = galop a terra, 1 = vol: les potes es recullen i "neden" a l'aire.
    public float Flight;
    private float _phase;
    private readonly List<(Node3D root,Node3D[] legs,Node3D head,Node3D tail)> _animals=new();
    private readonly List<Alumnat.StudentRig> _studentRigs=new();
    public static readonly string[] AnimalSlots={"animal-ren","animal-husky","animal-camell"};
    // A Unity l'animal mira cap a -Z i la seva esquerra és +X: la pota 0 (x<0) és la dreta del davant.
    public static readonly string[] LegBones={"pota_davant.R","pota_davant.L","pota_darrere.R","pota_darrere.L"};
    public override void _Ready()=>Build();
    public void SetStyle(int kind,Color paint)
    {
        if(Kind==kind&&HarnessColor==paint&&AnimalCount==2)return;
        Kind=kind;HarnessColor=paint;Build();
    }
    private void Build()
    {
        SantaDrift.UnityDemo.RacerMeshBatch.Clear(this);
        foreach(var c in GetChildren()){RemoveChild(c);c.QueueFree();}_animals.Clear();_studentRigs.Clear();
        for(int i=0;i<2;i++)BuildAnimal(i);
        foreach(float x in new[]{-.63f,.63f})
        {
            Art.Rod(this,new(x,.48f,-1.23f),new(x,.83f,-2.55f),.045f,new("55384a"));
            Art.Rod(this,new(x,.83f,-2.55f),new(x,Dogs?.78f:Camels?1.3f:1.04f,-3.18f),.04f,Art.Gold);
            Art.Rod(this,new(x*.65f,1.07f,-.8f),new(x,Dogs?1.02f:Camels?1.75f:1.34f,-3.6f),.025f,new("55384a"));
        }
        Art.Rod(this,new(-.73f,.84f,-2.55f),new(.73f,.84f,-2.55f),.075f,Art.Gold);
        OptimizeVisuals();
    }
    public void OptimizeVisuals()
    {
        if(_studentRigs.Count>0)return;
        var joints=new List<Node3D>();
        foreach(var rig in _animals){joints.Add(rig.root);joints.AddRange(rig.legs);joints.Add(rig.head);joints.Add(rig.tail);}
        SantaDrift.UnityDemo.RacerMeshBatch.Combine(this,joints.ToArray());
    }
    private void BuildAnimal(int index)
    {
        var root=new Node3D {Name=$"{(Dogs?"Husky":Camels?"Camell":"Ren")}{index+1}",Position=new(index==0?-.62f:.62f,0,-2.95f)};AddChild(root);
        // Animal de l'alumnat: el joc en mou els ossos (potes, cap i cua).
        var extra = GarageConfig.ExtraAnimal(Kind);
        var student = extra != null
            ? Alumnat.Models.Spawn(extra, root, Vector3.Zero, applyPalette: false)
            : Alumnat.Models.Spawn(AnimalSlots[Kind >= 0 && Kind < AnimalSlots.Length ? Kind : 0], root, Vector3.Zero, 1, HarnessColor, Art.Gold);
        if(student!=null){_studentRigs.Add(new Alumnat.StudentRig(student));_animals.Add((root,new Node3D[0],null,null));return;}
        Color fur=Dogs?(index==0?new("526477"):new("8c756b")):Camels?(index==0?new("c49a62"):new("d9b47c")):(index==0?new("9b674c"):new("bc8a60"));
        Color cream=new("f5e8d3"),hoof=new("433243");
        float bodyY=Dogs?.7f:Camels?1.25f:.94f,headY=Dogs?1.04f:Camels?2f:1.42f;
        if(Camels)cream=new("ead2a4");
        var body=Art.Ball(root,new(0,bodyY,0),.48f,fur);body.Scale=new(.64f,Dogs?.72f:.86f,1.4f);
        var chest=Art.Ball(root,new(0,bodyY-.05f,-.43f),.3f,cream);chest.Scale=new(.9f,1.1f,.52f);
        Art.Box(root,new(0,bodyY,-.38f),new(.67f,.16f,.17f),HarnessColor);
        Art.Box(root,new(0,bodyY+.34f,-.12f),new(.12f,.06f,.55f),Art.Gold);
        Art.Ball(root,new(0,bodyY-.15f,-.54f),.085f,Art.Gold);
        float headZ=Camels?-.95f:-.64f;
        if(Camels)
        {
            // Gep, manta de colors i coll llarg de camell.
            var hump=Art.Ball(root,new(0,bodyY+.36f,.05f),.34f,fur);hump.Scale=new(.82f,.95f,1.15f);
            Art.Box(root,new(0,bodyY+.27f,.05f),new(.74f,.05f,.78f),HarnessColor);
            foreach(int side in new[]{-1,1})for(int k=0;k<4;k++)Art.Ball(root,new(side*.38f,bodyY+.12f,-.25f+k*.2f),.05f,Art.Gold);
            Art.Rod(root,new(0,bodyY+.05f,-.52f),new(0,headY-.14f,headZ+.12f),.15f,fur);
        }
        else {var neck=Art.Ball(root,new(0,(bodyY+headY)*.5f,-.5f),.26f,fur);neck.Scale=new(.8f,1.35f,.9f);}
        var head=new Node3D {Name="cap",Position=new(0,headY,headZ)};root.AddChild(head);
        var skull=Art.Ball(head,Vector3.Zero,.26f,fur);skull.Scale=new(.85f,1,1.2f);
        var muzzle=Art.Ball(head,new(0,-.07f,-.29f),.2f,cream);muzzle.Scale=new(.8f,.72f,1.3f);
        Art.Ball(head,new(0,-.04f,-.5f),Dogs?.09f:.1f,!Dogs&&!Camels&&index==0?Art.Red:hoof);
        foreach(int side in new[]{-1,1})
        {
            Art.Ball(head,new(side*.19f,.055f,-.16f),.052f,Colors.White);
            Art.Ball(head,new(side*.204f,.055f,-.19f),.028f,hoof);
            var ear=Art.Cone(head,new(side*.2f,Dogs?.31f:.21f,.02f),Dogs?.13f:Camels?.06f:.105f,Dogs?.32f:Camels?.15f:.29f,fur);
            ear.RotationDegrees=new(Dogs?0:20,0,-side*(Dogs?12:45));
            if(!Dogs&&!Camels)
            {
                Color antler=new("d7b78a");
                Art.Rod(head,new(side*.13f,.17f,.05f),new(side*.29f,.75f,.12f),.07f,antler);
                Art.Rod(head,new(side*.22f,.48f,.09f),new(side*.48f,.62f,-.02f),.055f,antler);
                Art.Rod(head,new(side*.3f,.66f,.1f),new(side*.45f,.9f,.09f),.045f,antler);
            }
        }
        var legs=new Node3D[4];
        for(int leg=0;leg<4;leg++)
        {
            float x=leg%2==0?-.23f:.23f,z=leg<2?-.38f:.39f;
            var joint=new Node3D {Name=LegBones[leg],Position=new(x,bodyY-.16f,z)};root.AddChild(joint);legs[leg]=joint;
            float length=bodyY-.24f;
            Art.Rod(joint,Vector3.Zero,new(0,-length,0),Dogs?.1f:Camels?.075f:.085f,fur);
            Art.Box(joint,new(0,-length,.015f),new(Dogs?.18f:.14f,.13f,.22f),hoof);
        }
        var tail=new Node3D {Name="cua",Position=new(0,bodyY+.1f,.55f)};root.AddChild(tail);
        if(Dogs){Art.Rod(tail,Vector3.Zero,new(0,.4f,.25f),.17f,fur);Art.Ball(tail,new(0,.43f,.17f),.15f,cream);}
        else if(Camels){Art.Rod(tail,Vector3.Zero,new(0,-.5f,.14f),.04f,fur);Art.Ball(tail,new(0,-.52f,.15f),.08f,new("6b4a32"));}
        else {var puff=Art.Ball(tail,Vector3.Zero,.14f,cream);puff.Scale=new(.7f,.6f,1.5f);}
        _animals.Add((root,legs,head,tail));
    }
    public void Animate(float dt,float speed,bool airborne,bool stopped)
    {
        float strength=stopped?0:Mathf.Clamp(speed/8,0,1);
        if(strength>0)_phase+=dt*(5+speed*.55f);
        for(int i=0;i<_animals.Count;i++)
        {
            var rig=_animals[i];float phase=_phase+i*.6f;
            float fly=airborne?1:Flight;
            // En vol, cada animal ondula una mica a un ritme propi.
            float glide=Mathf.Sin(_phase*.35f+i*1.7f)*.12f*Flight;
            rig.root.Position=new(i==0?-.62f:.62f,(airborne?0:Mathf.Sin(phase*2)*.035f*strength*(1-Flight))+glide,-2.95f);
            if(rig.legs.Length==0)
            {
                // Mateix moviment que el model original, aplicat als ossos amb nom fix.
                var s=_studentRigs[i];
                for(int leg=0;leg<4;leg++)
                {
                    float run=Mathf.Sin(phase+(leg==0||leg==3?0:Mathf.Pi))*.72f*strength;
                    float tuck=(leg<2?-.75f:.7f)+Mathf.Sin(_phase*.45f+leg*.9f+i)*.22f;
                    s.Set(LegBones[leg],Mathf.Lerp(run,tuck,fly));
                }
                s.Set("cap",Mathf.Lerp(Mathf.Sin(phase)*.045f*strength,-.22f,fly));
                s.Set("cua",Mathf.Sin(phase*1.5f)*.22f*strength);
                s.Set("cos",Mathf.Sin(phase*2)*.03f*strength*(1-fly)+fly*-.06f);
                s.Apply();
                continue;
            }
            for(int leg=0;leg<4;leg++)
            {
                float run=Mathf.Sin(phase+(leg==0||leg==3?0:Mathf.Pi))*.72f*strength;
                float tuck=(leg<2?-.75f:.7f)+Mathf.Sin(_phase*.45f+leg*.9f+i)*.22f;
                rig.legs[leg].Rotation=new(Mathf.Lerp(run,tuck,fly),0,0);
            }
            rig.head.Rotation=new(Mathf.Lerp(Mathf.Sin(phase)*.045f*strength,-.22f,fly),0,0);
            rig.tail.Rotation=new(Dogs?Mathf.Sin(phase*1.5f)*.22f*strength:0,0,0);
        }
    }
}

}
