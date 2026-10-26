// Migrated from Scripts/SnowTrack.cs; Unity bridge in Port/.
using Godot;
using System;

namespace SantaDrift {

public partial class SnowTrack : Node3D
{
    public const int Samples = 480;
    public const float HalfWidth = 12;
    public const float RouteScale = 1.6f;
    public static readonly string[] CircuitNames={"Canyó Roig","Mar de Dunes","Port de Sal"};
    public static int Circuit {get;private set;}
    public static string CircuitName=>CircuitNames[Circuit];
    private static Vector3[] _sampleCenters;
    public static void Select(int circuit)
    {
        Circuit=Mathf.Clamp(circuit,0,CircuitNames.Length-1);
        _sampleCenters=new Vector3[Samples];
        for(int i=0;i<Samples;i++)_sampleCenters[i]=Point(i*Mathf.Tau/Samples);
        // El pessebre va a la banda exterior de la recta final; el caganer s'amaga a la vora de la pista.
        var probe=Point(PessebreAngle);
        PessebreSide=(probe+Side(PessebreAngle)*20).Length()>probe.Length()?1:-1;
        float caganerLane=PessebreSide*(HalfWidth+BermPeak+.25f);
        CaganerSpot=Surface(PessebreAngle+CaganerOffset,caganerLane)+Vector3.Up*Berm(PessebreAngle+CaganerOffset,caganerLane);
    }
    // Límits de la pista: a terra hi ha un marge de neu continu; als viaductes, les baranes.
    public const float BermFoot=1,BermPeak=2.9f,BermOuter=4.4f,BermHeight=1.3f;
    public static float ViaductBlend(float t)=>Mathf.SmoothStep(2.5f,4f,Point(t).Y);
    public static float EdgeLimit(float t)=>Mathf.Lerp(HalfWidth+2,HalfWidth-.6f,ViaductBlend(t));
    public static float PostLane(float t)=>Mathf.Lerp(HalfWidth+4.1f,HalfWidth+.45f,ViaductBlend(t));
    public static float Berm(float t,float lane)
    {
        float x=Mathf.Abs(lane)-HalfWidth;
        float h=x<BermPeak?Mathf.SmoothStep(BermFoot,BermPeak,x):1-Mathf.SmoothStep(BermPeak,BermOuter,x);
        return h*BermHeight*(1-ViaductBlend(t));
    }
    public const float PessebreAngle=6.0f,CaganerOffset=.045f;
    public static int PessebreSide {get;private set;}=1;
    public static Vector3 CaganerSpot {get;private set;}
    public static Vector3 PessebreCenter=>new Vector3(Point(PessebreAngle).X,0,Point(PessebreAngle).Z)+Side(PessebreAngle)*PessebreSide*(HalfWidth+12);
    private Node3D _kings;
    public override void _Process(double delta)
    {
        float time=Time.GetTicksMsec()/1000f;
        for(int i=0;i<Art.Bulbs.Length;i++)Art.Bulbs[i].EmissionEnergyMultiplier=1.1f+1.6f*Mathf.Max(0,Mathf.Sin(time*2.1f+i*1.7f));
        // La caravana de vehicles de càrrega es balanceja sobre les erugues.
        if(_kings!=null)for(int i=0;i<_kings.GetChildCount();i++)
        {
            var group=_kings.GetChild<Node3D>(i);
            group.Position=new(group.Position.X,Mathf.Abs(Mathf.Sin(time*1.8f+i*1.1f))*.12f,group.Position.Z);
        }
    }
    private static Vector3[] Waypoints=>Routes[Circuit];
    private static readonly Vector3[][] Routes = { new Vector3[] {
        new(0,0,72), new(36,2,70), new(63,12,52), new(70,20,24),
        new(65,24,0), new(70,18,-27), new(54,9,-56), new(29,4,-73),
        new(0,2,-73), new(-28,7,-78), new(-59,17,-59), new(-72,25,-30),
        new(-65,23,0), new(-70,15,27), new(-59,6,55), new(-30,1,72)
    }, new Vector3[] {
        new(0,0,80),new(38,1,77),new(72,3,57),new(90,6,27),new(87,8,-5),new(70,5,-35),new(45,3,-59),new(20,1,-85),
        new(-14,0,-92),new(-51,2,-77),new(-75,5,-48),new(-84,8,-16),new(-80,7,18),new(-62,4,43),new(-45,2,69),new(-24,0,82)
    }, new Vector3[] {
        new(0,0,82),new(33,1,78),new(58,2,60),new(65,4,33),new(58,6,5),new(65,4,-24),new(55,2,-55),new(28,1,-72),
        new(0,0,-72),new(-33,1,-77),new(-66,3,-62),new(-86,5,-32),new(-85,7,0),new(-73,5,28),new(-58,2,55),new(-32,0,77)
    }};
    public readonly struct JumpSection { public readonly float Start,Lip,Rise,Impulse;public JumpSection(float start,float lip,float rise,float impulse){Start=start;Lip=lip;Rise=rise;Impulse=impulse;} }
    public static JumpSection[] Jumps=>JumpSets[Circuit];
    private static readonly JumpSection[][] JumpSets = { new JumpSection[] {
        new(.53f, .69f, 2.8f, 8.5f),
        new(2.48f, 2.62f, 3.4f, 10),
        new(5.28f, 5.43f, 2.8f, 9)
    }, new JumpSection[] {new(.53f,.69f,1.8f,7),new(2.48f,2.62f,2.2f,8),new(5.28f,5.43f,2,7.5f)},
       new JumpSection[] {new(.53f,.69f,2.2f,8),new(2.48f,2.62f,2.4f,8.5f),new(5.28f,5.43f,2.2f,8)}};
    public static Vector3 Point(float t)
    {
        float s = Mathf.PosMod(t, Mathf.Tau) / Mathf.Tau * Waypoints.Length;
        int i = Mathf.FloorToInt(s); float u = s - i; int n = Waypoints.Length;
        var a = Waypoints[(i + n - 1) % n]; var b = Waypoints[i % n];
        var c = Waypoints[(i + 1) % n]; var d = Waypoints[(i + 2) % n];
        var point = .5f * ((2 * b) + (-a + c) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (-a + 3 * b - 3 * c + d) * u * u * u);
        return new(point.X*RouteScale,point.Y,point.Z*RouteScale);
    }
    public static Vector3 Tangent(float t) => (Point(t + .001f) - Point(t - .001f)).Normalized();
    public static Vector3 Side(float t) => Tangent(t).Cross(Vector3.Up).Normalized();
    public static float Heading(float t) { var d = Tangent(t); return Mathf.Atan2(-d.X, -d.Z); }
    public static float Bank(float t)
    {
        float bend = Mathf.AngleDifference(Heading(t - .055f), Heading(t + .055f));
        float heightWeight = Mathf.SmoothStep(0, 8, Mathf.Max(0, Point(t).Y));
        return Mathf.Clamp(bend * 1.5f, -.4f, .4f) * heightWeight;
    }
    public static float RampHeight(float t)
    {
        t = Mathf.PosMod(t, Mathf.Tau);
        foreach (var j in Jumps)
            if (t >= j.Start && t < j.Lip) { float u = (t - j.Start) / (j.Lip - j.Start); return j.Rise * u * u; }
        return 0;
    }
    public static Vector3 Deck(float t, float lane) => Point(t) + Side(t) * lane + Vector3.Up * Mathf.Tan(Bank(t)) * lane;
    public static Vector3 Surface(float t, float lane = 0) => Deck(t, lane) + Vector3.Up * RampHeight(t);
    public static Vector3 SurfaceAt(Vector3 position)
    {
        float t = Nearest(position); float lane = (position - Point(t)).Dot(Side(t));
        return new(position.X, Surface(t, lane).Y + Berm(t, lane), position.Z);
    }
    // Use an analytic ramp slope so the take-off edge does not produce a downward normal.
    public static Vector3 SurfaceForward(float t, float lane)
    {
        var v = (Deck(t + .001f, lane) - Deck(t - .001f, lane)) / .002f;
        float angle = Mathf.PosMod(t, Mathf.Tau);
        foreach (var j in Jumps)
            if (angle >= j.Start && angle < j.Lip) v.Y += 2 * j.Rise * (angle - j.Start) / Mathf.Pow(j.Lip - j.Start, 2);
        return v.Normalized();
    }
    public static Basis Frame(float t, float lane = 0)
    {
        var right = (Side(t) + Vector3.Up * Mathf.Tan(Bank(t))).Normalized();
        var back = -SurfaceForward(t, lane);
        var up = back.Cross(right).Normalized();
        return new Basis(up.Cross(back).Normalized(), up, back);
    }

