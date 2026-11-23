// Llista oficial de peces que pot substituir l'alumnat (models 3D).
// És la mateixa que surt a mides-i-limits.csv i la que fa servir el comprovador de Unity.
namespace SantaDrift.Alumnat {

public enum Rig { None, Conductor, Animal }

public sealed class Slot
{
    public readonly string Key, Name, Group, Notes;
    public readonly float Height;        // alçada de referència (m)
    public readonly int MaxTriangles, MaxKB;
    public readonly Rig Rig;
    public readonly bool Tinted;         // fa servir COLOR TRINEU / ADORNS
    public Slot(string key, string name, string group, float height, int tris, int kb, Rig rig = Rig.None, bool tinted = false, string notes = "")
    { Key = key; Name = name; Group = group; Height = height; MaxTriangles = tris; MaxKB = kb; Rig = rig; Tinted = tinted; Notes = notes; }
    public int MaxBones => Rig == Rig.Conductor ? 12 : Rig == Rig.Animal ? 16 : 0;
    public string[] Bones => Rig == Rig.Conductor ? ConductorBones : Rig == Rig.Animal ? AnimalBones : new string[0];

    // Ossos amb nom fix: el joc els mou sol (no cal fer animacions).
    public static readonly string[] ConductorBones = { "arrel", "cos", "cap", "bras.L", "bras.R" };
    public static readonly string[] AnimalBones = { "arrel", "cos", "cap", "cua", "pota_davant.L", "pota_davant.R", "pota_darrere.L", "pota_darrere.R" };

