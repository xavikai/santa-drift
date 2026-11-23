// Migrated from Scripts/NadalArt.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

// Símbols del Nadal català fets amb geometria procedural:
// tió, caganer, Reis d'Orient amb camells i pessebre.
public static partial class Art
{
    public static readonly Color Bark = new("7a4a2a"), Wood = new("c99a62"), Barretina = new("c8283b"), Skin = new("ffd7bb"), Ink = new("21233a");
    // Bombetes compartides: SnowTrack les fa parpellejar canviant només quatre materials.
    public static readonly StandardMaterial3D[] Bulbs = {
        Material(new("ff4d5e"), true), Material(new("ffd24d"), true), Material(new("5ce07a"), true), Material(new("62b6ff"), true) };

    public static MeshInstance3D Cyl(Node3D p, Vector3 at, float radius, float height, Color c, int segments = 12)
        => Mesh(p, new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = segments }, at, c);
    public static MeshInstance3D Bulb(Node3D p, Vector3 at, int index, float radius = .13f)
    {
        var bulb = Ball(p, at, radius, Colors.White);
        bulb.MaterialOverride = Bulbs[Mathf.PosMod(index, Bulbs.Length)];
        bulb.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return bulb;
    }

    // Estrella de cinc puntes plana (la de l'avet i la del pessebre).
    public static MeshInstance3D Star(Node3D parent, Vector3 at, float size, Color color)
    {
        var star = new SurfaceTool(); star.Begin(SantaDrift.Engine.Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.Tau / 10, b = (i + 1) * Mathf.Tau / 10;
            float ra = i % 2 == 0 ? size : size * .42f, rb = i % 2 == 0 ? size * .42f : size;
            foreach (var v in new[] { Vector3.Zero, new Vector3(Mathf.Sin(b) * rb, Mathf.Cos(b) * rb, 0), new Vector3(Mathf.Sin(a) * ra, Mathf.Cos(a) * ra, 0) })
            { star.SetNormal(Vector3.Forward); star.AddVertex(v); }
        }
        var material = Material(color, true); material.CullMode = BaseMaterial3D.CullModeEnum.Disabled; material.EmissionEnergyMultiplier = 2.2f;
        var node = new MeshInstance3D { Position = at, Mesh = star.Commit(), MaterialOverride = material };
        parent.AddChild(node);
        return node;
    }

    // Barretina vermella amb la punta caiguda cap endavant.
    public static void BarretinaHat(Node3D p, Vector3 at, float s)
    {
        Cyl(p, at, .27f * s, .1f * s, new("8f1d2c"));
        var cone = Cone(p, at + new Vector3(0, .2f * s, -.05f * s), .26f * s, .45f * s, Barretina);
        cone.RotationDegrees = new(-28, 0, 0);
        Ball(p, at + new Vector3(0, .36f * s, -.27f * s), .1f * s, Barretina);
    }

    // Cara simpàtica: ulls, nas i somriure. Mira cap a -Z.
    private static void Face(Node3D p, Vector3 at, float s, bool asleep = false)
    {
        foreach (float x in new[] { -.13f, .13f })
        {
            if (asleep) Box(p, at + new Vector3(x * s, .07f * s, 0), new(.12f * s, .025f * s, .03f * s), Ink);
            else Ball(p, at + new Vector3(x * s, .07f * s, 0), .055f * s, Ink);
        }
        Ball(p, at + new Vector3(0, -.03f * s, -.04f * s), .06f * s, new("e7894f"));
        for (int i = -1; i <= 1; i++)
            Box(p, at + new Vector3(i * .07f * s, -.14f * s + Mathf.Abs(i) * .025f * s, 0), new(.08f * s, .025f * s, .03f * s), Ink);
    }

    // El tió: tronc amb cara, potes, barretina i manta. Mira cap a -Z.
    public static Node3D Tio(Node3D parent, Vector3 at, float s = 1, bool asleep = false)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        var log = Cyl(root, new(0, .55f * s, 0), .42f * s, 1.5f * s, Bark, 10); log.RotationDegrees = new(90, 0, 0);
        // Anells de l'escorça i talls de fusta clara als extrems.
        foreach (float z in new[] { -.3f, .25f })
        { var ring = Cyl(root, new(0, .55f * s, z * s), .435f * s, .06f * s, new("5d3820"), 10); ring.RotationDegrees = new(90, 0, 0); }
        var front = Cyl(root, new(0, .55f * s, -.76f * s), .38f * s, .04f * s, Wood, 10); front.RotationDegrees = new(90, 0, 0);
        var back = Cyl(root, new(0, .55f * s, .76f * s), .38f * s, .04f * s, Wood, 10); back.RotationDegrees = new(90, 0, 0);
        Face(root, new(0, .58f * s, -.79f * s), s, asleep);
        foreach (float x in new[] { -.24f, .24f })
            Rod(root, new(x * s, .35f * s, -.5f * s), new(x * 1.3f * s, 0, -.72f * s), .1f * s, new("6b3f22"));
        BarretinaHat(root, new(0, .98f * s, -.45f * s), s);
        // Manta de quadres vermells i blancs.
        Box(root, new(0, .8f * s, .32f * s), new(.95f * s, .12f * s, .78f * s), Barretina);
        foreach (float z in new[] { .1f, .32f, .54f })
            Box(root, new(0, .81f * s, z * s), new(.97f * s, .125f * s, .07f * s), Colors.White);
        foreach (float x in new[] { -.47f, .47f })
            Box(root, new(x * s, .55f * s, .32f * s), new(.06f * s, .5f * s, .78f * s), Barretina);
        return root;
    }

    // El caganer de la tradició, ajupit i amagat al pessebre. Mira cap a -Z.
    public static Node3D CaganerFigure(Node3D parent, Vector3 at, float s = 1)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        var trousers = new Color("2b2a33");
        foreach (float x in new[] { -.14f, .14f })
        {
            Box(root, new(x * s, .2f * s, -.12f * s), new(.15f * s, .4f * s, .15f * s), trousers);
            Box(root, new(x * s, .38f * s, .05f * s), new(.16f * s, .14f * s, .38f * s), trousers);
            Box(root, new(x * s, .03f * s, -.17f * s), new(.15f * s, .07f * s, .24f * s), Ink);
        }
        Ball(root, new(0, .62f * s, .1f * s), .26f * s, Colors.White);
        Cyl(root, new(0, .5f * s, .1f * s), .25f * s, .1f * s, Barretina);
        Ball(root, new(0, .98f * s, .02f * s), .18f * s, Skin);
        foreach (float x in new[] { -.065f, .065f }) Ball(root, new(x * s, 1.01f * s, -.15f * s), .025f * s, Ink);
        BarretinaHat(root, new(0, 1.1f * s, .04f * s), .7f * s);
        foreach (float x in new[] { -.24f, .24f }) Rod(root, new(x * s, .7f * s, .05f * s), new(x * .7f * s, .44f * s, -.18f * s), .09f * s, Colors.White);
        // La "sorpresa" del caganer, discreta, al darrere.
        Cone(root, new(0, .08f * s, .32f * s), .1f * s, .16f * s, new("6b4422"));
        return root;
    }

    // Rei d'Orient assegut: túnica, capa, barba i corona. Mira cap a -Z.
    public static Node3D King(Node3D parent, Vector3 at, Color robe, Color cape, Color skin, Color beard, float s = 1)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        Cone(root, new(0, .5f * s, 0), .42f * s, 1.1f * s, robe);
        Box(root, new(0, .55f * s, .2f * s), new(.7f * s, 1 * s, .08f * s), cape);
        Ball(root, new(0, 1.12f * s, 0), .22f * s, skin);
        var b = Ball(root, new(0, .98f * s, -.13f * s), .17f * s, beard); b.Scale = new(1, 1.3f, .6f);
        foreach (float x in new[] { -.08f, .08f }) Ball(root, new(x * s, 1.16f * s, -.2f * s), .03f * s, Ink);
        Cyl(root, new(0, 1.33f * s, 0), .19f * s, .14f * s, Gold);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.Tau / 5;
            Cone(root, new(Mathf.Sin(a) * .16f * s, 1.47f * s, Mathf.Cos(a) * .16f * s), .05f * s, .15f * s, Gold);
        }
        Ball(root, new(0, 1.36f * s, -.19f * s), .04f * s, Red);
        return root;
    }

    // Camell amb gepa, coll llarg i sella de colors. Mira cap a -Z.
    public static Node3D Camel(Node3D parent, Vector3 at, Color saddle, float s = 1)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        var fur = new Color("c79a5c");
        var body = Ball(root, new(0, 1.5f * s, 0), .6f * s, fur); body.Scale = new(.8f, .75f, 1.45f);
        Ball(root, new(0, 1.95f * s, .1f * s), .38f * s, fur);
        Box(root, new(0, 1.72f * s, .1f * s), new(1 * s, .14f * s, .8f * s), saddle);
        foreach (float x in new[] { -.5f, .5f }) Box(root, new(x * s, 1.45f * s, .1f * s), new(.04f * s, .5f * s, .8f * s), Gold);
        Rod(root, new(0, 1.6f * s, -.7f * s), new(0, 2.35f * s, -1.05f * s), .22f * s, fur);
        Box(root, new(0, 2.4f * s, -1.28f * s), new(.26f * s, .26f * s, .55f * s), fur);
        foreach (float x in new[] { -.1f, .1f }) Ball(root, new(x * s, 2.48f * s, -1.4f * s), .035f * s, Ink);
        foreach (var (x, z) in new[] { (-.25f, -.6f), (.25f, -.6f), (-.25f, .6f), (.25f, .6f) })
            Rod(root, new(x * s, 1.2f * s, z * s), new(x * s, 0, z * s), .14f * s, fur);
        return root;
    }

    // Conductors del garatge: 4 Caganer, 5 Tió, 6 Rei Melcior.
    private static void NadalDriver(Node3D root, int character)
    {
        if (character == 5)
        {
            var tio = Tio(root, new(0, .75f, -.2f), .82f);
            tio.Name = "TioDriver";
            return;
        }
        if (character == 6)
        {
            King(root, new(0, .62f, -.18f), new("6a3fa0"), Gold, Skin, Colors.White, 1.05f);
            foreach (float x in new[] { -.4f, .4f })
            {
                var arm = Box(root, new(x, 1.1f, -.5f), new(.18f, .2f, .6f), new("6a3fa0"));
                arm.RotationDegrees = new(-15, 0, x * -20);
                Ball(root, new(x, 1.15f, -.82f), .1f, Skin);
            }
            return;
        }
        // Caganer al volant: camisa blanca, faixa vermella, barretina.
        Ball(root, new(0, 1.02f, -.12f), .43f, Colors.White);
        Cyl(root, new(0, .9f, -.12f), .42f, .16f, Barretina);
        Ball(root, new(0, 1.61f, -.2f), .28f, Skin);
        foreach (float x in new[] { -.105f, .105f }) Ball(root, new(x, 1.64f, -.455f), .035f, Ink);
        var smile = Box(root, new(0, 1.52f, -.46f), new(.14f, .03f, .03f), Ink);
        BarretinaHat(root, new(0, 1.83f, -.18f), 1.15f);
        foreach (float x in new[] { -.43f, .43f })
        {
            var arm = Box(root, new(x, 1.03f, -.51f), new(.2f, .22f, .64f), Colors.White);
            arm.RotationDegrees = new(-15, 0, x * -20);
            Ball(root, new(x, 1.1f, -.86f), .12f, Skin);
        }
    }

    // Pessebre complet: establia, Sagrada Família, bou i mula, riu de paper de plata,
    // pastor amb ovelles i els tres Reis amb camells camí de l'estrella.
    public static Node3D Nativity(Node3D parent, out Node3D kings)
    {
        var root = new Node3D(); parent.AddChild(root);
        Alumnat.MapArt.Add(root, "pessebre", BuildNativity);
        kings = new Node3D { Name = "Kings" }; root.AddChild(kings);
        var robes = new[] { (new Color("6a3fa0"), Gold, Skin, Colors.White, new Color("c8283b")),
                            (new Color("2f8a5f"), new Color("d2e8f4"), Skin, new Color("9a6a3a"), new Color("2c5ea8")),
                            (new Color("d35a2b"), new Color("6a3fa0"), new Color("7a4b2c"), new Color("1f1a1a"), new Color("e8b03a")) };
        var names = new[] { "caravana-melcior", "caravana-gaspar", "caravana-baltasar" };
        for (int i = 0; i < names.Length; i++)
        {
            var (robe, cape, skin, beard, saddle) = robes[i];
            var gift = i == 0 ? Gold : i == 1 ? new Color("cfd8e4") : new Color("b04a3a");
            var group = Alumnat.MapArt.Add(kings, names[i], layer =>
            {
                Camel(layer, Vector3.Zero, saddle, .95f);
                King(layer, new(0, 1.65f, .1f), robe, cape, skin, beard, .85f);
                Present(layer, new(.62f, 1.45f, .3f), gift, .32f);
            }, new(-9 + i * 3.3f, 0, -4.5f - i * .3f));
            group.RotationDegrees = new(0, -78, 0);
        }
        return root;
    }

    private static void BuildNativity(Node3D root)
    {
        Box(root, new(0, .05f, 0), new(22, .1f, 14), new("587d43"));
        for (int i = 0; i < 9; i++)
        {
            var moss = Ball(root, new(-10 + (i * 37 % 20), .15f, -6 + (i * 53 % 12)), .9f, new("3f6b34"));
            moss.Scale = new(1.4f, .35f, 1.1f);
        }
        // Riu de paper de plata.
        var river = Box(root, new(-3.5f, .12f, 1), new(2.2f, .05f, 13.5f), new("bfe2f5"), true); river.RotationDegrees = new(0, 18, 0);
        ((StandardMaterial3D)river.MaterialOverride).EmissionEnergyMultiplier = .35f;
        // L'establia: parets de fusta, sostre de palla nevat.
        var stable = new Node3D { Position = new(3, 0, 1.5f) }; root.AddChild(stable);
        var timber = new Color("7b5132");
        Box(stable, new(0, 1.9f, 2.4f), new(7, 3.8f, .3f), timber);
        foreach (float x in new[] { -3.4f, 3.4f }) Box(stable, new(x, 1.7f, .9f), new(.3f, 3.4f, 3.2f), timber);
        foreach (float x in new[] { -3.4f, 3.4f }) Box(stable, new(x, 1.9f, -.75f), new(.35f, 3.8f, .35f), new("5e3b22"));
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Box(stable, new(side * 1.85f, 4.3f, .8f), new(4.2f, .3f, 4.2f), new("d9b45b"));
            roof.RotationDegrees = new(0, 0, side * -24);
            var snow = Box(stable, new(side * 1.85f, 4.48f, .8f), new(4.1f, .12f, 4.1f), new("f4f9ff"));
            snow.RotationDegrees = new(0, 0, side * -24);
        }
        Box(stable, new(0, .2f, .9f), new(6.6f, .3f, 3), new("e2c674"));
        // Menjadora amb el nen.
        Box(stable, new(0, .55f, .7f), new(1.3f, .5f, .7f), new("8d6034"));
        Box(stable, new(0, .82f, .7f), new(1.2f, .08f, .6f), new("e2c674"));
        Ball(stable, new(0, .95f, .7f), .22f, Colors.White).Scale = new(1.8f, .8f, 1);
        Ball(stable, new(-.35f, 1.02f, .7f), .14f, Skin);
        // Maria i Josep.
        Cone(stable, new(-1.5f, .85f, .7f), .55f, 1.7f, new("4c79c9"));
        Ball(stable, new(-1.5f, 1.85f, .7f), .25f, Skin);
        Cone(stable, new(-1.5f, 2.05f, .74f), .32f, .6f, Colors.White);
        Cone(stable, new(1.5f, .95f, .7f), .55f, 1.9f, new("8a5b3a"));
        Ball(stable, new(1.5f, 2.05f, .7f), .25f, Skin);
        Ball(stable, new(1.5f, 1.9f, .5f), .17f, new("d9d4cc")).Scale = new(1, 1.2f, .6f);
        Rod(stable, new(2.05f, 0, .4f), new(2.15f, 2.5f, .4f), .08f, new("5e3b22"));
        // Bou i mula.
        foreach (var (x, c) in new[] { (-2.5f, new Color("6e4a32")), (2.5f, new Color("8f8b8a")) })
        {
            var animal = Box(stable, new(x, .85f, 1.7f), new(.9f, .9f, 1.6f), c);
            Box(stable, new(x * .82f, 1.2f, .9f), new(.55f, .55f, .6f), c);
            if (x < 0) foreach (float h in new[] { -.25f, .25f }) Cone(stable, new(x * .82f + h, 1.6f, .9f), .06f, .3f, new("efe6cf"));
            else foreach (float h in new[] { -.15f, .15f }) Box(stable, new(x * .82f + h, 1.62f, .95f), new(.1f, .4f, .12f), c);
        }
        // Estrella de Betlem.
        Rod(stable, new(0, 4.6f, 1.2f), new(0, 7.2f, 1.2f), .08f, Gold);
        Star(stable, new(0, 7.8f, 1.1f), 1.1f, Gold);
        // Pastor amb ovelles a l'altra banda del riu.
        Cone(root, new(-7.5f, .8f, 3.5f), .45f, 1.6f, new("6d8f4e"));
        Ball(root, new(-7.5f, 1.75f, 3.5f), .22f, Skin);
        BarretinaHat(root, new(-7.5f, 1.92f, 3.5f), .8f);
        Rod(root, new(-7f, 0, 3.3f), new(-6.9f, 2.2f, 3.3f), .07f, new("5e3b22"));
        for (int i = 0; i < 5; i++)
        {
            var sheep = new Vector3(-9.2f + i * .9f, .45f, 5.2f - (i % 2) * 1.3f);
            Ball(root, sheep, .38f, new("f6f3ea")).Scale = new(1, .85f, 1.3f);
            Ball(root, sheep + new Vector3(0, .1f, -.45f), .16f, Ink);
        }
    }
}

}
