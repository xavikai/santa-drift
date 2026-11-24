// Constructor de circuits: un circuit és una llista de peces amb mides fixes (Assets/SantaDrift/Circuits/Tracats/*.json).
// Totes les peces comencen i acaben igual (calçada de 40 m, plana i sense peralt), de manera que encaixen entre elles.
// El joc genera la calçada, els marges i la física i hi afegeix els panells de cada tipus de peça.
using System;
using System.Collections.Generic;
using System.Linq;
using SantaDrift.Engine;
using U = UnityEngine;

namespace SantaDrift.Circuits {

[Serializable] public sealed class CircuitFile { public string nom = ""; public string autor = ""; public string[] peces = new string[0]; }

public sealed class PieceType
{
    public readonly string Key, Name, Slot;
    public readonly float Length, Turn, Rise;     // m, graus (+ = esquerra), m
    public readonly bool Jump, Fork, Gorge, Start, Mirror;
    public PieceType(string key, string name, string slot, float length, float turn = 0, float rise = 0, bool jump = false, bool fork = false, bool gorge = false, bool start = false, bool mirror = false)
    { Key = key; Name = name; Slot = slot; Length = length; Turn = turn; Rise = rise; Jump = jump; Fork = fork; Gorge = gorge; Start = start; Mirror = mirror; }
    public bool Curve => Turn != 0;
}

public static class Kit
{
    public const float Radius = 55;   // radi de les corbes (eix de la calçada)
    static float Arc(float degrees) => Radius * degrees * Mathf.Pi / 180;
    public static readonly PieceType[] All = {
        new("sortida", "Sortida i arribada", "pista-sortida", 40, start: true),
        new("recta", "Recta", "pista-recta", 40),
        new("recta-llarga", "Recta llarga", "pista-recta-llarga", 80),
        new("corba-esquerra-30", "Corba esquerra 30°", "pista-corba-30", Arc(30), 30),
        new("corba-dreta-30", "Corba dreta 30°", "pista-corba-30", Arc(30), -30, mirror: true),
        new("corba-esquerra-45", "Corba esquerra 45°", "pista-corba-45", Arc(45), 45),
        new("corba-dreta-45", "Corba dreta 45°", "pista-corba-45", Arc(45), -45, mirror: true),
        new("corba-esquerra-90", "Corba esquerra 90°", "pista-corba-90", Arc(90), 90),
        new("corba-dreta-90", "Corba dreta 90°", "pista-corba-90", Arc(90), -90, mirror: true),
        new("pujada", "Pujada (+6 m)", "pista-pujada", 60, rise: 6),
        new("baixada", "Baixada (-6 m)", "pista-baixada", 60, rise: -6),
        new("salt", "Salt", "pista-salt", 60, jump: true),
        new("bifurcacio", "Bifurcació: pont i vall", "pista-bifurcacio", 130, fork: true),
        new("bifurcacio-gorja", "Bifurcació: pont i gorja", "pista-bifurcacio-gorja", 130, fork: true, gorge: true),
    };
    public static PieceType Find(string key) => All.FirstOrDefault(p => p.Key == (key ?? "").Trim().ToLowerInvariant());
    public static readonly string[] PieceSlots = All.Select(p => p.Slot).Distinct().ToArray();
}

public sealed class Placement
{
    public PieceType Type; public int Index;
    public float S0, S1;                   // distància recorreguda a l'inici i al final de la peça (m)
    public Vector3 Start; public float Heading;   // posició i orientació (com SnowTrack.Heading) a l'inici
}

public sealed class CircuitPlan
{
    public const float Step = 4, Clearance = 70, MaxRadius = 205, MaxHeight = 30;
    public string Name = "", Author = "", Key = "";
    public readonly List<Placement> Pieces = new();
    public float Length;
    public Vector3 Gap; public float HeadingGap;   // el que falta per tancar el circuit
    public readonly List<string> Problems = new();
    public Vector3[] Samples = new Vector3[0];     // eix de la calçada cada Step metres (circuit tancat)
    // Dades per a SnowTrack (X i Z dividits per RouteScale).
    public Vector3[] Waypoints = new Vector3[0];
    public SnowTrack.Fork[] Forks = new SnowTrack.Fork[0];
    public SnowTrack.JumpSection[] Jumps = new SnowTrack.JumpSection[0];
    public Vector3 LandmarkOrigin;
    public bool Valid => Problems.Count == 0;