    public static readonly Slot[] All = {
        // Conductors: asseguts al trineu. Origen = seient (base de la figura).
        new("conductor-pare-noel", "Pare Noel", "Conductors", 1.84f, 1500, 400, Rig.Conductor),
        new("conductor-mare-noel", "Mare Noel", "Conductors", 1.84f, 1500, 400, Rig.Conductor),
        new("conductor-elf", "Elf del bosc", "Conductors", 1.84f, 1500, 400, Rig.Conductor),
        new("conductor-ninot-de-neu", "Ninot de neu", "Conductors", 1.69f, 1500, 400, Rig.Conductor),
        new("conductor-caganer", "Caganer", "Conductors", 1.77f, 1500, 400, Rig.Conductor),
        new("conductor-tio", "Tió", "Conductors", 1.2f, 1500, 400, Rig.Conductor, notes: "El tió conductor: tronc dret amb cara"),
        new("conductor-rei-melcior", "Rei Melcior", "Conductors", 1.68f, 1500, 400, Rig.Conductor),
        new("conductor-08", "Personatge 8", "Conductors", 1.84f, 1500, 400, Rig.Conductor),
        // Animals de tir: dos per trineu, mirant endavant.
        new("animal-ren", "Ren", "Animals", 2.32f, 1200, 350, Rig.Animal, true, "Banyes incloses. Arnès amb COLOR TRINEU"),
        new("animal-husky", "Husky", "Animals", 1.49f, 1200, 350, Rig.Animal, true, "Arnès amb COLOR TRINEU"),
        new("animal-camell", "Camell", "Animals", 2.25f, 1200, 350, Rig.Animal, true, "Manta i arnès amb COLOR TRINEU"),
        // Trineus: el color de la carrosseria i dels adorns el tria el jugador.
        new("trineu-classic", "Trineu clàssic", "Trineus", 1.07f, 1500, 400, tinted: true, notes: "Llargada 3 m (eix Y de Blender). Carrosseria amb COLOR TRINEU, patins amb ADORNS"),
        new("trineu-esportiu", "Trineu esportiu", "Trineus", 1.12f, 1500, 400, tinted: true, notes: "Llargada 3 m (eix Y de Blender). Carrosseria amb COLOR TRINEU, patins amb ADORNS"),
        new("trineu-caramel", "Trineu bastó de caramel", "Trineus", 1.07f, 1500, 400, tinted: true, notes: "Llargada 3 m (eix Y de Blender). Carrosseria amb COLOR TRINEU, patins amb ADORNS"),
        // Adorns del trineu (opció ADORNS del garatge): es modela UN adorn i el joc en posa un a cada costat del trineu.
        new("adorn-campanetes", "Adorn: campaneta", "Adorns", .35f, 200, 80, tinted: true, notes: "Una sola campaneta. Origen a la base. El joc en posa una a cada costat, al davant del trineu"),
        new("adorn-estrelles", "Adorn: estrella", "Adorns", .45f, 200, 80, tinted: true, notes: "Una sola estrella, plana i dreta. Origen a la base. El joc en posa una a cada costat del trineu"),
        new("adorn-bastons", "Adorn: bastó de caramel", "Adorns", .85f, 200, 80, tinted: true, notes: "Un sol bastó dret. Origen a la base. El joc en posa un a cada costat, al darrere del trineu"),
        // Objectes de la cursa.
        new("regal", "Regal flotant", "Objectes", 1.03f, 300, 100, notes: "El que es recull a la pista"),
        new("caixa-sorpresa", "Caixa sorpresa", "Objectes", 1.52f, 400, 120, notes: "Dona una habilitat"),
        new("anella-vent", "Anella de vent", "Objectes", 6.72f, 800, 200, notes: "Origen al centre del forat. Forat de 6 m de diàmetre, dret i travessat per l'eix Y de Blender"),
        new("tio-pista", "Tió de la pista", "Objectes", 1.47f, 800, 250, notes: "Se'l pica per fer cagar regals. El joc l'escala x2,1"),
        new("bola-de-neu", "Bola de neu gegant", "Objectes", 2.6f, 300, 100, notes: "Obstacle que rodola"),
        new("ninot-obstacle", "Ninot de neu (obstacle)", "Objectes", 2.85f, 600, 200),
        new("carbo", "Pila de carbó", "Objectes", .6f, 300, 100, notes: "Trampa que es deixa a la pista. Uns 2 m de diàmetre"),
        // Decorat del circuit.
        new("avet", "Avet nevat", "Decorat", 5.22f, 300, 100, notes: "N'hi ha molts: com menys triangles, millor"),
        new("casa", "Casa del poble", "Decorat", 5.2f, 800, 250),
        new("fanal", "Pal de llums", "Decorat", 1.66f, 150, 60, notes: "Pals de la vora de la pista"),
        new("caganer-amagat", "Caganer amagat", "Decorat", 1.43f, 800, 250, notes: "Escondit al costat del pessebre. El joc l'escala x1,15"),
        new("arbre-gegant", "Arbre de Nadal gegant", "Decorat", 33.5f, 3000, 600, notes: "Monument del circuit"),
        new("arc-sortida", "Arc de sortida i meta", "Decorat", 6.3f, 1500, 400, notes: "49 m d'ample: els pals a 24 m del centre, a cada costat de la pista. Sota l'arc ha de quedar lliure un pas de 40 m d'ample i 4,5 m d'alt. El joc no hi escriu el rètol: fes-lo al model"),
        // Panells de les peces del constructor de circuits: tot el que hi ha al voltant de la calçada.
        new("pista-sortida", "Panell: sortida", "Peces de circuit", 0, 2500, 500, notes: "40 m"),
        new("pista-recta", "Panell: recta", "Peces de circuit", 0, 2500, 500, notes: "40 m"),
        new("pista-recta-llarga", "Panell: recta llarga", "Peces de circuit", 0, 2500, 500, notes: "80 m"),
        new("pista-corba-30", "Panell: corba 30°", "Peces de circuit", 0, 2500, 500, notes: "Corba a l'esquerra; a la dreta es fa servir en mirall"),
        new("pista-corba-45", "Panell: corba 45°", "Peces de circuit", 0, 2500, 500, notes: "Corba a l'esquerra; a la dreta es fa servir en mirall"),
        new("pista-corba-90", "Panell: corba 90°", "Peces de circuit", 0, 2500, 500, notes: "Corba a l'esquerra; a la dreta es fa servir en mirall"),
        new("pista-pujada", "Panell: pujada", "Peces de circuit", 0, 2500, 500, notes: "60 m, puja 6 m"),
        new("pista-baixada", "Panell: baixada", "Peces de circuit", 0, 2500, 500, notes: "60 m, baixa 6 m"),
        new("pista-salt", "Panell: salt", "Peces de circuit", 0, 2500, 500, notes: "60 m amb rampa"),
        new("pista-bifurcacio", "Panell: bifurcació (pont i vall)", "Peces de circuit", 0, 3000, 600, notes: "130 m; la calçada s'eixampla fins a 60 m"),
        new("pista-bifurcacio-gorja", "Panell: bifurcació (pont i gorja)", "Peces de circuit", 0, 3000, 600, notes: "130 m; la calçada s'eixampla fins a 60 m"),
    };

    public static Slot Find(string key) { foreach (var s in All) if (s.Key == key) return s; return null; }
}
}
