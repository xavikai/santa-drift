// Dust Runners: naus, pilots i cèl·lules d'energia fetes amb geometria procedural.
using Godot;

namespace SantaDrift {

// All art is generated locally. No external assets, plugins or downloads required.
public static partial class Art
{
    public static readonly Color Red = new("e8603c"), Gold = new("ffc46b"), Ice = new("7fe3ff");
    public static readonly Color Metal = new("4b4f5c"), DarkMetal = new("2a2c35"), Sand = new("d9a86a");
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
    public static MeshInstance3D Glow(Node3D p, Vector3 at, float radius, Color c)
        => Mesh(p, new SphereMesh { Radius = radius, Height = radius * 2, RadialSegments = 10, Rings = 5 }, at, c, true);
    public static MeshInstance3D Cone(Node3D p, Vector3 at, float radius, float height, Color c)
        => Mesh(p, new CylinderMesh { TopRadius = 0, BottomRadius = radius, Height = height, RadialSegments = 10 }, at, c);

    public static MeshInstance3D Rod(Node3D parent, Vector3 from, Vector3 to, float width, Color color)
    {
        var rod = Box(parent,(from+to)*.5f,new(width,width,from.DistanceTo(to)),color);
        var direction=(to-from).Normalized();
        rod.LookAt(parent.ToGlobal(to),Mathf.Abs(direction.Dot(Vector3.Up))>.95f?Vector3.Right:Vector3.Up);
        return rod;
    }

    // Cèl·lula d'energia: el "regal" de Dust Runners (munició i puntuació alhora).
    public static Node3D Present(Node3D parent, Vector3 at, Color color, float size = .7f)
    {
        var root = new Node3D { Position = at };
        parent.AddChild(root);
        var core = Mesh(root, new CylinderMesh { TopRadius = size * .32f, BottomRadius = size * .32f, Height = size * .82f, RadialSegments = 10 }, Vector3.Zero, color, true);
        ((StandardMaterial3D)core.MaterialOverride).EmissionEnergyMultiplier = .9f;
        foreach (float y in new[] { -.5f, .5f })
            Mesh(root, new CylinderMesh { TopRadius = size * .4f, BottomRadius = size * .4f, Height = size * .16f, RadialSegments = 10 }, new(0, y * size, 0), DarkMetal);
        Box(root, Vector3.Zero, new(size * .09f, size * .86f, size * .7f), Metal);
        return root;
    }

