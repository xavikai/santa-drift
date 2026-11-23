// Migrated from Scripts/SnowTrack.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using SantaDrift.Alumnat;
using System;

namespace SantaDrift {

public partial class SnowTrack : Node3D
{
    public const int Samples = 480;
    // Pistes amples com al Mario Kart 8: 40 m d'asfalt nevat i circuits d'aproximadament 1 km per volta.
    public const float HalfWidth = 20;
    public const float RouteScale = 2.0f;
    // Els carrils dels elements de la pista es van dissenyar per a una mitja amplada de 12 m.
    public const float LaneScale = HalfWidth / 12f;
    public static readonly string[] BuiltInNames={"Viaducte Polar","Bosc dels Rens","Poble de Nadal"};
    public const int BuiltInCount=3;
    public static readonly string[] BuiltInKeys = { "viaducte-polar", "bosc-dels-rens", "poble-de-nadal" };
    // Circuits fets amb el constructor de peces (Assets/ALUMNAT/Circuits) després dels tres originals.
    public static int CircuitCount=>BuiltInCount+Circuits.CircuitPlan.Loaded.Count;
    public static string[] CircuitNames{get{var names=new string[CircuitCount];for(int i=0;i<names.Length;i++)names[i]=i<BuiltInCount?BuiltInNames[i]:Circuits.CircuitPlan.Loaded[i-BuiltInCount].Name;return names;}}
    public static Circuits.CircuitPlan Plan=>Circuit>=BuiltInCount&&Circuit-BuiltInCount<Circuits.CircuitPlan.Loaded.Count?Circuits.CircuitPlan.Loaded[Circuit-BuiltInCount]:null;
    // Els circuits del constructor es fan com el Poble de Nadal (cases a la vora de la pista).
    static bool Village=>Circuit==2||Plan!=null;
    public static int Circuit {get;private set;}
    public static string CircuitName=>CircuitNames[Circuit];
    private static Vector3[] _sampleCenters;
    public static void Select(int circuit)
    {
        Circuit=Mathf.Clamp(circuit,0,CircuitCount-1);
        _sampleCenters=new Vector3[Samples];
        for(int i=0;i<Samples;i++)_sampleCenters[i]=Point(i*Mathf.Tau/Samples);
        SelectForks();
        // Radi de gir de cada tram: a la banda interior d'un revolt tancat la IA no s'hi pot acostar tant.
        _innerLimit=new float[Samples];_insideSide=new int[Samples];var raw=new float[Samples];
        for(int i=0;i<Samples;i++)
        {
            float a=(i-2)*Mathf.Tau/Samples,b=(i+2)*Mathf.Tau/Samples;
            float turn=Mathf.AngleDifference(Heading(a),Heading(b)),arc=Point(a).DistanceTo(Point(b));
            raw[i]=arc/Mathf.Max(Mathf.Abs(turn),.0001f);
            float bend=(Tangent(b)-Tangent(a)).Dot(Side(i*Mathf.Tau/Samples));
            _insideSide[i]=bend>0?1:-1;
        }
        for(int i=0;i<Samples;i++){float r=float.MaxValue;for(int k=-5;k<=5;k++)r=Mathf.Min(r,raw[(i+k+Samples)%Samples]);_innerLimit[i]=Mathf.Max(5,r*.5f);}
        // El pessebre va a la banda exterior de la recta final; el caganer s'amaga a la vora de la pista.
        var probe=Point(PessebreAngle);
        PessebreSide=(probe+Side(PessebreAngle)*20).Length()>probe.Length()?1:-1;
        float caganerLane=PessebreSide*(HalfWidth+BermPeak+.25f);
        CaganerSpot=Surface(PessebreAngle+CaganerOffset,caganerLane)+Vector3.Up*Berm(PessebreAngle+CaganerOffset,caganerLane);
    }
    // Límits de la pista: a terra hi ha un marge de neu continu; als viaductes i ponts, les baranes; a les gorges, la paret de roca.
    public const float BermFoot=1,BermPeak=2.9f,BermOuter=4.4f,BermHeight=1.3f;
    public static float ViaductBlend(float t)=>Hard(t,1);
    // Alçada absoluta de la calçada a la vora d'un costat (inclou els camins alt i baix de les bifurcacions).
    public static float EdgeY(float t,int side)=>Point(t).Y+BranchHeight(t,side);
    // Calçada enlairada: viaducte, o pont del camí alt (encara que surti de terra, té barana).
    public static float AirBlend(float t,int side)=>Mathf.Max(Mathf.SmoothStep(2.5f,4f,EdgeY(t,side)),Mathf.SmoothStep(.4f,1.2f,BranchHeight(t,side)));
    public static float CliffBlend(float t,int side)
    {
        int f=ForkIndex(t);
        if(f<0||!Forks[f].Gorge||side==Forks[f].UpSide)return 0;
        return Mathf.SmoothStep(.05f,.3f,Ridge(t));
    }
    // 0 = marge de neu tou; 1 = vora dura (barana o paret).
    public static float Hard(float t,int side)=>Mathf.Max(AirBlend(t,side),CliffBlend(t,side));
    public static float EdgeLimit(float t)=>EdgeLimit(t,1);
    public static float EdgeLimit(float t,int side)=>Mathf.Lerp(HalfWidthAt(t)+2,HalfWidthAt(t)-.6f,Hard(t,side));
    public static float PostLane(float t)=>PostLane(t,1);
    public static float PostLane(float t,int side)=>Mathf.Lerp(HalfWidthAt(t)+4.1f,HalfWidthAt(t)+.45f,AirBlend(t,side))+CliffBlend(t,side)*1.4f;
    // Punt on van els pals, cartells i llums de la vora: carena del marge, fora de la barana o dalt de la paret de la gorja.
    public static Vector3 PostPoint(float t,int side)
    {
        float lane=PostLane(t,side);
        var p=Surface(t,side*lane)+Vector3.Up*Berm(t,side*lane);
        float cliff=CliffBlend(t,side);
        if(cliff>0)p.Y=Mathf.Lerp(p.Y,CliffTop(t),cliff);
        return p;
    }
    public static float Berm(float t,float lane)
    {
        float x=Mathf.Abs(lane)-HalfWidthAt(t);
        float h=x<BermPeak?Mathf.SmoothStep(BermFoot,BermPeak,x):1-Mathf.SmoothStep(BermPeak,BermOuter,x);
        return h*BermHeight*(1-Hard(t,lane<0?-1:1));
    }