    public static float Nearest(Vector3 position)
    {
        if(_sampleCenters==null)Select(Circuit);
        float best = float.MaxValue, t = 0;
        for (int i = 0; i < Samples; i++)
        {
            float a = i * Mathf.Tau / Samples;
            var offset = _sampleCenters[i] - position; offset.Y = 0;
            float d = offset.LengthSquared();
            if (d < best) { best = d; t = a; }
        }
        // Refine between samples so movement and pickups do not snap to the grid.
        float step = Mathf.Tau / Samples;
        var from = Point(t - step); var to = Point(t + step); var segment = to - from; segment.Y = 0;
        var relative = position - from; relative.Y = 0;
        float fraction = Mathf.Clamp(relative.Dot(segment) / Mathf.Max(segment.LengthSquared(), .0001f), 0, 1);
        return Mathf.PosMod(t - step + 2 * step * fraction, Mathf.Tau);
    }

    public override void _Ready()
    {
        Art.Box(this, new(0, -.32f, 0), new(700, .6f, 700), Circuit==2?new("e6d8bf"):new("d9a66b"));
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < Samples; i++)
        {
            float a = i * Mathf.Tau / Samples, b = (i + 1) * Mathf.Tau / Samples;
            var p0 = Surface(a, -HalfWidth) + Vector3.Up * .025f;
            var p1 = Surface(a, HalfWidth) + Vector3.Up * .025f;
            var p2 = Surface(b, -HalfWidth) + Vector3.Up * .025f;
            var p3 = Surface(b, HalfWidth) + Vector3.Up * .025f;
            foreach (var (p,t) in new[] { (p0,a), (p2,b), (p1,a), (p1,a), (p2,b), (p3,b) }) { surface.SetNormal(Frame(t).Y); surface.AddVertex(p); }
        }
        var ice = Art.Material(Circuit==1?new("c9955c"):Circuit==2?new("bfb3a0"):new("b07448"));
        ice.Roughness = .8f;
        AddChild(new MeshInstance3D { Mesh = surface.Commit(), MaterialOverride = ice });
        BuildViaduct();
        BuildJumpSigns();
        BuildChristmasLandmark();

