// Dust Runners: elements del planeta desert fets amb geometria procedural:
// contenidors de subministrament, la relíquia amagada i les ruïnes antigues amb una caravana.
using Godot;

namespace SantaDrift {

public static partial class Art
{
    public static readonly Color Bark = new("c8743a"), Wood = new("a77b4f"), Barretina = new("ff5a36"), Skin = new("e8b48f"), Ink = new("1b1c26");
    // Llums de neó compartides: SnowTrack les fa parpellejar canviant només quatre materials.
    public static readonly StandardMaterial3D[] Bulbs = {
        Material(new("ff7a3d"), true), Material(new("ffd24d"), true), Material(new("4de1ff"), true), Material(new("c66bff"), true) };

    public static MeshInstance3D Cyl(Node3D p, Vector3 at, float radius, float height, Color c, int segments = 12)
        => Mesh(p, new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = segments }, at, c);
    public static MeshInstance3D Bulb(Node3D p, Vector3 at, int index, float radius = .13f)
    {
        var bulb = Ball(p, at, radius, Colors.White);
        bulb.MaterialOverride = Bulbs[Mathf.PosMod(index, Bulbs.Length)];
        bulb.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return bulb;
    }

    // Estrella plana de cinc puntes (senyal de les ruïnes).
    public static MeshInstance3D Star(Node3D parent, Vector3 at, float size, Color color)
    {
        var star = new SurfaceTool(); star.Begin(Godot.Mesh.PrimitiveType.Triangles);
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

    // Contenidor de subministrament (abans el tió): si hi topes, deixa anar cèl·lules.
    // "asleep" = recarregant: llums apagades i tapa tancada. Mira cap a -Z.
    public static Node3D Tio(Node3D parent, Vector3 at, float s = 1, bool asleep = false)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        Box(root, new(0, .55f * s, 0), new(1.5f * s, 1.1f * s, 1.5f * s), new("6b6f7c"));
        foreach (float x in new[] { -.76f, .76f })
            Box(root, new(x * s, .55f * s, 0), new(.08f * s, 1.15f * s, 1.55f * s), new("ffb13b"));
        for (int i = -1; i <= 1; i++)
            Box(root, new(i * .32f * s, .55f * s, -.77f * s), new(.12f * s, .9f * s, .04f * s), DarkMetal);
        var lid = Box(root, new(0, (asleep ? 1.14f : 1.3f) * s, asleep ? 0 : .25f * s), new(1.55f * s, .1f * s, 1.55f * s), new("4b4f5c"));
        if (!asleep) lid.RotationDegrees = new(-28, 0, 0);
        Rod(root, new(.5f * s, 1.15f * s, .5f * s), new(.6f * s, 2.3f * s, .55f * s), .05f * s, Metal);
        var beacon = Ball(root, new(.6f * s, 2.35f * s, .55f * s), .14f * s, asleep ? new("5a4a3a") : new("ff9a3d"));
        if (!asleep) beacon.MaterialOverride = Material(new("ff9a3d"), true);
        if (!asleep)
            for (int i = 0; i < 3; i++)
            {
                var cell = Present(root, new((i - 1) * .4f * s, 1.25f * s, -.1f * s), Ice, .45f * s);
                cell.RotationDegrees = new(0, i * 30, 0);
            }
        return root;
    }

