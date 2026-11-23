// Peces de decorat i obstacles. Cada una es pot substituir per un model de l'alumnat (vegeu Alumnat/Slots.cs).
using SantaDrift.Engine;

namespace SantaDrift {

public static partial class Art
{
    // Avet nevat. Amb scale = 1 fa 5,2 m d'alt.
    public static void Pine(Node3D parent, Vector3 pos, float scale, bool lights, int seed)
    {
        bool hasModel = Alumnat.Models.Place("avet", parent, pos, scale);
        if (lights)
            for (int b = 0; b < 7; b++)
            {
                float a = b * 2.4f + seed;
                float h = (1.6f + b * .55f) * scale;
                float r = (1.55f - b * .17f) * scale;
                Bulb(parent, pos + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r), b + seed, .13f * scale);
            }
        if (hasModel) return;
        Box(parent, pos + Vector3.Up * scale, new(.45f, 2 * scale, .45f), new("594552"));
        for (int tier = 0; tier < 3; tier++)
        {
            var top = pos + Vector3.Up * (1.7f + tier * 1.05f) * scale;
            Cone(parent, top, (1.7f - tier * .35f) * scale, 2.7f * scale, new("24636b"));
            Cone(parent, top + Vector3.Up * .42f * scale, (1.35f - tier * .3f) * scale, 2.0f * scale, new("e1eef7"));
        }
    }

    // Casa del poble (4,6 x 4 m de planta). Mira cap a -Z.
    public static Node3D House(Node3D parent, Vector3 pos, float heading, int variant)
    {
        var house = new Node3D { Position = pos, Rotation = new(0, heading, 0) }; parent.AddChild(house);
        if (Alumnat.Models.Place("casa", house, Vector3.Zero)) return house;
        Box(house, new(0, 1.7f, 0), new(4.6f, 3.4f, 4), variant % 2 == 0 ? new("a45362") : new("3c7b85"));
        var roof = Cone(house, new(0, 4, 0), 3.8f, 2.4f, new("ecf4ff")); roof.Mesh = new CylinderMesh { TopRadius = 0, BottomRadius = 3.8f, Height = 2.4f, RadialSegments = 4 }; roof.RotationDegrees = new(0, 45, 0);
        foreach (float x in new[] { -1.2f, 1.2f }) Box(house, new(x, 1.9f, 2.02f), new(.8f, 1.05f, .08f), Gold, true);
        return house;
    }

    // Pal de llums de la vora de la pista.
    public static void LightPost(Node3D parent, Vector3 foot, int index)
    {
        if (Alumnat.Models.Place("fanal", parent, foot)) return;
        Box(parent, foot + Vector3.Up * .7f, new(.14f, 1.4f, .14f), index % 2 == 0 ? Red : Colors.White);
        Bulb(parent, foot + Vector3.Up * 1.48f, index / 3, .18f);
    }

    // Ninot de neu que fa d'obstacle a la pista.
    public static void SnowmanObstacle(Node3D parent)
    {
        if (Alumnat.Models.Place("ninot-obstacle", parent, Vector3.Zero)) return;
        Ball(parent, new(0, .85f, 0), .9f, Colors.White);
        Ball(parent, new(0, 1.85f, 0), .6f, Colors.White);
        Box(parent, new(0, 2.3f, 0), new(1.2f, .1f, 1.2f), new("203647"));
        Box(parent, new(0, 2.55f, 0), new(.75f, .5f, .75f), new("203647"));
        Ball(parent, new(-.2f, 1.95f, -.55f), .07f, new("203647"));
        Ball(parent, new(.2f, 1.95f, -.55f), .07f, new("203647"));
        Box(parent, new(0, 1.48f, 0), new(1.1f, .18f, 1), Red);
    }

    // Bola de neu gegant que rodola d'un costat a l'altre (el node que la conté gira).
    public static void GiantSnowball(Node3D parent)
    {
        var ball = new Node3D { Position = new(0, 1.3f, 0) }; parent.AddChild(ball);
        if (Alumnat.Models.Place("bola-de-neu", ball, new(0, -1.3f, 0))) return;
        Ball(ball, Vector3.Zero, 1.3f, Colors.White);
        Ball(ball, new(.65f, .8f, .2f), .33f, new("bfd9eb"));
    }

    // Arbre de Nadal gegant del circuit (24 m sense l'estrella).
    public static void GiantTree(Node3D parent, Vector3 origin)
    {
        if (Alumnat.Models.Place("arbre-gegant", parent, origin)) return;
        Box(parent, origin + Vector3.Up * 4, new(2.5f, 8, 2.5f), new("725768"));
        for (int tier = 0; tier < 5; tier++)
        {
            float y = 7 + tier * 5, radius = 12 - tier * 2;
            Cone(parent, origin + Vector3.Up * y, radius, 13, new("286c61"));
            Cone(parent, origin + Vector3.Up * (y + 3.5f), radius * .46f, 6, new("e3f3ff"));
            for (int ornament = 0; ornament < 12; ornament++)
            {
                float angle = ornament * Mathf.Tau / 12 + tier * .35f;
                var p = origin + new Vector3(Mathf.Cos(angle) * radius * .76f, y - 3.5f, Mathf.Sin(angle) * radius * .76f);
                Ball(parent, p, .48f, ornament % 2 == 0 ? Red : Gold);
            }
        }
    }
}

}