        // Trackside chevrons announce the S bends before they enter the camera view.
        foreach (float t in new[] { 1.2f, 1.5f, 1.85f, 3.02f, 3.25f, 4.4f, 4.7f, 5.05f })
        {
            var marker = new Node3D { Position = Surface(t, PostLane(t)+1.2f) + Vector3.Up * Berm(t, PostLane(t)+1.2f), Rotation = new(0, Heading(t), 0) }; AddChild(marker);
            Art.Box(marker, new(0, 1.2f, 0), new(.15f, 2.4f, .15f), new("4b4f5c"));
            Art.Box(marker, new(0, 2.1f, 0), new(2.2f, 1, .16f), new("2a2c35"));
            marker.AddChild(new Label3D { Text = "> > >", FontSize = 72, PixelSize = .008f, Position = new(0, 2.1f, .12f), Modulate = Art.Gold, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });
        }

        BuildBerms();
        // Pals festius a la carena del marge (o just fora de la barana, als viaductes).
        for (int i = 0; i < 120; i++)
        {
            float t = i * Mathf.Tau / 120;
            foreach (int s in new[] { -1, 1 })
            {
                var edge = Surface(t, PostLane(t) * s) + Vector3.Up * Berm(t, PostLane(t));
                if (i % 3 == 0)
                {
                    Art.Box(this, edge + Vector3.Up * .7f, new(.14f, 1.4f, .14f), i % 2 == 0 ? new("ff8a3d") : new("3a3d48"));
                    Art.Bulb(this, edge + Vector3.Up * 1.48f, i / 3, .18f);
                    // Garlanda de llums penjada fins al pal següent.
                    float tn = (i + 3) * Mathf.Tau / 120;
                    var next = Surface(tn, PostLane(tn) * s) + Vector3.Up * Berm(tn, PostLane(tn));
                    for (int b = 1; b < 4; b++)
                    {
                        float u = b / 4f;
                        Art.Bulb(this, edge.Lerp(next, u) + Vector3.Up * (1.42f - Mathf.Sin(u * Mathf.Pi) * .45f), i / 3 + b, .1f);
                    }
                }
            }
        }
        // Start / finish arch spans the road, perpendicular to its tangent.
        var arch = new Node3D { Position = Point(0), Rotation = new(0, Heading(0), 0) };
        AddChild(arch);
        float archHalf = PostLane(0);
        foreach (float x in new[] { -archHalf, archHalf })
        {
            Art.Box(arch, new(x, 3, 0), new(.6f, 6, .6f), new("3a3d48"));
            for (int i = 0; i < 6; i++) Art.Box(arch, new(x, .5f + i, 0), new(.63f, .38f, .63f), new("ff8a3d"));
        }
        Art.Box(arch, new(0, 5.7f, 0), new(archHalf*2+1, 1.25f, .5f), new("2a2c35"));
        for (int b = 0; b < 21; b++) Art.Bulb(arch, new(-archHalf + b * archHalf / 10, 4.92f - Mathf.Sin(b / 20f * Mathf.Pi * 4) * .12f, .3f), b, .14f);
        foreach (float x in new[] { -archHalf, archHalf })
            for (int b = 0; b < 6; b++) Art.Bulb(arch, new(x + (x > 0 ? -.32f : .32f), .8f + b * .85f, .3f), b + 2, .12f);
        BuildPessebre();
        var sign = new Label3D { Text = "DUST RUNNERS", FontSize = 110, PixelSize = .008f, Position = new(0, 5.74f, .28f), Modulate = Art.Gold, OutlineSize = 8, NoDepthTest = false, Billboard = BaseMaterial3D.BillboardModeEnum.Disabled };
        arch.AddChild(sign);
        for (int x = 0; x < (int)(HalfWidth*2); x++)
            for (int z = 0; z < 2; z++) Art.Box(arch, new(-HalfWidth+.5f+x, .05f, z - .5f), new(1, .035f, 1), (x + z) % 2 == 0 ? new("2a2c35") : Colors.White);