    public float T(float s) => Mathf.PosMod(s / Length * Mathf.Tau, Mathf.Tau);

    public static CircuitFile Parse(string json)
    {
        try { return U.JsonUtility.FromJson<CircuitFile>(json) ?? new CircuitFile(); }
        catch (Exception) { return null; }
    }
    public static List<string> Check(string json)
    {
        var file = Parse(json);
        if (file == null) return new List<string> { "El fitxer no és un JSON vàlid. Desa'l des del Constructor de circuits de Unity." };
        return Build(file).Problems;
    }

    // Recorre les peces i calcula l'eix de la calçada. No cal que el circuit estigui tancat per dibuixar-lo.
    public static CircuitPlan Build(CircuitFile file, string key = "")
    {
        var plan = new CircuitPlan { Name = string.IsNullOrWhiteSpace(file.nom) ? "Circuit sense nom" : file.nom.Trim(), Author = file.autor ?? "", Key = key };
        var path = new List<Vector3>();   // eix cada 0,5 m (abans de tancar)
        Vector3 p = Vector3.Zero; float heading = 0; float s = 0; const float ds = .5f;
        // Davant = (-sin h, 0, -cos h), com SnowTrack.Heading.
        path.Add(p);
        int index = 0;
        foreach (var raw in file.peces ?? new string[0])
        {
            var type = Kit.Find(raw);
            if (type == null) { plan.Problems.Add($"Peça desconeguda: «{raw}»."); continue; }
            var place = new Placement { Type = type, Index = index++, S0 = s, Start = p, Heading = heading };
            int steps = Mathf.Max(1, Mathf.CeilToInt(type.Length / ds));
            // A Unity, mirant cap a -Z, l'esquerra és +X: un gir a l'esquerra fa baixar l'angle.
            float y0 = p.Y, turn = -type.Turn * Mathf.Pi / 180;
            for (int k = 1; k <= steps; k++)
            {
                float u = (float)k / steps, step = type.Length / steps;
                float h = heading + turn * (u - .5f / steps);
                var dir = new Vector3(-Mathf.Sin(h), 0, -Mathf.Cos(h));
                p += dir * step;
                p.Y = y0 + type.Rise * Mathf.SmoothStep(0, 1, u);
                s += step; path.Add(p);
            }
            heading += turn;
            place.S1 = s;
            plan.Pieces.Add(place);
        }
        plan.Length = s;
        if (plan.Pieces.Count == 0) { plan.Problems.Add("El circuit no té cap peça."); return plan; }
        if (plan.Pieces[0].Type.Key != "sortida") plan.Problems.Add("La primera peça ha de ser la «sortida».");
        if (plan.Pieces.Count(x => x.Type.Start) != 1) plan.Problems.Add("Hi ha d'haver una sola peça de «sortida».");
        plan.Gap = path[0] - p;
        plan.HeadingGap = Mathf.AngleDifference(heading, 0) * 180 / Mathf.Pi;
        float flat = new Vector2(plan.Gap.X, plan.Gap.Z).Length();
        if (flat > 1.5f || Mathf.Abs(plan.Gap.Y) > .2f || Mathf.Abs(plan.HeadingGap) > 2)
            plan.Problems.Add($"El circuit no es tanca: el final queda a {flat:0.0} m de la sortida{(Mathf.Abs(plan.Gap.Y) > .2f ? $", a {-plan.Gap.Y:+0.0;-0.0} m d'alçada" : "")} i girat {-plan.HeadingGap:0}°. Els girs han de sumar 360° i hi ha d'haver tantes pujades com baixades.");
        if (plan.Length < 500) plan.Problems.Add($"El circuit és massa curt ({plan.Length:0} m). Ha de fer com a mínim 500 m.");
        if (plan.Length > 2200) plan.Problems.Add($"El circuit és massa llarg ({plan.Length:0} m). El màxim és 2.200 m.");
        float minY = path.Min(v => v.Y), maxY = path.Max(v => v.Y);
        if (minY < -.05f) plan.Problems.Add("La pista baixa per sota del terra: posa les pujades abans que les baixades.");
        if (maxY > MaxHeight) plan.Problems.Add($"La pista puja massa ({maxY:0} m). El màxim és {MaxHeight:0} m.");

        // Tanca el circuit repartint el petit error al llarg de tota la volta i centra'l al mig del mapa.
        int n = Mathf.Max(8, Mathf.RoundToInt(plan.Length / Step));
        float stepLen = plan.Length / n;
        var samples = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float target = i * stepLen; float f = target / ds; int a = Mathf.Clamp(Mathf.FloorToInt(f), 0, path.Count - 2);
            var v = path[a].Lerp(path[a + 1], f - a);
            samples[i] = v + plan.Gap * (target / Mathf.Max(plan.Length, 1));
        }
        float cx = (samples.Min(v => v.X) + samples.Max(v => v.X)) / 2, cz = (samples.Min(v => v.Z) + samples.Max(v => v.Z)) / 2;
        var shift = new Vector3(-cx, 0, -cz);
        for (int i = 0; i < n; i++) samples[i] += shift;
        foreach (var piece in plan.Pieces) piece.Start += shift + plan.Gap * (piece.S0 / Mathf.Max(plan.Length, 1));
        plan.Samples = samples;
        if (samples.Max(v => new Vector2(v.X, v.Z).Length()) > MaxRadius)
            plan.Problems.Add($"El circuit és massa ample: ha de cabre en un cercle de {MaxRadius * 2:0} m de diàmetre.");
        // Trams que no són veïns no es poden tocar (no hi ha encreuaments).
        int window = Mathf.CeilToInt(130 / stepLen);
        bool crossing = false;
        for (int i = 0; i < n && !crossing; i += 2)
            for (int j = i + window; j < n && !crossing; j += 2)
            {
                if (n - j + i < window) continue;
                var d = samples[i] - samples[j]; d.Y = 0;
                if (d.Length() < Clearance) { crossing = true; plan.Problems.Add($"Dos trams del circuit queden massa a prop (a uns {d.Length():0} m, cal com a mínim {Clearance:0} m): els circuits no es poden creuar ni tocar."); }
            }

        plan.Waypoints = samples.Select(v => new Vector3(v.X / SnowTrack.RouteScale, v.Y, v.Z / SnowTrack.RouteScale)).ToArray();
        plan.Forks = plan.Pieces.Where(x => x.Type.Fork).Select(x => new SnowTrack.Fork(plan.T(x.S0), plan.T(x.S1), x.Type.Gorge ? 6 : 6.5f, x.Type.Gorge ? 0 : 5, x.Type.Gorge)).ToArray();
        plan.Jumps = plan.Pieces.Where(x => x.Type.Jump).Select(x => new SnowTrack.JumpSection(plan.T(x.S0 + 10), plan.T(x.S0 + 35), 2.6f, 9)).ToArray();
        plan.LandmarkOrigin = plan.FindOpenSpot(32);
        return plan;
    }