    // ---- Bifurcacions (com al Mario Kart): la pista s'eixampla, una illa de roca la divideix
    // i cada costat és un camí diferent. El camí ALT puja per un pont amb turbos i acaba amb un salt;
    // el camí BAIX baixa a la vall o passa per una gorja entre parets, amb regals per recollir.
    public readonly struct Fork
    {
        public readonly float Start,End,Rise,Dip;public readonly bool Gorge;public readonly int UpSide;
        public Fork(float start,float end,float rise,float dip,bool gorge,int upSide=1){Start=start;End=end;Rise=rise;Dip=dip;Gorge=gorge;UpSide=upSide;}
        public int LowSide=>-UpSide;
        public float At(float u)=>Start+(End-Start)*u;
        public float U(float t)=>(t-Start)/(End-Start);
    }
    public const float ForkExtra=10,DividerMax=4.5f;
    // Fraccions de la bifurcació: el pont del camí alt s'acaba de cop en aquest punt (salt).
    public const float DropU=.72f;
    private static readonly Fork[][] ForkSets = {
        new Fork[]{ new(2.00f,2.44f,3.5f,5,false), new(3.62f,4.32f,6.5f,7,false) },
        new Fork[]{ new(0.95f,1.60f,6.5f,6,false), new(2.88f,3.58f,6.5f,0,true) },
        new Fork[]{ new(2.88f,3.47f,6,0,true), new(4.38f,5.00f,6.5f,5,false) } };
    public static Fork[] Forks {get;private set;}=ForkSets[0];
    private static void SelectForks()
    {
        var set=Plan!=null?Plan.Forks:ForkSets[Circuit];var chosen=new Fork[set.Length];
        for(int i=0;i<set.Length;i++)
        {
            var f=set[i];float mid=f.At(.5f);
            // El camí alt va per la banda exterior del revolt (més llarg); el baix, per dins.
            float inside=(Tangent(mid+.08f)-Tangent(mid-.08f)).Dot(Side(mid));
            chosen[i]=new Fork(f.Start,f.End,f.Rise,f.Dip,f.Gorge,inside>0?-1:1);
        }
        Forks=chosen;
    }
    private static float[] _innerLimit;private static int[] _insideSide;
    // Carril màxim que pot fer servir la IA a cada costat sense que el revolt "plegui" la trajectòria.
    public static float LaneLimit(float t,int side)
    {
        if(_innerLimit==null)Select(Circuit);
        int i=Mathf.PosMod(Mathf.RoundToInt(Mathf.PosMod(t,Mathf.Tau)/Mathf.Tau*Samples),Samples);
        return side==_insideSide[i]?_innerLimit[i]:float.MaxValue;
    }
    public static float ClampLaneToBend(float t,float lane)=>Mathf.Clamp(lane,-LaneLimit(t,-1),LaneLimit(t,1));
    public static int ForkIndex(float t)
    {
        t=Mathf.PosMod(t,Mathf.Tau);
        for(int i=0;i<Forks.Length;i++)if(t>=Forks[i].Start&&t<Forks[i].End)return i;
        return -1;
    }
    private static float ForkU(float t,out int f){f=ForkIndex(t);return f<0?-1:Forks[f].U(Mathf.PosMod(t,Mathf.Tau));}
    private static float Window(float u,float a,float b,float c,float d)=>u<0?0:Mathf.SmoothStep(a,b,u)*(1-Mathf.SmoothStep(c,d,u));
    // Eixamplament de la calçada (0 fora de les bifurcacions).
    public static float ForkOpen(float t){float u=ForkU(t,out _);return Window(u,0,.15f,.85f,1);}
    public static float HalfWidthAt(float t)=>HalfWidth+ForkExtra*ForkOpen(t);
    // Mitja amplada de l'illa central que separa els dos camins.
    public static float DividerHalf(float t){float u=ForkU(t,out _);return DividerMax*Window(u,.05f,.2f,.8f,.95f);}
    // Alçada de les parets (illa i gorja).
    public static float Ridge(float t){float u=ForkU(t,out _);return Window(u,.1f,.3f,.75f,.92f);}
    public static float RampUp(float u)=>Window(u,.22f,.42f,DropU,DropU+.006f);
    public static float RampDown(float u)=>Window(u,.22f,.42f,.6f,.8f);
    public static float BranchHeight(float t,int side)
    {
        float u=ForkU(t,out int f);
        if(f<0)return 0;
        var fork=Forks[f];
        if(side==fork.UpSide)return fork.Rise*RampUp(u);
        // El camí baix no s'enfonsa mai sota el terra: als viaductes baixa fins a la vall.
        return -Mathf.Min(fork.Dip,Mathf.Max(0,Point(t).Y-.05f))*RampDown(u);
    }
    public static float DividerTop(float t){int f=ForkIndex(t);float rise=f<0?0:Forks[f].Rise;return Point(t).Y+1+(rise+.8f)*Ridge(t);}
    public static float CliffTop(float t){int f=ForkIndex(t);if(f<0)return Point(t).Y+BermHeight;var fork=Forks[f];return EdgeY(t,fork.LowSide)+BermHeight+(fork.Rise+1.2f)*Ridge(t);}
    public static bool IsUpBranch(float t,float lane){int f=ForkIndex(t);return f>=0&&Mathf.Sign(lane)==Forks[f].UpSide;}
    // Manté un carril fora de l'illa central i dins la calçada.
    public static float SafeLane(float t,float lane,int preferSide,float margin=1.3f)
    {
        float w=HalfWidthAt(t),d=DividerHalf(t);
        if(d<.05f)return Mathf.Clamp(lane,-w+margin,w-margin);
        int side=Mathf.Abs(lane)>d?(lane<0?-1:1):(preferSide<0?-1:1);
        return side*Mathf.Clamp(Mathf.Abs(lane),d+margin,w-margin);
    }
    // Un punt qualsevol portat a la calçada del costat indicat.
    public static Vector3 OnRoad(Vector3 spot,int preferSide)
    {
        float t=Nearest(spot);float lane=(spot-Point(t)).Dot(Side(t));
        return Surface(t,SafeLane(t,lane,preferSide,.8f));
    }
    // Carril d'un element dissenyat per a la pista d'una sola calçada, recol·locat dins d'un dels camins.
    public static float FitLane(float t,float lane)
    {
        float d=DividerHalf(t);
        if(d<.05f)return lane;
        int f=ForkIndex(t);
        int side=lane>.5f?1:lane<-.5f?-1:Forks[f].LowSide;
        float w=HalfWidthAt(t);
        return side*(d+2+Mathf.Clamp(Mathf.Abs(lane)/HalfWidth,0,1)*(w-d-4));
    }
    // Carril central d'un camí (en plena bifurcació).
    public static float BranchCenter(int side)=>side*(DividerMax+(HalfWidth+ForkExtra-DividerMax)*.5f);
    public const float PessebreAngle=6.0f,CaganerOffset=.045f;
    public static int PessebreSide {get;private set;}=1;
    public static Vector3 CaganerSpot {get;private set;}
    public static Vector3 PessebreCenter=>new Vector3(Point(PessebreAngle).X,0,Point(PessebreAngle).Z)+Side(PessebreAngle)*PessebreSide*(HalfWidth+12);
    private Node3D _kings;
    public UnityEngine.Transform AnimatedScenery => _kings?.Go.transform;
    public override void _Process(double delta)
    {
        float time=Time.GetTicksMsec()/1000f;
        for(int i=0;i<Art.Bulbs.Length;i++)Art.Bulbs[i].EmissionEnergyMultiplier=1.1f+1.6f*Mathf.Max(0,Mathf.Sin(time*2.1f+i*1.7f));
        MapArt.AnimateLights(time);
        // La caravana dels Reis es balanceja al pas dels camells.
        if(_kings!=null)for(int i=0;i<_kings.GetChildCount();i++)
        {
            var group=_kings.GetChild<Node3D>(i);
            group.Position=new(group.Position.X,Mathf.Abs(Mathf.Sin(time*1.8f+i*1.1f))*.12f,group.Position.Z);
        }
    }
    // Rampes de salt: els elements de la pista no s'hi posen a sobre (circuits del constructor).
    public static bool InJump(float t,float margin){t=Mathf.PosMod(t,Mathf.Tau);foreach(var j in Jumps)if(t>=j.Start-margin&&t<=j.Lip+margin*2)return true;return false;}
    public static float Place(float t){if(Plan==null)return t;for(int k=0;k<40&&InJump(t,.03f);k++)t+=.02f;return Mathf.PosMod(t,Mathf.Tau);}
    private static Vector3[] Waypoints=>Plan!=null?Plan.Waypoints:Routes[Circuit];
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
    public static JumpSection[] Jumps=>Plan!=null?Plan.Jumps:JumpSets[Circuit];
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
        // A les bifurcacions la calçada és plana perquè els dos camins quedin a nivell.
        return Mathf.Clamp(bend * 1.5f, -.4f, .4f) * heightWeight * (1 - ForkOpen(t));
    }
    public static float RampHeight(float t)
    {
        t = Mathf.PosMod(t, Mathf.Tau);
        foreach (var j in Jumps)
            if (t >= j.Start && t < j.Lip) { float u = (t - j.Start) / (j.Lip - j.Start); return j.Rise * u * u; }
        return 0;
    }
    public static Vector3 Deck(float t, float lane) => Point(t) + Side(t) * lane + Vector3.Up * Mathf.Tan(Bank(t)) * lane;
    public static Vector3 Surface(float t, float lane = 0) => Deck(t, lane) + Vector3.Up * (RampHeight(t) + BranchHeight(t, lane < 0 ? -1 : 1));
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
        int side = lane < 0 ? -1 : 1;
        if (ForkIndex(t) >= 0) v.Y += (BranchHeight(t + .0005f, side) - BranchHeight(t - .0005f, side)) / .001f;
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
        float guess = t - step + 2 * step * fraction;
        // Newton sobre el peu de la perpendicular: als carrils amples dels revolts la corda no n'hi ha prou.
        for (int k = 0; k < 2; k++)
        {
            const float h = .002f;
            var p = Point(guess); var ahead = Point(guess + h); var behind = Point(guess - h);
            var d = (ahead - behind) / (2 * h); var d2 = (ahead - p * 2 + behind) / (h * h);
            var off = position - p; off.Y = 0; d.Y = 0; d2.Y = 0;
            float denominator = d.LengthSquared() - off.Dot(d2);
            if (denominator < .0001f) break;
            guess += Mathf.Clamp(off.Dot(d) / denominator, -step, step);
        }
        return Mathf.PosMod(guess, Mathf.Tau);
    }

    Node3D AddLayout(string key, Action<Node3D> build)
    {
        // Un circuit fet amb el constructor sempre reflecteix el traçat del seu JSON.
        if (Plan != null)
        {
            var layer = new Node3D { Name = key };
            AddChild(layer);
            build(layer);
            return layer;
        }
        return MapArt.Add(this, BuiltInKeys[Circuit] + "-" + key, build);
    }

    private void BuildRoad(Node3D layer)
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        // Dues meitats de calçada: a les bifurcacions cadascuna és un camí i entre elles hi ha l'illa central.
        for (int i = 0; i < Samples; i++)
        {
            float a = i * Mathf.Tau / Samples, b = (i + 1) * Mathf.Tau / Samples;
            foreach (int side in new[] { -1, 1 })
            {
                float inA = side * Mathf.Max(DividerHalf(a), .001f), inB = side * Mathf.Max(DividerHalf(b), .001f);
                var p0 = Surface(a, side * HalfWidthAt(a)) + Vector3.Up * .025f;
                var p1 = Surface(a, inA) + Vector3.Up * .025f;
                var p2 = Surface(b, side * HalfWidthAt(b)) + Vector3.Up * .025f;
                var p3 = Surface(b, inB) + Vector3.Up * .025f;
                var quad = side < 0 ? new[] { (p0,a), (p2,b), (p1,a), (p1,a), (p2,b), (p3,b) } : new[] { (p1,a), (p3,b), (p0,a), (p0,a), (p3,b), (p2,b) };
                foreach (var (p,t) in quad) { surface.SetNormal(Frame(t, side).Y); surface.AddVertex(p); }
            }
        }
        var ice = Art.Material(Circuit==1?new("a5d8c8"):Circuit==2?new("c7cee6"):new("9dcad9"));
        ice.Roughness = .34f;
        layer.AddChild(new MeshInstance3D { Mesh = surface.Commit(), MaterialOverride = ice });
    }

    public override void _Ready()
    {
        MapArt.Add(this, "terra", layer => Art.Box(layer, new(0, -.32f, 0), new(700, .6f, 700), new("c6dfeb")));
        AddLayout("calcada", BuildRoad);
        AddLayout("viaductes", BuildViaduct);
        AddLayout("bifurcacions", BuildForks);
        AddLayout("salts", BuildJumpSigns);
        BuildTrackLabels();
        BuildChristmasLandmark();
        BuildPieceModels();

        AddLayout("cartells", BuildTurnMarkers);
        AddLayout("marges", BuildBerms);
        AddLayout("garlandes", layer => BuildTrackLights(layer, false));
        BuildTrackLights(this, true);

        // Start / finish arch spans the road, perpendicular to its tangent.
        var arch = new Node3D { Position = Point(0), Rotation = new(0, Heading(0), 0) };
        AddChild(arch);
        float archHalf = PostLane(0);
        // Arc de l'alumnat (peça "arc-sortida"): substitueix els pals, el travesser, les llums i el rètol.
        bool studentArch = Alumnat.Models.Place("arc-sortida", arch, Vector3.Zero);
        if (!studentArch)
        {
        foreach (float x in new[] { -archHalf, archHalf })
        {
            Art.Box(arch, new(x, 3, 0), new(.5f, 6, .5f), Art.Red);
            for (int i = 0; i < 6; i++) Art.Box(arch, new(x, .5f + i, 0), new(.53f, .38f, .53f), Colors.White);
        }
        Art.Box(arch, new(0, 5.7f, 0), new(archHalf*2+1, 1.25f, .5f), new("19374b"));
        for (int b = 0; b < 21; b++) Art.Bulb(arch, new(-archHalf + b * archHalf / 10, 4.92f - Mathf.Sin(b / 20f * Mathf.Pi * 4) * .12f, .3f), b, .14f);
        foreach (float x in new[] { -archHalf, archHalf })
            for (int b = 0; b < 6; b++) Art.Bulb(arch, new(x + (x > 0 ? -.32f : .32f), .8f + b * .85f, .3f), b + 2, .12f);
        }
        BuildPessebre();
        var sign = new Label3D { Text = "SANTA DRIFT", FontSize = 110, PixelSize = .008f, Position = new(0, 5.74f, .28f), Modulate = Art.Gold, OutlineSize = 8, NoDepthTest = false, Billboard = BaseMaterial3D.BillboardModeEnum.Disabled };
        if (!studentArch) arch.AddChild(sign);
        MapArt.Add(arch, "linia-meta", layer =>
        {
            for (int x = 0; x < (int)(HalfWidth * 2); x++)
                for (int z = 0; z < 2; z++)
                    Art.Box(layer, new(-HalfWidth + .5f + x, .05f, z - .5f), new(1, .035f, 1), (x + z) % 2 == 0 ? new("294457") : Colors.White);
        });

        var rng = new RandomNumberGenerator { Seed = (ulong)(221225+Circuit*71) };
        for (int i = 0; i < (Circuit==1?290:145); i++)
        {
            var pos = new Vector3(rng.RandfRange(-150, 150), 0, rng.RandfRange(-145, 145));
            float t = Nearest(pos);
            var offset=Point(t)-pos;offset.Y=0;
            // Als camins de les bifurcacions hi ha parets i pilars: els arbres queden més lluny.
            if (offset.Length() < HalfWidthAt(t) + (ForkIndex(t) >= 0 ? 13 : 5)) continue;
            if (new Vector2(pos.X - PessebreCenter.X, pos.Z - PessebreCenter.Z).Length() < 20) continue;
            float scale = rng.RandfRange(.8f, 1.8f);
            // Els arbres propers a la pista porten llums de colors.
            Art.Pine(this, pos, scale, offset.Length() < HalfWidth + 22 && i % 2 == 0, i);
        }
        for (int i = 0; i < (Village?28:9); i++)
        {
            float angle=i*Mathf.Tau/28;
            if(Village&&Mathf.Abs(Mathf.AngleDifference(angle,PessebreAngle))<.4f)continue;
            if(Village&&(ForkIndex(angle-.06f)>=0||ForkIndex(angle+.06f)>=0))continue;
            if(Village&&InJump(angle,.06f))continue;
            var pos = Village?Surface(angle,(i%2==0?1:-1)*(HalfWidth+9)):new Vector3(-25 + i * 7, 0, -8 - (i % 3) * 9);
            if(Village&&Point(angle).Y>2)continue;
            Art.House(this, pos, Village ? Heading(angle) : 0, i);
        }
        MapArt.Add(this, "muntanyes", BuildMountains);
    }

    private static void BuildMountains(Node3D layer)
    {
        // Distant low-poly mountains.
        for (int i = 0; i < 22; i++)
        {
            float t = i * Mathf.Tau / 22;
            var p = new Vector3(Mathf.Sin(t) * 250, 18, Mathf.Cos(t) * 250);
            Art.Cone(layer, p, 36, 70 + i % 4 * 10, new("7d9db9"));
            Art.Cone(layer, p + Vector3.Up * 23, 15, 29 + i % 4 * 10, new("e2edff"));
        }
    }

    private static void BuildTurnMarkers(Node3D layer)
    {
        // Trackside chevrons announce the S bends before they enter the camera view.
        foreach (float t in new[] { 1.2f, 1.5f, 1.85f, 3.02f, 3.25f, 4.4f, 4.7f, 5.05f })
        {
            var marker = new Node3D { Position = PostPoint(t, 1) + Side(t) * 1.2f, Rotation = new(0, Heading(t), 0) }; layer.AddChild(marker);
            Art.Box(marker, new(0, 1.2f, 0), new(.15f, 2.4f, .15f), new("34566a"));
            Art.Box(marker, new(0, 2.1f, 0), new(2.2f, 1, .16f), new("1d3d52"));
        }
    }

    private static void BuildTrackLights(Node3D layer, bool posts)
    {
        // Pals festius a la carena del marge (o just fora de la barana, als viaductes).
        for (int i = 0; i < 120; i++)
        {
            float t = i * Mathf.Tau / 120;
            foreach (int s in new[] { -1, 1 })
            {
                var edge = PostPoint(t, s);
                if (i % 3 == 0)
                {
                    if (posts) { Art.LightPost(layer, edge, i); continue; }
                    // Garlanda de llums penjada fins al pal següent.
                    float tn = (i + 3) * Mathf.Tau / 120;
                    var next = PostPoint(tn, s);
                    for (int b = 1; b < 4; b++)
                    {
                        float u = b / 4f;
                        Art.Bulb(layer, edge.Lerp(next, u) + Vector3.Up * (1.42f - Mathf.Sin(u * Mathf.Pi) * .45f), i / 3 + b, .1f);
                    }
                }
            }
        }
    }

    private void BuildPessebre()
    {
        var nativity = Art.Nativity(this, out _kings);
        nativity.Position = PessebreCenter;
        var road = Point(PessebreAngle); road.Y = 0;
        nativity.LookAt(road + Tangent(PessebreAngle) * 6, Vector3.Up);
        AddChild(new Label3D { Hint = true, Text = "PESSEBRE", Position = PessebreCenter + Vector3.Up * 10.5f, FontSize = 70, PixelSize = .014f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold, OutlineSize = 12 });
        // El caganer: petit, ajupit al costat de la pista i mirant cap a la calçada.
        var caganer = Alumnat.Models.Spawn("caganer-amagat", this, CaganerSpot, 1.15f) ?? Art.CaganerFigure(this, CaganerSpot, 1.15f);
        caganer.Rotation = new(0, Heading(PessebreAngle + CaganerOffset) + (PessebreSide > 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2), 0);
    }
    // Marge de neu continu a cada costat: es fon cap a zero en entrar als viaductes.
    private void BuildBerms(Node3D layer)
    {
        float[] profile = { BermFoot - .3f, BermFoot + .5f, (BermFoot + BermPeak) * .5f, BermPeak - .4f, BermPeak, BermPeak + .45f, (BermPeak + BermOuter) * .5f, BermOuter, BermOuter + .4f };
        foreach (int s in new[] { -1, 1 })
        {
            var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles);
            Vector3 V(float t, float x) => Surface(t, s * (HalfWidthAt(t) + x)) + Vector3.Up * (Berm(t, s * (HalfWidthAt(t) + x)) + .03f);
            for (int i = 0; i < Samples; i++)
            {
                float a = i * Mathf.Tau / Samples, b = (i + 1) * Mathf.Tau / Samples;
                if (Hard(a, s) > .97f && Hard(b, s) > .97f) continue;
                for (int k = 0; k < profile.Length - 1; k++)
                {
                    var p0 = V(a, profile[k]); var p1 = V(a, profile[k + 1]); var p2 = V(b, profile[k]); var p3 = V(b, profile[k + 1]);
                    var n = (p2 - p0).Cross(p1 - p0).Normalized(); if (n.Y < 0) n = -n;
                    foreach (var p in s > 0 ? new[] { p0, p2, p1, p1, p2, p3 } : new[] { p0, p1, p2, p1, p3, p2 }) { tool.SetNormal(n); tool.AddVertex(p); }
                }
            }
            var snow = Art.Material(new("eef5ff")); snow.Roughness = .85f; snow.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
            snow.EmissionEnabled = true; snow.Emission = new("4a5770"); snow.EmissionEnergyMultiplier = .55f; // la neu a l'ombra no queda grisa
            layer.AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = snow });
        }
    }
    private void BuildViaduct(Node3D layer)
    {
        for (int i = 0; i < 180; i++)
        {
            float a = i * Mathf.Tau / 180, b = (i + 1) * Mathf.Tau / 180;
            foreach (int side in new[] { -1, 1 })
            {
                bool bridge = BranchHeight(a, side) >= 1.2f;
                if (EdgeY(a, side) < 4 && !bridge) continue;
                float wa = HalfWidthAt(a), wb = HalfWidthAt(b);
                var p = Surface(a, side * (wa+.3f)); var q = Surface(b, side * (wb+.3f));
                Art.Box(layer, p + Vector3.Up * .6f, new(.2f, 1.6f, .2f), Art.Gold);
                var rail = Art.Box(layer, (p + q) * .5f + Vector3.Up * 1.3f, new(.16f, .18f, p.DistanceTo(q) + .1f), new("bc6b66"));
                rail.LookAt(q + Vector3.Up * 1.3f);
                if (i % 3 == 0) Art.Ball(layer, p + Vector3.Up * 1.55f, .16f, Art.Ice);
                if (i % 6 == 0 && !(bridge && Point(a).Y <= 2.5f))
                {
                    float h = Mathf.Max(.5f, p.Y - .5f);
                    Art.Box(layer, new(p.X, h * .5f, p.Z), new(.8f, h, .8f), new("786876"));
                    Art.Box(layer, p - Vector3.Up * .6f, new(1.8f, .7f, 2.2f), new("bc6b66"));
                }
            }
        }
        // A dark structural deck under the snow makes the elevation legible.
        // És una llosa contínua que segueix la calçada (amb bigues soltes, els peralts les feien sortir per sobre).
        var deck = new SurfaceTool(); deck.Begin(Mesh.PrimitiveType.Triangles);
        void Face(Vector3 n, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) { foreach (var p in new[] { p0, p1, p2, p0, p2, p3 }) { deck.SetNormal(n); deck.AddVertex(p); } }
        for (int i = 0; i < Samples; i++)
        {
            float a = i * Mathf.Tau / Samples, b = (i + 1) * Mathf.Tau / Samples;
            foreach (int side in new[] { -1, 1 })
            {
                if (EdgeY(a, side) < 2.5f && EdgeY(b, side) < 2.5f) continue;
                if (Mathf.Abs(EdgeY(a, side) - EdgeY(b, side)) > 1.5f) continue; // final del pont: ja hi ha la paret del salt
                float ia = side * DividerHalf(a), ib = side * DividerHalf(b), oa = side * (HalfWidthAt(a) + .2f), ob = side * (HalfWidthAt(b) + .2f);
                var down = Vector3.Up * -.85f;
                Face(Vector3.Down, Surface(a, ia) + down, Surface(b, ib) + down, Surface(b, oa) + down, Surface(a, oa) + down);
                Face(Side(a) * side, Surface(a, oa) + down, Surface(b, ob) + down, Surface(b, ob), Surface(a, oa));
            }
        }
        var deckMaterial = Art.Material(new("546b85")); deckMaterial.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        layer.AddChild(new MeshInstance3D { Mesh = deck.Commit(), MaterialOverride = deckMaterial });
    }
    // Illa central, parets de la gorja, pilars del pont i cartells de cada bifurcació.
    private void BuildForks(Node3D layer)
    {
        var rock = Art.Material(new("7486a0")); rock.Roughness = .9f; rock.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        var snow = Art.Material(new("eef5ff")); snow.Roughness = .85f; snow.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        snow.EmissionEnabled = true; snow.Emission = new("4a5770"); snow.EmissionEnergyMultiplier = .55f;
        var rockTool = new SurfaceTool(); rockTool.Begin(Mesh.PrimitiveType.Triangles);
        var snowTool = new SurfaceTool(); snowTool.Begin(Mesh.PrimitiveType.Triangles);
        void Quad(SurfaceTool tool, Vector3 hint, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            var n = (p1 - p0).Cross(p2 - p0); if (n.LengthSquared() < 1e-8f) n = hint; n = n.Normalized(); if (n.Dot(hint) < 0) n = -n;
            foreach (var p in new[] { p0, p1, p2, p0, p2, p3 }) { tool.SetNormal(n); tool.AddVertex(p); }
        }
        Vector3 At(float t, float lane, float y) { var p = Point(t) + Side(t) * lane; p.Y = y; return p; }
        const int Steps = 70;
        for (int f = 0; f < Forks.Length; f++)
        {
            var fork = Forks[f];
            for (int k = 0; k < Steps; k++)
            {
                float a = fork.At(k / (float)Steps), b = fork.At((k + 1) / (float)Steps);
                // Illa central: dalt nevat i costats de roca fins sota el camí més baix.
                float da = DividerHalf(a), db = DividerHalf(b);
                if (da > .02f || db > .02f)
                {
                    float ta = DividerTop(a), tb = DividerTop(b);
                    float ba = Mathf.Min(EdgeY(a, -1), EdgeY(a, 1)) - 1.2f, bb = Mathf.Min(EdgeY(b, -1), EdgeY(b, 1)) - 1.2f;
                    Quad(snowTool, Vector3.Up, At(a, -da, ta), At(b, -db, tb), At(b, db, tb), At(a, da, ta));
                    foreach (int s in new[] { -1, 1 })
                        Quad(rockTool, Side(a) * s, At(a, s * da, ba), At(b, s * db, bb), At(b, s * db, tb - .05f), At(a, s * da, ta - .05f));
                    // Pilars sota l'illa quan els dos camins van pel viaducte.
                    if (k % 7 == 3 && ba > 1.2f) Art.Box(layer, At(a, 0, ba * .5f), new(1.4f, ba, 1.4f), new("786876"));
                }
                // Gorja: paret de roca alta a la banda exterior del camí baix.
                if (fork.Gorge && (Ridge(a) > .01f || Ridge(b) > .01f))
                {
                    int s = fork.LowSide;
                    float wa = HalfWidthAt(a), wb = HalfWidthAt(b), fa = EdgeY(a, s) - .3f, fb = EdgeY(b, s) - .3f;
                    float ca = CliffTop(a), cb = CliffTop(b), ga = Point(a).Y - .2f, gb = Point(b).Y - .2f;
                    Quad(rockTool, Side(a) * -s, At(a, s * wa, fa), At(b, s * wb, fb), At(b, s * (wb + .6f), cb - .05f), At(a, s * (wa + .6f), ca - .05f));
                    Quad(snowTool, Vector3.Up, At(a, s * (wa + .6f), ca), At(b, s * (wb + .6f), cb), At(b, s * (wb + 5), cb), At(a, s * (wa + 5), ca));
                    Quad(snowTool, Vector3.Up, At(a, s * (wa + 5), ca), At(b, s * (wb + 5), cb), At(b, s * (wb + 12), gb), At(a, s * (wa + 12), ga));
                    // Avets a dalt de la paret de la gorja.
                    if (k % 9 == 4 && Ridge(a) > .6f)
                    {
                        var top = At(a, s * (wa + 3.4f), ca);
                        Art.Box(layer, top + Vector3.Up * .9f, new(.4f, 1.8f, .4f), new("594552"));
                        Art.Cone(layer, top + Vector3.Up * 2.6f, 1.5f, 2.8f, new("24636b"));
                        Art.Cone(layer, top + Vector3.Up * 3.1f, 1.1f, 2.1f, new("e1eef7"));
                    }
                }
                // Llums de colors al llarg de l'illa.
                if (k % 4 == 0 && da > 1.5f) foreach (int s in new[] { -1, 1 }) Art.Bulb(layer, At(a, s * (da - .25f), DividerTop(a) + .25f), k + s, .16f);
            }
            // Terraplè: el pont que surt de terra i els trams baixos que no van pel viaducte són murs massissos fins al terra.
            for (int k = 0; k < Steps; k++)
            {
                float a = fork.At(k / (float)Steps), b = fork.At((k + 1) / (float)Steps);
                foreach (int s in new[] { -1, 1 })
                {
                    float ya = EdgeY(a, s), yb = EdgeY(b, s);
                    bool raised = ya > .6f && (ya < 2.6f || (s == fork.UpSide && Point(a).Y <= 2.5f));
                    if (!raised || (Point(a).Y <= 2.5f && Mathf.Abs(BranchHeight(a, s)) < .15f && Mathf.Abs(BranchHeight(b, s)) < .15f)) continue;
                    float wa = HalfWidthAt(a), wb = HalfWidthAt(b);
                    Quad(rockTool, Side(a) * s, At(a, s * (wa + .05f), -.4f), At(b, s * (wb + .05f), -.4f), At(b, s * (wb + .05f), yb - .02f), At(a, s * (wa + .05f), ya - .02f));
                    // Final del pont: paret del salt.
                    if (ya - yb > 1) Quad(rockTool, Tangent(a), At(b, s * DividerHalf(b), Mathf.Max(yb - .3f, -.4f)), At(b, s * wb, Mathf.Max(yb - .3f, -.4f)), At(b, s * wb, ya), At(b, s * DividerHalf(b), ya));
                }
            }
            // Pilars sota la barana exterior del pont del camí alt.
            for (int k = 0; k < Steps; k += 5)
            {
                float t = fork.At(k / (float)Steps);
                float y = EdgeY(t, fork.UpSide);
                if (y < 2.5f || EdgeY(t, fork.LowSide) >= 4 || Point(t).Y <= 2.5f) continue;
                var p = At(t, fork.UpSide * (HalfWidthAt(t) - 1), y);
                Art.Box(layer, new(p.X, y * .5f, p.Z), new(1.1f, y, 1.1f), new("786876"));
                var q = At(t, fork.UpSide * (DividerHalf(t) + 1), y);
                if (DividerHalf(t) > 1) Art.Box(layer, new(q.X, y * .5f, q.Z), new(1.1f, y, 1.1f), new("786876"));
            }
            var sign = new Node3D { Position = Surface(fork.At(.12f), 0) + Vector3.Up * .1f, Rotation = new(0, Heading(fork.At(.12f)), 0) }; layer.AddChild(sign);
            Art.Box(sign, new(0, 2.4f, 0), new(.35f, 4.8f, .35f), new("34566a"));
            foreach (int s in new[] { -1, 1 })
            {
                Art.Box(sign, new(s * 1.6f, 4.1f - (s == fork.UpSide ? 0 : 1.1f), 0), new(3, .8f, .2f), s == fork.UpSide ? new("1d6d8a") : new("8a5a1d"));
            }
        }
        layer.AddChild(new MeshInstance3D { Mesh = rockTool.Commit(), MaterialOverride = rock });
        layer.AddChild(new MeshInstance3D { Mesh = snowTool.Commit(), MaterialOverride = snow });
    }
    private void BuildJumpSigns(Node3D layer)
    {
        for (int i = 0; i < Jumps.Length; i++)
        {
            var j = Jumps[i];
            for (int rib = 0; rib < 8; rib++)
            {
                float t = Mathf.Lerp(j.Start, j.Lip - .006f, rib / 7f);
                var strip = Art.Box(layer, Surface(t) + Vector3.Up * .08f, new(HalfWidth*2-1, .06f, .3f), rib % 2 == 0 ? Art.Gold : Art.Red);
                strip.Basis = Frame(t);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var post = PostPoint(j.Start, s);
                Art.Box(layer, post + Vector3.Up * 1.5f, new(.25f, 3, .25f), Art.Red);
            }
        }
    }

    private void BuildTrackLabels()
    {
        foreach (float t in new[] { 1.2f, 1.5f, 1.85f, 3.02f, 3.25f, 4.4f, 4.7f, 5.05f })
            AddChild(new Label3D { Hint = true, Text = "> > >", FontSize = 72, PixelSize = .008f,
                Position = PostPoint(t, 1) + Side(t) * 1.2f + new Vector3(0, 2.1f, .12f), Modulate = Art.Gold,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled });

        for (int i = 0; i < Jumps.Length; i++)
            foreach (int side in new[] { -1, 1 })
            {
                var post = PostPoint(Jumps[i].Start, side);
                AddChild(new Label3D { Hint = true, Text = $"SALT {i + 1}\nSHIFT: TRUC", Position = post + Vector3.Up * 3.4f, FontSize = 45, PixelSize = .009f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold, OutlineSize = 9 });
            }

        foreach (var fork in Forks)
        {
            // Cartells a l'entrada: cada camí amb el seu nom i què hi trobaràs.
            float nose = fork.At(.03f);
            foreach (int s in new[] { -1, 1 })
            {
                bool up = s == fork.UpSide;
                var at = Surface(nose, s * 9) + Vector3.Up * 6.2f;
                AddChild(new Label3D { Hint = true, Text = up ? "CAMÍ ALT\nPONT · TURBO · SALT" : fork.Gorge ? "CAMÍ BAIX\nGORJA · REGALS" : "CAMÍ BAIX\nVALL · REGALS",
                    Position = at, FontSize = 62, PixelSize = .012f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = up ? Art.Ice : Art.Gold, OutlineSize = 12 });
            }
            var t = fork.At(.12f);
            var sign = new Node3D { Position = Surface(t, 0) + Vector3.Up * .1f, Rotation = new(0, Heading(t), 0) };
            AddChild(sign);
            foreach (int side in new[] { -1, 1 })
            {
                bool up = side == fork.UpSide;
                string text = up ? (side > 0 ? "ALT >" : "< ALT") : (side > 0 ? "BAIX >" : "< BAIX");
                sign.AddChild(new Label3D { Text = text, Position = new(side * 1.6f, up ? 4.1f : 3f, .14f),
                    FontSize = 64, PixelSize = .008f, Modulate = Colors.White, Billboard = BaseMaterial3D.BillboardModeEnum.Disabled });
            }
        }
        foreach (var (t,text) in new[] { (.95f,CircuitName.ToUpper()), (3.65f,Plan!=null?(Plan.Author.Length>0?Plan.Author.ToUpper():"CIRCUIT DE LA CLASSE"):Circuit==0?"CORBES DEL CEL":Circuit==1?"CLARIANA DELS RENS":"PLAÇA DEL NADAL"), (5.78f,"BAIXADA DELS REGALS") })
            AddChild(new Label3D { Hint = true, Text = text, Position = Surface(t, -10) + Vector3.Up * 5, FontSize = 65, PixelSize = .012f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Ice, OutlineSize = 12 });
    }
    // Panells de les peces del circuit fets per l'alumnat (pista-recta.glb, pista-corba-90.glb...).
    private void BuildPieceModels()
    {
        if (Plan == null) return;
        foreach (var piece in Plan.Pieces)
        {
            var node = new Node3D { Name = "Peça " + piece.Index + " · " + piece.Type.Key, Position = piece.Start, Rotation = new(0, piece.Heading, 0) };
            if (piece.Type.Mirror) node.Scale = new(-1, 1, 1);
            AddChild(node);
            if (!Alumnat.Models.Place(piece.Type.Slot, node, Vector3.Zero)) { RemoveChild(node); node.QueueFree(); }
        }
    }
    private void BuildChristmasLandmark()
    {
        var origin = Plan != null ? Plan.LandmarkOrigin : new Vector3(-2, 0, 10);
        Art.GiantTree(this, origin);
        if (Alumnat.Models.Has("arbre-gegant")) return;
        // A gold star made from triangular faces, matching the procedural art style.
        var star = new SurfaceTool(); star.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.Tau / 10, b = (i + 1) * Mathf.Tau / 10;
            float ra = i % 2 == 0 ? 3 : 1.25f, rb = i % 2 == 0 ? 1.25f : 3;
            foreach (var v in new[] { Vector3.Zero, new Vector3(Mathf.Sin(b)*rb, Mathf.Cos(b)*rb, 0), new Vector3(Mathf.Sin(a)*ra, Mathf.Cos(a)*ra, 0) })
            { star.SetNormal(Vector3.Forward); star.AddVertex(v); }
        }
        var material = Art.Material(Art.Gold, true); material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        AddChild(new MeshInstance3D { Position = origin + Vector3.Up * 34, Mesh = star.Commit(), MaterialOverride = material });
    }
}

}