        var rng = new RandomNumberGenerator { Seed = (ulong)(221225+Circuit*71) };
        for (int i = 0; i < (Circuit==1?290:145); i++)
        {
            var pos = new Vector3(rng.RandfRange(-150, 150), 0, rng.RandfRange(-145, 145));
            float t = Nearest(pos);
            var offset=Point(t)-pos;offset.Y=0;
            if (offset.Length() < HalfWidth + 5) continue;
            if (new Vector2(pos.X - PessebreCenter.X, pos.Z - PessebreCenter.Z).Length() < 20) continue;
            float scale = rng.RandfRange(.8f, 1.8f);
            if (i % 3 == 0)
            {
                // Cactus: tronc i dos braços.
                var green = new Color("4f7d3a");
                Art.Cyl(this, pos + Vector3.Up * 2.2f * scale, .4f * scale, 4.4f * scale, green, 8);
                foreach (int s in new[] { -1, 1 })
                {
                    Art.Cyl(this, pos + new Vector3(s * .75f * scale, 2f * scale, 0), .26f * scale, .35f * scale, green, 6).RotationDegrees = new(0, 0, 90);
                    Art.Cyl(this, pos + new Vector3(s * .95f * scale, (2.6f + (s > 0 ? .4f : 0)) * scale, 0), .26f * scale, 1.3f * scale, green, 6);
                }
            }
            else
            {
                // Agulla de roca amb estrats de colors.
                Color[] strata = { new("a85a34"), new("c47a45"), new("8f4a2c") };
                float h = 0;
                for (int tier = 0; tier < 3; tier++)
                {
                    float height = (2.2f - tier * .4f) * scale * 1.6f, radius = (1.6f - tier * .38f) * scale;
                    var block = Art.Mesh(this, new CylinderMesh { TopRadius = radius * .85f, BottomRadius = radius, Height = height, RadialSegments = 7 }, pos + Vector3.Up * (h + height * .5f), strata[(tier + i) % 3]);
                    block.RotationDegrees = new(0, i * 23 + tier * 40, 0);
                    h += height;
                }
                // Les agulles properes a la pista porten balises de neó.
                if (offset.Length() < HalfWidth + 22 && i % 2 == 0) Art.Bulb(this, pos + Vector3.Up * (h + .35f), i, .25f * scale);
            }
        }
        for (int i = 0; i < (Circuit==2?28:9); i++)
        {
            float angle=i*Mathf.Tau/28;
            if(Circuit==2&&Mathf.Abs(Mathf.AngleDifference(angle,PessebreAngle))<.4f)continue;
            var pos = Circuit==2?Surface(angle,(i%2==0?1:-1)*(HalfWidth+9)):new Vector3(-25 + i * 7, 0, -8 - (i % 3) * 9);
            var house = new Node3D { Position = pos }; AddChild(house);
            if(Circuit==2)house.Rotation=new(0,Heading(angle),0);
            // Habitatge de tova amb cúpula i finestres il·luminades.
            var wall = i % 2 == 0 ? new Color("d9b58a") : new Color("c99a6a");
            Art.Box(house, new(0, 1.6f, 0), new(4.6f, 3.2f, 4), wall);
            var dome = Art.Ball(house, new(0, 3.2f, 0), 2.1f, new Color("e8d3b0")); dome.Scale = new(1, .7f, .95f);
            Art.Cyl(house, new(1.4f, 4.3f, 1), .12f, 1.6f, Art.Metal, 6);
            Art.Ball(house, new(1.4f, 5.15f, 1), .3f, Art.Metal);
            foreach (float x in new[] { -1.2f, 1.2f }) Art.Box(house, new(x, 1.9f, 2.02f), new(.8f, 1.05f, .08f), Art.Gold, true);
        }
        // Altiplans llunyans (mesas) amb estrats.
        for (int i = 0; i < 22; i++)
        {
            float t2 = i * Mathf.Tau / 22;
            float height = 45 + i % 4 * 12, radius = 34 + i % 3 * 8;
            var p = new Vector3(Mathf.Sin(t2) * 250, height * .5f - 2, Mathf.Cos(t2) * 250);
            Art.Mesh(this, new CylinderMesh { TopRadius = radius * .78f, BottomRadius = radius, Height = height, RadialSegments = 9 }, p, new("b8693f"));
            Art.Mesh(this, new CylinderMesh { TopRadius = radius * .8f, BottomRadius = radius * .84f, Height = 5, RadialSegments = 9 }, p + Vector3.Up * (height * .18f), new("d9905a"));
        }
    }