    // La nau del pilot. Mira cap a -Z; els dos motors els posa DraftTeam al davant.
    public static Node3D Sleigh(Node3D parent, Color color,int character=0,int style=0,int trimIndex=0,int decoration=0)
    {
        var root = new Node3D();
        parent.AddChild(root);
        var trim=GarageConfig.Trims[trimIndex];
        // Buc en forma de càpsula, obert per dalt per veure el pilot.
        var hull = Ball(root, new(0, .62f, -.05f), .78f, color); hull.Scale = new(.95f, .62f, 1.75f);
        var keel = Ball(root, new(0, .38f, -.05f), .7f, DarkMetal); keel.Scale = new(.9f, .35f, 1.6f);
        var nose = Cone(root, new(0, .6f, -1.6f), .45f, 1.1f, color); nose.RotationDegrees = new(-90, 0, 0);
        Ball(root, new(0, .6f, -2.15f), .12f, trim);
        Box(root, new(0, .92f, -.15f), new(1.0f, .14f, 1.25f), DarkMetal); // cabina
        var windshield = Box(root, new(0, 1.22f, -.82f), new(.95f, .45f, .07f), new("9fe8ff"), true);
        windshield.RotationDegrees = new(-35, 0, 0);
        ((StandardMaterial3D)windshield.MaterialOverride).EmissionEnergyMultiplier = .35f;
        // Repulsors sota el buc.
        foreach (float z in new[] { -.8f, .7f })
        {
            var pad = Mesh(root, new CylinderMesh { TopRadius = .32f, BottomRadius = .38f, Height = .08f, RadialSegments = 12 }, new(0, .1f, z), Ice, true);
            ((StandardMaterial3D)pad.MaterialOverride).EmissionEnergyMultiplier = 1.8f;
        }
        // Franja de l'acabat.
        foreach (float x in new[] { -.68f, .68f }) Box(root, new(x, .66f, -.1f), new(.07f, .1f, 2.2f), trim);
        // Escapaments posteriors.
        foreach (float x in new[] { -.35f, .35f })
        {
            var pipe = Mesh(root, new CylinderMesh { TopRadius = .14f, BottomRadius = .18f, Height = .5f, RadialSegments = 8 }, new(x, .62f, 1.45f), Metal);
            pipe.RotationDegrees = new(90, 0, 0);
            Glow(root, new(x, .62f, 1.72f), .11f, new("ff9a4a"));
        }
        if(style==0) // Interceptor: aletes laterals en fletxa
            foreach(int s in new[]{-1,1})
            {
                var fin=Box(root,new(s*.95f,.55f,.45f),new(.75f,.06f,.9f),color);fin.RotationDegrees=new(0,s*-25,s*-8);
                Box(root,new(s*1.28f,.62f,.62f),new(.06f,.3f,.5f),trim);
            }
        if(style==1) // Ariet: blindatge frontal ample
        {
            Box(root,new(0,.62f,-1.35f),new(1.55f,.45f,.5f),color);
            Box(root,new(0,.62f,-1.62f),new(1.6f,.2f,.1f),trim);
            foreach(int s in new[]{-1,1})Box(root,new(s*.85f,.55f,.1f),new(.25f,.5f,1.8f),DarkMetal);
        }
        if(style==2) // Agulla: morro llarg i cua vertical
        {
            var needle=Cone(root,new(0,.62f,-2.45f),.16f,1.3f,trim);needle.RotationDegrees=new(-90,0,0);
            Box(root,new(0,1.15f,1.25f),new(.08f,.75f,.7f),color);
            Box(root,new(0,1.5f,1.4f),new(.1f,.08f,.45f),trim);
        }
        if(decoration==1) // Aleró posterior
        {
            Box(root,new(0,1.32f,1.35f),new(1.6f,.08f,.4f),trim);
            foreach(int s in new[]{-1,1})Box(root,new(s*.55f,1.08f,1.32f),new(.07f,.45f,.18f),DarkMetal);
        }
        if(decoration==2) // Franges de competició
            for(int i=0;i<2;i++)Box(root,new((i-.5f)*.28f,1.0f,-.95f),new(.12f,.04f,1.0f),i==0?Colors.White:trim);
        if(decoration==3) // Llums de neó laterals
            foreach(int s in new[]{-1,1})
            {
                var neon=Box(root,new(s*.74f,.3f,-.05f),new(.06f,.06f,2.4f),color,true);
                ((StandardMaterial3D)neon.MaterialOverride).EmissionEnergyMultiplier=2.4f;
            }
        Character(root,character);
        return root;
    }

