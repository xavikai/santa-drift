// Migrated from Scripts/Art.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

// All art is generated locally. No external assets, plugins or downloads required.
public static partial class Art
{
    public static readonly Color Red = new("e34858"), Gold = new("ffd782"), Ice = new("8be9ed");
    public static StandardMaterial3D Material(Color color, bool glow = false)
    {
        return new StandardMaterial3D {
            AlbedoColor = color, Roughness = .72f,
            EmissionEnabled = glow, Emission = color, EmissionEnergyMultiplier = glow ? 1.4f : 0
        };
    }

    public static MeshInstance3D Mesh(Node3D parent, Mesh mesh, Vector3 pos, Color color, bool glow = false)
    {
        var node = new MeshInstance3D { Mesh = mesh, Position = pos, MaterialOverride = Material(color, glow) };
        parent.AddChild(node);
        return node;
    }

    public static MeshInstance3D Box(Node3D p, Vector3 at, Vector3 size, Color c, bool glow = false)
        => Mesh(p, new BoxMesh { Size = size }, at, c, glow);
    public static MeshInstance3D Ball(Node3D p, Vector3 at, float radius, Color c)
        => Mesh(p, new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 12, Rings = 6 }, at, c);
    public static MeshInstance3D Cone(Node3D p, Vector3 at, float radius, float height, Color c)
        => Mesh(p, new CylinderMesh { TopRadius = 0, BottomRadius = radius, Height = height, RadialSegments = 10 }, at, c);

    public static MeshInstance3D Rod(Node3D parent, Vector3 from, Vector3 to, float width, Color color)
    {
        var rod = Box(parent,(from+to)*.5f,new(width,width,from.DistanceTo(to)),color);
        var direction=(to-from).Normalized();
        rod.LookAt(parent.ToGlobal(to),Mathf.Abs(direction.Dot(Vector3.Up))>.95f?Vector3.Right:Vector3.Up);
        return rod;
    }

    public static Node3D Present(Node3D parent, Vector3 at, Color color, float size = .7f)
    {
        var root = new Node3D { Position = at };
        parent.AddChild(root);
        Box(root, Vector3.Zero, Vector3.One * size, color);
        Box(root, Vector3.Zero, new(size * 1.02f, size * 1.02f, size * .17f), Gold);
        Box(root, Vector3.Zero, new(size * .17f, size * 1.03f, size * 1.03f), Gold);
        var bow = Ball(root, new(0, size * .6f, 0), size * .17f, Gold);
        bow.Scale = new(1.7f, .6f, 1);
        return root;
    }

    public static readonly string[] SleighSlots = { "trineu-classic", "trineu-esportiu", "trineu-caramel" };
    public static readonly string[] ConductorSlots = { "conductor-pare-noel", "conductor-mare-noel", "conductor-elf", "conductor-ninot-de-neu", "conductor-caganer", "conductor-tio", "conductor-rei-melcior" };
    // Seient del trineu: on es posa la base del conductor de l'alumnat.
    public static readonly Vector3 SeatPoint = new(0, .62f, -.15f);

    // Adorns de l'alumnat: una peça per adorn, que es col·loca a banda i banda del trineu (punt = base de l'adorn).
    public static readonly string[] DecorationSlots = { "", "adorn-campanetes", "adorn-estrelles", "adorn-bastons" };
    private static readonly Vector3[] DecorationPoints = { new(0, 0, 0), new(.78f, .8f, -.7f), new(.79f, .63f, -.1f), new(.69f, .99f, .91f) };
    private static bool StudentDecoration(Node3D root, int decoration, Color paint, Color trim)
    {
        if (decoration < 1 || decoration >= DecorationSlots.Length || !Alumnat.Models.Has(DecorationSlots[decoration])) return false;
        var point = DecorationPoints[decoration];
        Alumnat.Models.Place(DecorationSlots[decoration], root, new Vector3(-point.X, point.Y, point.Z), 1, paint, trim);
        Alumnat.Models.Place(DecorationSlots[decoration], root, point, 1, paint, trim);
        return true;
    }

    public static Node3D Sleigh(Node3D parent, Color color,int character=0,int style=0,int trimIndex=0,int decoration=0)
    {
        var root = new Node3D();
        parent.AddChild(root);
        var wood = new Color("612b43");
        var trim=GarageConfig.Trims[trimIndex];
        // Adorn de l'alumnat: es posa tant sobre el trineu original com sobre el de l'alumnat.
        if(StudentDecoration(root,decoration,color,trim))decoration=0;
        // Trineu de l'alumnat: substitueix la carrosseria (els adorns originals del garatge només van amb el trineu original).
        if(Alumnat.Models.Place(SleighSlots[Mathf.Clamp(style,0,2)],root,Vector3.Zero,1,color,trim)){Character(root,character,color,trim);return root;}
        Box(root, new(0, .42f, 0), new(1.45f, .35f, 2.25f), color);
        Box(root, new(0, .75f, .88f), new(1.5f, .72f, .2f), color);
        Box(root, new(-.74f, .63f, .1f), new(.12f, .55f, 1.9f), color);
        Box(root, new(.74f, .63f, .1f), new(.12f, .55f, 1.9f), color);
        Box(root, new(0, .64f, -.2f), new(1.1f, .15f, 1.1f), wood);
        foreach (float x in new[] { -.62f, .62f })
        {
            Box(root, new(x, .12f, -.05f), new(.13f, .12f, 2.9f), trim);
            var nose = Box(root, new(x, .28f, -1.42f), new(.13f, .48f, .12f), trim);
            nose.RotationDegrees = new(-30, 0, 0);
            Box(root, new(x, .28f, .5f), new(.1f, .35f, .1f), trim);
        }
        if(style==1)
        {
            Box(root,new(0,.58f,-1.12f),new(1.45f,.42f,.6f),color);
            Box(root,new(0,1.1f,.94f),new(1.7f,.13f,.3f),trim);
            foreach(float x in new[]{-.42f,.42f})Box(root,new(x,.8f,-1.2f),new(.14f,.05f,.62f),trim);
        }
        if(style==2)
            foreach(float x in new[]{-.77f,.77f})
                for(int stripe=0;stripe<8;stripe++)
                    Box(root,new(x,.84f,-.88f+stripe*.24f),new(.13f,.13f,.23f),stripe%2==0?Colors.White:Red);
        if(decoration==1)
            foreach(float x in new[]{-.78f,.78f})
            {
                Ball(root,new(x,.96f,-.7f),.17f,Gold);
                Box(root,new(x,.84f,-.82f),new(.14f,.035f,.025f),wood);
            }
        if(decoration==2)
            foreach(float x in new[]{-.79f,.79f})
            {
                var star=Box(root,new(x,.85f,-.1f),new(.08f,.43f,.14f),Gold,true);
                star.RotationDegrees=new(45,0,0);
                var cross=Box(root,new(x,.85f,-.1f),new(.08f,.43f,.14f),Gold,true);
                cross.RotationDegrees=new(-45,0,0);
            }
        if(decoration==3)
            foreach(float x in new[]{-.69f,.69f})
            {
                for(int stripe=0;stripe<6;stripe++)Box(root,new(x,1.05f+stripe*.12f,.91f),new(.12f,.12f,.12f),stripe%2==0?Red:Colors.White);
                Ball(root,new(x,1.73f,.91f),.12f,Red);Ball(root,new(x*.8f,1.77f,.91f),.12f,Colors.White);
            }
        Character(root,character,color,trim);
        return root;
    }

    private static void Character(Node3D parent,int character,Color paint,Color trim)
    {
        var root=new Node3D {Name="Character"};parent.AddChild(root);
        var student=Alumnat.Models.Spawn(ConductorSlots[Mathf.Clamp(character,0,ConductorSlots.Length-1)],root,SeatPoint,1,paint,trim);
        if(student!=null){Alumnat.Rigs.Attach(parent,new Alumnat.StudentRig(student));return;}
        // Personatges nadalencs catalans: vegeu NadalArt.cs.
        if(character>=4){NadalDriver(root,character);return;}
        Color outfit=character==1?new("b73365"):character==2?new("259767"):Red;
        Color skin=new("ffd7bb"),dark=new("21233a");
        if(character==3)
        {
            Ball(root,new(0,1.02f,-.12f),.43f,Colors.White);
            Ball(root,new(0,1.62f,-.2f),.3f,Colors.White);
            Box(root,new(0,1.36f,-.2f),new(.61f,.14f,.52f),Ice);
            Box(root,new(.2f,1.15f,-.48f),new(.12f,.45f,.08f),Ice);
            Box(root,new(0,1.91f,-.2f),new(.73f,.08f,.66f),dark);
            Box(root,new(0,2.1f,-.2f),new(.46f,.36f,.43f),dark);
            Box(root,new(0,2,-.2f),new(.47f,.09f,.44f),Red);
            var carrot=Cone(root,new(0,1.61f,-.59f),.075f,.3f,new("f68c39"));carrot.RotationDegrees=new(-90,0,0);
            foreach(float x in new[]{-.1f,.1f})Ball(root,new(x,1.69f,-.47f),.04f,dark);
            foreach(float x in new[]{-.45f,.45f})Rod(root,new(x,1.12f,-.15f),new(x,1.1f,-.86f),.07f,new("79563d"));
            return;
        }
        Ball(root, new(0, 1.02f, -.12f), .43f, outfit);
        Box(root, new(0, .91f, -.49f), new(.58f, .14f, .12f), new("21233a"));
        Ball(root, new(0, 1.61f, -.2f), .28f, skin);
        foreach(float x in new[]{-.105f,.105f})Ball(root,new(x,1.64f,-.455f),.035f,dark);
        if(character==0)
        {
            var beard = Ball(root, new(0, 1.46f, -.4f), .24f, Colors.White);
            beard.Scale = new(1, 1.2f, .55f);
        }
        if(character==1)
        {
            foreach(float x in new[]{-.24f,.24f})
            {
                Ball(root,new(x,1.64f,-.1f),.16f,new("dce0e9"));
                var glasses=Mesh(root,new TorusMesh {InnerRadius=.065f,OuterRadius=.085f,Rings=12,RingSegments=6},new(x*.43f,1.63f,-.47f),Gold);
                glasses.RotationDegrees=new(90,0,0);
            }
            Ball(root,new(0,1.8f,.07f),.22f,new("dce0e9"));
        }
        if(character==2)
            foreach(float x in new[]{-.31f,.31f})
            {
                var ear=Cone(root,new(x,1.65f,-.2f),.1f,.25f,skin);ear.RotationDegrees=new(0,0,x>0?-65:65);
            }
        Cone(root, new(0, 2.01f, -.16f), .3f, .58f, outfit);
        Ball(root, new(0, 2.33f, -.16f), .1f, Colors.White);
        Box(root, new(0, 1.75f, -.17f), new(.57f, .1f, .5f), Colors.White);
        foreach (float x in new[] { -.43f, .43f })
        {
            var arm = Box(root, new(x, 1.03f, -.51f), new(.2f, .22f, .64f), outfit);
            arm.RotationDegrees = new(-15, 0, x * -20);
            Ball(root, new(x, 1.1f, -.86f), .12f, Colors.White);
        }
    }
}

}
