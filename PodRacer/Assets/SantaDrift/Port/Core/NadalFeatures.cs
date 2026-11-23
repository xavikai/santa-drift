// Migrated from Scripts/NadalFeatures.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

// Tió de Nadal a la pista: si hi topes, "caga" regals que pot recollir qualsevol.
// Després s'adorm sota la manta durant uns segons.
public partial class TioStation : Node3D
{
    public const float SleepSeconds = 14, Radius = 2.4f;
    public const int GiftsPerHit = 3;
    public float Angle, Lane;
    public float Sleep { get; private set; }
    public bool Awake => Sleep <= 0;
    public int Hits { get; private set; }
    private Node3D _awake, _asleep;
    private Label3D _label;
    private float _shake;
    private bool _shownAwake;
    public void SetNetworkSleep(float value) { if (value > Sleep + .5f) _shake = .5f; Sleep = value; }
    public override void _Ready()
    {
        Position = SnowTrack.Surface(Angle, Lane);
        Rotation = new(0, SnowTrack.Heading(Angle) + Mathf.Pi, 0); // La cara mira els trineus que arriben.
        // Tió de l'alumnat: el mateix model desperte o adormit (adormit, una mica ajagut).
        _awake = Alumnat.Models.Spawn("tio-pista", this, Vector3.Zero, 2.1f) ?? Art.Tio(this, Vector3.Zero, 2.1f);
        var sleeping = Alumnat.Models.Spawn("tio-pista", this, Vector3.Zero, 2.1f);
        if (sleeping != null) sleeping.Rotation = new(0, 0, .18f);
        _asleep = sleeping ?? Art.Tio(this, Vector3.Zero, 2.1f, true);
        _label = new Label3D { Hint = true, Position = new(0, 3.9f, 0), FontSize = 64, PixelSize = .011f, OutlineSize = 12,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Art.Gold };
        AddChild(_label);
        // Bastó per picar el tió, clavat a la neu.
        Alumnat.MapArt.Add(this, "basto-tio", layer =>
            Art.Rod(layer, new(1.9f, 0, .2f), new(2.2f, 2.2f, .3f), .1f, new("8d6034")));
        Reset();
    }
    public void Reset() { Sleep = 0; Hits = 0; _shake = 0; Refresh(); }
    private void Refresh()
    {
        _shownAwake = Awake;
        _awake.Visible = Awake; _asleep.Visible = !Awake;
        _label.Text = Awake ? "CAGA, TIÓ!" : "Zzz…";
        _label.Modulate = Awake ? Art.Gold : new("a6bdce");
    }
    public bool TryHit(Sleigh sled, Race race)
    {
        // Volant alt el tió queda a sota: cal baixar (S) per picar-lo.
        if (!Awake || sled.FinishTime >= 0 || sled.Airborne || sled.Speed < 5 || sled.VisualLift > 1.3f) return false;
        var offset = sled.Position - Position;
        if (new Vector2(offset.X, offset.Z).Length() > Radius || Mathf.Abs(offset.Y) > 2) return false;
        Sleep = SleepSeconds; Hits++; _shake = .5f;
        sled.Speed *= .55f;
        race.TioPoops(this, sled);
        Refresh();
        return true;
    }
    public void Tick(float dt, Race race, bool collect = true)
    {
        Sleep = Mathf.Max(0, Sleep - dt);
        if (_shownAwake != Awake) Refresh(); // També quan l'estat arriba de l'amfitrió online.
        _shake = Mathf.Max(0, _shake - dt);
        float wobble = _shake > 0 ? Mathf.Sin(_shake * 60) * .18f * _shake * 2 : Awake ? Mathf.Sin(race.Elapsed * 2.2f + Angle) * .03f : 0;
        _awake.Rotation = _asleep.Rotation = new(0, 0, wobble);
        _awake.Position = Vector3.Up * (Awake ? Mathf.Abs(Mathf.Sin(race.Elapsed * 3 + Angle)) * .12f : 0);
        if (!collect) return;
        foreach (var sled in race.Racers) if (TryHit(sled, race)) break;
    }
}

// Carbó: trampa que es deixa al darrere. Qui la trepitja s'atura i perd un regal.
public partial class CoalTrap : Node3D
{
    public const float Life = 30, Radius = 2.1f;
    public Sleigh Owner;
    public int NetworkId;
    public float Age;
    public override void _Ready()
    {
        // Carbó de l'alumnat (peça "carbo"): substitueix la pila feta per codi.
        bool student = Alumnat.Models.Place("carbo", this, Vector3.Zero);
        var coal = new Color("1d1d24");
        for (int i = 0; !student && i < 7; i++)
        {
            float a = i * Mathf.Tau / 7;
            var lump = Art.Ball(this, new(Mathf.Cos(a) * .55f * (i % 2 + .5f), .25f, Mathf.Sin(a) * .55f * (i % 2 + .5f)), .32f + i % 3 * .06f, coal);
            lump.Scale = new(1, .75f, 1.1f);
        }
        if (!student)
        {
            var ember = Art.Ball(this, new(0, .35f, 0), .2f, new("ff6a2b"));
            ember.MaterialOverride = Art.Material(new("ff6a2b"), true);
        }
        AddChild(new Label3D { Hint = true, Text = "CARBÓ", Position = new(0, 1.4f, 0), FontSize = 40, PixelSize = .008f, OutlineSize = 9,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new("ff9a6b") });
    }
    public bool Tick(float dt, Race race, bool collect = true)
    {
        Age += dt;
        Rotation = new(0, Age * .6f, 0);
        if (!collect) return true;
        foreach (var sled in race.Racers)
        {
            if (sled.FinishTime >= 0 || sled.Airborne || (sled == Owner && Age < 1.5f)) continue;
            var offset = sled.Position - Position;
            if (new Vector2(offset.X, offset.Z).Length() > Radius || Mathf.Abs(offset.Y) > 1.6f) continue;
            race.CoalImpact(sled, Owner, Position);
            return false;
        }
        return Age < Life;
    }
}

}