    // Set pilots originals. Tots miren cap a -Z, asseguts a la cabina.
    private static void Character(Node3D parent,int character)
    {
        var root=new Node3D {Name="Character"};parent.AddChild(root);
        Color ink=new("1b1c26");
        if(character==3) // Unitat K-7: robot pilot
        {
            Box(root,new(0,1.12f,-.1f),new(.6f,.55f,.45f),new("c9ccd6"));
            Box(root,new(0,1.62f,-.15f),new(.46f,.38f,.4f),new("9aa0ae"));
            var eye=Box(root,new(0,1.66f,-.36f),new(.34f,.08f,.04f),new("ff4b4b"),true);
            ((StandardMaterial3D)eye.MaterialOverride).EmissionEnergyMultiplier=2.2f;
            Rod(root,new(.15f,1.8f,-.1f),new(.22f,2.25f,-.05f),.04f,Metal);Glow(root,new(.22f,2.28f,-.05f),.06f,Gold);
            foreach(float x in new[]{-.38f,.38f}){var arm=Box(root,new(x,1.05f,-.48f),new(.14f,.14f,.6f),Metal);arm.RotationDegrees=new(-15,0,x*-20);Box(root,new(x,1.1f,-.82f),new(.18f,.14f,.12f),new("c9ccd6"));}
            return;
        }
        if(character==6) // Gorran: pell de pedra amb esquerdes de lava
        {
            var stone=new Color("6f6a66");
            var body=Ball(root,new(0,1.08f,-.1f),.5f,stone);body.Scale=new(1.1f,.9f,.9f);
            Ball(root,new(0,1.68f,-.2f),.3f,stone);
            foreach(var (x,y) in new[]{(-.2f,1.2f),(.18f,1.0f),(0f,1.35f),(.1f,1.75f)})Box(root,new(x,y,-.52f),new(.05f,.18f,.03f),new("ff7a2b"),true);
            foreach(float x in new[]{-.1f,.1f})Glow(root,new(x,1.72f,-.47f),.045f,new("ffb347"));
            foreach(float x in new[]{-.5f,.5f}){var arm=Box(root,new(x,1.05f,-.5f),new(.26f,.26f,.62f),stone);arm.RotationDegrees=new(-15,0,x*-20);Ball(root,new(x,1.1f,-.84f),.15f,stone);}
            return;
        }
        Color suit=character switch{0=>new("e07a2f"),1=>new("3a8fb7"),2=>new("6b4ea8"),4=>new("4f8a3c"),_=>new("b8473f")};
        Color skin=character switch{2=>new("5d7fd6"),4=>new("8dc26b"),_=>new("e8b48f")};
        Ball(root,new(0,1.02f,-.12f),.43f,suit);
        Box(root,new(0,.92f,-.49f),new(.58f,.14f,.12f),ink); // cinturó
        Ball(root,new(0,1.6f,-.2f),.28f,skin);
        if(character==4) // Zix Ollo: insectoide amb ulls compostos i antenes
        {
            foreach(float x in new[]{-.15f,.15f}){var eye=Ball(root,new(x,1.66f,-.4f),.12f,new("1b2b18"));eye.Scale=new(1,1.2f,.8f);}
            foreach(float x in new[]{-.1f,.1f})Rod(root,new(x,1.82f,-.25f),new(x*3,2.25f,-.45f),.03f,new("5f8f45"));
            Box(root,new(0,1.5f,-.45f),new(.12f,.05f,.05f),ink);
        }
        else
        {
            foreach(float x in new[]{-.105f,.105f})Ball(root,new(x,1.63f,-.455f),.035f,ink);
            // Casc de pilot amb visera.
            var helmet=Ball(root,new(0,1.7f,-.18f),.31f,character==2?new("d9d3c7"):Colors.White);helmet.Scale=new(1,.85f,1);
            Box(root,new(0,1.86f,-.2f),new(.08f,.1f,.62f),suit);
            var visor=Box(root,new(0,1.72f,-.45f),new(.44f,.12f,.05f),character==1?new("ffcf5a"):new("ff8a3d"),true);
            ((StandardMaterial3D)visor.MaterialOverride).EmissionEnergyMultiplier=.8f;
            if(character==2)foreach(int s in new[]{-1,1}){var horn=Cone(root,new(s*.27f,1.95f,-.15f),.07f,.3f,new("efe6d2"));horn.RotationDegrees=new(0,0,s*-35);}
            if(character==1){Box(root,new(0,1.36f,-.1f),new(.6f,.12f,.5f),new("ffcf5a"));Box(root,new(.25f,1.25f,.22f),new(.14f,.32f,.06f),new("ffcf5a"));}
            if(character==5){Box(root,new(0,1.42f,.12f),new(.5f,.55f,.12f),new("5a2b20"));} // cabell recollit
        }
        foreach (float x in new[] { -.43f, .43f })
        {
            var arm = Box(root, new(x, 1.03f, -.51f), new(.2f, .22f, .64f), suit);
            arm.RotationDegrees = new(-15, 0, x * -20);
            Ball(root, new(x, 1.1f, -.86f), .12f, ink);
        }
    }
}

}