    private void BuildPessebre()
    {
        var nativity = Art.Nativity(this, out _kings);
        nativity.Position = PessebreCenter;
        var road = Point(PessebreAngle); road.Y = 0;
        nativity.LookAt(road + Tangent(PessebreAngle) * 6, Vector3.Up);
        AddChild(new Label3D { Text = "RUÏNES ANTIGUES", Position = PessebreCenter + Vector3.Up * 10.5f, FontSize = 70, PixelSize = .014f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold, OutlineSize = 12 });
        // La relíquia: petita, a la vora de la pista, prop de les ruïnes.
        var caganer = Art.CaganerFigure(this, CaganerSpot, 1.15f);
        caganer.Rotation = new(0, Heading(PessebreAngle + CaganerOffset) + (PessebreSide > 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2), 0);
    }
    // Marge de neu continu a cada costat: es fon cap a zero en entrar als viaductes.
    private void BuildBerms()
    {
        float[] profile = { BermFoot - .3f, BermFoot + .5f, (BermFoot + BermPeak) * .5f, BermPeak - .4f, BermPeak, BermPeak + .45f, (BermPeak + BermOuter) * .5f, BermOuter, BermOuter + .4f };
        foreach (int s in new[] { -1, 1 })
        {
            var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 V(float t, float x) => Surface(t, s * (HalfWidth + x)) + Vector3.Up * (Berm(t, HalfWidth + x) + .03f);
            for (int i = 0; i < Samples; i++)
            {
                float a = i * Mathf.Tau / Samples, b = (i + 1) * Mathf.Tau / Samples;
                if (ViaductBlend(a) > .97f && ViaductBlend(b) > .97f) continue;
                for (int k = 0; k < profile.Length - 1; k++)
                {
                    var p0 = V(a, profile[k]); var p1 = V(a, profile[k + 1]); var p2 = V(b, profile[k]); var p3 = V(b, profile[k + 1]);
                    var n = (p2 - p0).Cross(p1 - p0).Normalized(); if (n.Y < 0) n = -n;
                    foreach (var p in s > 0 ? new[] { p0, p2, p1, p1, p2, p3 } : new[] { p0, p1, p2, p1, p3, p2 }) { tool.SetNormal(n); tool.AddVertex(p); }
                }
            }
            var snow = Art.Material(Circuit==2?new("efe7d6"):new("e0ae72")); snow.Roughness = .9f; snow.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            snow.EmissionEnabled = true; snow.Emission = new("5a3a20"); snow.EmissionEnergyMultiplier = .35f; // marge de sorra
            AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = snow });
        }
    }
    private void BuildViaduct()
    {
        for (int i = 0; i < 180; i++)
        {
            float a = i * Mathf.Tau / 180, b = (i + 1) * Mathf.Tau / 180;
            if (Point(a).Y < 4) continue;
            foreach (int side in new[] { -1, 1 })
            {
                var p = Surface(a, side * (HalfWidth+.3f)); var q = Surface(b, side * (HalfWidth+.3f));
                Art.Box(this, p + Vector3.Up * .6f, new(.2f, 1.6f, .2f), Art.Gold);
                var rail = Art.Box(this, (p + q) * .5f + Vector3.Up * 1.3f, new(.16f, .18f, p.DistanceTo(q) + .1f), new("a0522d"));
                rail.LookAt(q + Vector3.Up * 1.3f);
                if (i % 3 == 0) Art.Ball(this, p + Vector3.Up * 1.55f, .16f, Art.Ice);
                if (i % 6 == 0)
                {
                    float h = Mathf.Max(.5f, p.Y - .5f);
                    Art.Box(this, new(p.X, h * .5f, p.Z), new(.8f, h, .8f), new("6b5a4a"));
                    Art.Box(this, p - Vector3.Up * .6f, new(1.8f, .7f, 2.2f), new("a0522d"));
                }
            }
            // A dark structural deck under the snow makes the elevation legible.
            var beam = Art.Box(this, (Point(a) + Point(b)) * .5f - Vector3.Up * .45f, new(HalfWidth*2+.8f, .75f, Point(a).DistanceTo(Point(b)) + .2f), new("5a4535"));
            beam.Basis = Frame((a+b)*.5f);
        }
    }
    private void BuildJumpSigns()
    {
        for (int i = 0; i < Jumps.Length; i++)
        {
            var j = Jumps[i];
            for (int rib = 0; rib < 8; rib++)
            {
                float t = Mathf.Lerp(j.Start, j.Lip - .006f, rib / 7f);
                var strip = Art.Box(this, Surface(t) + Vector3.Up * .08f, new(HalfWidth*2-1, .06f, .3f), rib % 2 == 0 ? Art.Gold : Art.Red);
                strip.Basis = Frame(t);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var post = Surface(j.Start, s * PostLane(j.Start)) + Vector3.Up * Berm(j.Start, PostLane(j.Start));
                Art.Box(this, post + Vector3.Up * 1.5f, new(.25f, 3, .25f), Art.Red);
                AddChild(new Label3D { Text = $"SALT {i + 1}\nESPAI: TRUC", Position = post + Vector3.Up * 3.4f, FontSize = 45, PixelSize = .009f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold, OutlineSize = 9 });
            }
        }
        foreach (var (t,text) in new[] { (.95f,CircuitName.ToUpper()), (3.65f,Circuit==0?"PONT DEL VENT":Circuit==1?"DUNES ALTES":"MOLL DE SAL"), (5.78f,"BAIXADA DEL CANYÓ") })
            AddChild(new Label3D { Text = text, Position = Surface(t, -10) + Vector3.Up * 5, FontSize = 65, PixelSize = .012f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Ice, OutlineSize = 12 });
    }
    // Torre de comunicacions al centre del circuit (abans, l'avet de Nadal).
    private void BuildChristmasLandmark()
    {
        var origin = new Vector3(-2, 0, 10);
        Art.Box(this, origin + Vector3.Up * 1, new(9, 2, 9), new("6b5a4a"));
        Art.Mesh(this, new CylinderMesh { TopRadius = 1.2f, BottomRadius = 3.2f, Height = 30, RadialSegments = 8 }, origin + Vector3.Up * 17, new("8a8f9c"));
        for (int ring = 0; ring < 4; ring++)
        {
            var band = Art.Mesh(this, new TorusMesh { InnerRadius = 3.2f - ring * .45f, OuterRadius = 3.8f - ring * .45f, Rings = 24, RingSegments = 6 }, origin + Vector3.Up * (8 + ring * 6), ring % 2 == 0 ? new("ff8a3d") : new("3a3d48"));
            for (int b = 0; b < 8; b++)
            {
                float a = b * Mathf.Tau / 8 + ring * .4f;
                Art.Bulb(this, origin + new Vector3(Mathf.Cos(a) * (3.6f - ring * .45f), 8.3f + ring * 6, Mathf.Sin(a) * (3.6f - ring * .45f)), b + ring, .3f);
            }
        }
        foreach (int s in new[] { -1, 1 })
        {
            var dish = Art.Mesh(this, new CylinderMesh { TopRadius = 2.6f, BottomRadius = .3f, Height = 1.2f, RadialSegments = 12 }, origin + new Vector3(s * 2.4f, 27, 0), new("c9ccd6"));
            dish.RotationDegrees = new(0, 0, s * -60);
        }
        var beacon = Art.Glow(this, origin + Vector3.Up * 33.5f, 1.4f, new("ff5a36"));
        ((StandardMaterial3D)beacon.MaterialOverride).EmissionEnergyMultiplier = 2.6f;
    }
}

}