    // Relíquia antiga amagada (abans el caganer): cristall brillant sobre un pedestal. Mira cap a -Z.
    public static Node3D CaganerFigure(Node3D parent, Vector3 at, float s = 1)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        Cyl(root, new(0, .2f * s, 0), .42f * s, .4f * s, new("9a7a5a"), 8);
        Cyl(root, new(0, .45f * s, 0), .3f * s, .12f * s, new("7d5f45"), 8);
        var crystal = Mesh(root, new CylinderMesh { TopRadius = 0, BottomRadius = .22f * s, Height = .7f * s, RadialSegments = 6 }, new(0, .85f * s, 0), new("4de1ff"), true);
        ((StandardMaterial3D)crystal.MaterialOverride).EmissionEnergyMultiplier = 2.2f;
        var bottom = Mesh(root, new CylinderMesh { TopRadius = .22f * s, BottomRadius = 0, Height = .3f * s, RadialSegments = 6 }, new(0, .36f * s, 0), new("4de1ff"), true);
        ((StandardMaterial3D)bottom.MaterialOverride).EmissionEnergyMultiplier = 2.2f;
        foreach (float a in new[] { 0f, 2.1f, 4.2f })
            Box(root, new(Mathf.Sin(a) * .38f * s, .42f * s, Mathf.Cos(a) * .38f * s), new(.08f * s, .08f * s, .08f * s), Gold, true);
        return root;
    }

    // Vehicle de la caravana: oruga de càrrega amb antena i fanal. Mira cap a -Z.
    private static Node3D Crawler(Node3D parent, Vector3 at, Color paint, float s = 1)
    {
        var root = new Node3D { Position = at }; parent.AddChild(root);
        foreach (float x in new[] { -.9f, .9f }) Box(root, new(x * s, .45f * s, 0), new(.5f * s, .9f * s, 3.2f * s), DarkMetal);
        Box(root, new(0, 1.35f * s, .2f * s), new(1.9f * s, 1.1f * s, 2.6f * s), paint);
        Box(root, new(0, 1.9f * s, -.9f * s), new(1.2f * s, .7f * s, .9f * s), new("8a7f70"));
        Box(root, new(0, 1.95f * s, -1.36f * s), new(.9f * s, .3f * s, .04f * s), new("ffd27a"), true);
        Rod(root, new(.6f * s, 1.9f * s, .9f * s), new(.7f * s, 3.2f * s, 1 * s), .06f * s, Metal);
        Bulb(root, new(.7f * s, 3.25f * s, 1 * s), 0, .12f * s);
        for (int i = 0; i < 3; i++) Present(root, new((i - 1) * .55f * s, 2.15f * s, .8f * s), i == 1 ? Gold : Ice, .5f * s);
        return root;
    }

    // Ruïnes antigues (abans el pessebre): plataforma, columnes trencades, arc, obelisc brillant
    // i una caravana de vehicles de càrrega que hi arriba.
    public static Node3D Nativity(Node3D parent, out Node3D kings)
    {
        var root = new Node3D(); parent.AddChild(root);
        var stone = new Color("c9a27a"); var darkStone = new Color("a07f5e");
        Box(root, new(0, .25f, 0), new(22, .5f, 14), darkStone);
        Box(root, new(0, .6f, 1), new(16, .3f, 9), stone);
        for (int i = 0; i < 6; i++)
        {
            foreach (float z in new[] { -2.5f, 4.5f })
            {
                float h = (i * 37 + (z > 0 ? 11 : 0)) % 5 == 0 ? 2.2f : 5.5f + (i % 3) * .8f;
                Cyl(root, new(-6.5f + i * 2.6f, .75f + h * .5f, z), .55f, h, stone, 10);
                if (h > 3) Box(root, new(-6.5f + i * 2.6f, .85f + h, z), new(1.5f, .35f, 1.5f), darkStone);
            }
        }
        // Arc d'entrada.
        foreach (float x in new[] { -2.2f, 2.2f }) Box(root, new(x, 3.3f, -4.8f), new(1.1f, 6, 1.1f), darkStone);
        Box(root, new(0, 6.6f, -4.8f), new(5.8f, .9f, 1.3f), stone);
        // Obelisc central amb el cristall de les ruïnes.
        Box(root, new(0, 3.5f, 1.2f), new(1.6f, 6, 1.6f), new("8a6a4c"));
        var top = Mesh(root, new CylinderMesh { TopRadius = 0, BottomRadius = 1.1f, Height = 1.8f, RadialSegments = 4 }, new(0, 7.4f, 1.2f), stone);
        top.RotationDegrees = new(0, 45, 0);
        for (int i = 0; i < 4; i++) Box(root, new(0, 2 + i * 1.2f, .38f), new(.8f, .16f, .05f), Ice, true);
        Star(root, new(0, 9.4f, 1.2f), 1.1f, Gold);
        // Runes escampades.
        for (int i = 0; i < 9; i++)
        {
            var block = Box(root, new(-9 + (i * 37 % 18), .7f, -6 + (i * 53 % 12)), new(1.2f + i % 3 * .4f, .8f, 1f), darkStone);
            block.RotationDegrees = new(i * 7 % 20, i * 41, i * 13 % 15);
        }
        // Caravana de tres vehicles de càrrega camí de les ruïnes.
        kings = new Node3D { Name = "Kings" }; root.AddChild(kings);
        var paints = new[] { new Color("b8473f"), new Color("3a8fb7"), new Color("d9a03a") };
        for (int i = 0; i < 3; i++)
        {
            var group = new Node3D { Position = new(-9 + i * 3.6f, 0, -4.5f - i * .3f), RotationDegrees = new(0, -78, 0) };
            kings.AddChild(group);
            Crawler(group, Vector3.Zero, paints[i], .85f);
        }
        return root;
    }
}

}