    // Lloc lliure per a l'arbre gegant: el punt del mapa més lluny de la pista.
    Vector3 FindOpenSpot(float minimum)
    {
        Vector3 best = new(0, 0, 0); float bestDistance = -1;
        for (float x = -170; x <= 170; x += 10)
            for (float z = -170; z <= 170; z += 10)
            {
                float d = float.MaxValue;
                foreach (var v in Samples) d = Mathf.Min(d, new Vector2(v.X - x, v.Z - z).Length());
                // Millor a prop del centre (es veu des de la pista) però lluny de l'asfalt.
                float score = Mathf.Min(d, 60) - new Vector2(x, z).Length() * .05f;
                if (d > minimum && score > bestDistance) { bestDistance = score; best = new Vector3(x, 0, z); }
            }
        return best;
    }

    // ---- Circuits de l'alumnat registrats al joc -------------------------
    static List<CircuitPlan> _loaded;
    public static IReadOnlyList<CircuitPlan> Loaded
    {
        get
        {
            if (_loaded != null) return _loaded;
            _loaded = new List<CircuitPlan>();
            var catalog = Alumnat.Models.Catalog;
            if (catalog) foreach (var entry in catalog.circuits)
            {
                if (!entry.text) continue;
                var file = Parse(entry.text.text);
                if (file == null) continue;
                var plan = Build(file, entry.key);
                if (plan.Valid) _loaded.Add(plan);
                else U.Debug.LogWarning($"Circuit {entry.file} descartat: {string.Join(" ", plan.Problems)}");
            }
            return _loaded;
        }
    }
    public static void Use(IEnumerable<CircuitPlan> plans) { _loaded = plans?.ToList(); }
}
}
