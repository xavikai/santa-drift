// Migrated from Scripts/TrackFeature.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using SantaDrift.Alumnat;
using System.Collections.Generic;

namespace SantaDrift {

public partial class TrackFeature : Node3D
{
    public enum Kind { Ring, DeepSnow, Ice, Snowball, Snowman }
    public Kind Type;
    public float Angle, Lane, Width, Length;
    // Anella de vent: alta (només volant) o baixa (també per terra).
    public bool High;
    public float Radius => High ? 2.8f : 3.0f;
    public float RingHeight => High ? 4.6f : 2.3f;
    public float Spin;
    private Node3D _ring;
    public float CurrentLane => Type == Kind.Snowball ? Lane + _movingLane : Lane;
    private float _movingLane;
    private Node3D _obstacle;
    private readonly Dictionary<Sleigh, float> _cooldowns = new();
    public override void _Ready()
    {
        Position = SnowTrack.Surface(Angle, Lane);
        Basis = SnowTrack.Frame(Angle, Lane);
        if (Type == Kind.Ring)
        {
            // L'anella sura sobre la pista, de cara al sentit de la cursa. Model substituïble: "anella-vent".
            _ring = new Node3D { Position = new(0, RingHeight, 0) }; AddChild(_ring);
            if (!SantaDrift.Alumnat.Models.Place("anella-vent", _ring, Vector3.Zero, Radius / 3f))
            {
                var color = High ? Art.Gold : Art.Ice;
                var torus = Art.Mesh(_ring, new TorusMesh { InnerRadius = Radius, OuterRadius = Radius + .32f, Rings = 40, RingSegments = 8 }, Vector3.Zero, color, true);
                torus.RotationDegrees = new(90, 0, 0);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.Tau / 12;
                    Art.Ball(_ring, new(Mathf.Cos(a) * (Radius + .16f), Mathf.Sin(a) * (Radius + .16f), 0), .2f, i % 2 == 0 ? Colors.White : color);
                }
            }
            // Fil de llum fins a terra perquè es vegi de lluny on és.
            var beam = MapArt.Add(this, "feix-anella", layer =>
                Art.Box(layer, Vector3.Up * .5f, new(.08f, 1, .08f), new("34566a")));
            beam.Scale = new(1, Mathf.Max(.05f, RingHeight - Radius), 1);
            if (RingHeight < Radius) beam.Position = new(0, (RingHeight - Radius - .05f) * .5f, 0);
        }
        else if (Type == Kind.DeepSnow || Type == Kind.Ice)
        {
            bool ice = Type == Kind.Ice;
            float width = ice ? 12.5f : 6.2f, length = ice ? 15 : 13;
            var terrain = MapArt.Add(this, ice ? "gel" : "neu-fonda", layer =>
            {
                var patch = Art.Ball(layer, new(0, .07f, 0), 1, Type == Kind.Ice ? new("578fd4") : new("e5e6ef"));
                patch.Scale = new(width * .5f, Type == Kind.Ice ? .08f : .3f, length * .5f);
                if (Type == Kind.DeepSnow)
                    for (int i = 0; i < 6; i++) { var lump = Art.Ball(layer, new((i % 2 - .5f) * width * .55f, .1f, (i / 2 - 1) * length * .23f), .8f, Colors.White); lump.Scale = new(1, .4f, 1.4f); }
                else for (int i = 0; i < 4; i++) { var crack = Art.Box(layer, new(0, .17f, (i - 1.5f) * 2.4f), new(width * .65f, .02f, .08f), Art.Ice); crack.RotationDegrees = new(0, i % 2 == 0 ? 24 : -24, 0); }
            });
            terrain.Scale = new(Width / width, 1, Length / length);
            Sign(Type == Kind.Ice ? "GEL!" : "NEU FONDA", Type == Kind.Ice ? Art.Ice : Art.Gold);
        }
        else
        {
            _obstacle = new Node3D(); AddChild(_obstacle);
            if (Type == Kind.Snowball)
            {
                Art.GiantSnowball(_obstacle);
                // Striped crossing warns players where the moving snowball rolls.
                MapArt.Add(this, "pas-bola-de-neu", layer =>
                {
                    Art.Box(layer, new(0, .07f, 0), new(SnowTrack.HalfWidth * 2 - 1, .08f, 2.8f), new("7199ad"));
                    for (int i = 0; i < (int)(SnowTrack.HalfWidth * 2 - 1); i++)
                        Art.Box(layer, new(-SnowTrack.HalfWidth + 1 + i, .13f, 0), new(.4f, .03f, 2.8f), Art.Gold);
                });
                Sign("BOLA DE NEU!", Art.Gold);
            }
            else Art.SnowmanObstacle(_obstacle);
        }
    }
    private void Sign(string text, Color color)
    {
        float post = SnowTrack.PostLane(Angle, Lane < 0 ? -1 : 1) + .9f;
        var side = (Lane > 0 ? post : -post) - Lane;
        MapArt.Add(this, "pal-avis", layer =>
            Art.Box(layer, new(0, 1.2f, 0), new(.12f, 2.4f, .12f), new("34566a")), new(side, 0, 0));
        AddChild(new Label3D { Hint = true, Text = text, Position = new(side, 2.6f, 0), FontSize = 42, PixelSize = .008f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = color, OutlineSize = 10 });
    }
    public void Reset() { _cooldowns.Clear(); Animate(0); }
    public void Animate(float time)
    {
        if (Type == Kind.Ring) { if (_ring != null) _ring.Rotation = new(0, 0, time * (High ? -.9f : .7f)); return; }
        if (Type != Kind.Snowball) return;
        _movingLane = Mathf.Sin(time * 1.25f + Angle) * (SnowTrack.HalfWidth-1.5f);
        _obstacle.Position = new(_movingLane, 0, 0);
        _obstacle.GetChild<Node3D>(0).Rotation = new(0, 0, _movingLane * .65f);
    }
    public bool Contains(Vector3 point)
    {
        var local = ToLocal(point);
        float vertical = Type == Kind.Snowball || Type == Kind.Snowman ? 2.8f : 1.1f;
        return Mathf.Abs(local.X - (Type == Kind.Snowball ? _movingLane : 0)) < Width * .5f + .55f && Mathf.Abs(local.Z) < Length * .5f + .6f && Mathf.Abs(local.Y) < vertical;
    }
    // El trineu travessa l'anella: el centre del trineu (a l'alçada a què vola) passa pel forat.
    public bool ThroughRing(Sleigh sled, float dt)
    {
        var local = ToLocal(sled.BodyCenter) - new Vector3(0, RingHeight, 0);
        float slab = 1.2f + Mathf.Abs(sled.Speed) * dt;
        return Mathf.Abs(local.Z) < slab && new Vector2(local.X, local.Y).Length() < Radius - .25f;
    }
    public void Apply(Sleigh sled, Race race, float dt)
    {
        if (Type == Kind.Ring)
        {
            if (!ThroughRing(sled, dt) || sled.Stun > 0) return;
            if (_cooldowns.TryGetValue(sled, out float until) && race.Elapsed < until) return;
            _cooldowns[sled] = race.Elapsed + 2.3f;
            sled.Boost = Mathf.Max(sled.Boost, High ? 1.6f : 1.2f);
            sled.RingsPassed++;
            if (sled.IsPlayer) { race.Toast(High ? "ANELLA ALTA! SUPERTURBO!" : "ANELLA DE VENT! TURBO!", .8f); }
            return;
        }
        if (!Contains(sled.Position)) return;
        // Volant per sobre: el gel i la neu fonda no afecten, i els obstacles alts es poden saltar.
        if (sled.VisualLift > (Type == Kind.Snowball || Type == Kind.Snowman ? 2.9f : .9f)) return;
        if (sled.Airborne && (Type == Kind.DeepSnow || Type == Kind.Ice)) return;
        if (Type == Kind.DeepSnow) { sled.TerrainLimit = Mathf.Min(sled.TerrainLimit, 12); sled.SurfaceName = "NEU FONDA · FRENA"; }
        if (Type == Kind.Ice) { sled.GripMultiplier = .22f; sled.SurfaceName = "GEL · POCA ADHERÈNCIA"; }
        if (Type == Kind.Snowball || Type == Kind.Snowman)
        {
            if (_cooldowns.TryGetValue(sled, out float next) && race.Elapsed < next) return;
            _cooldowns[sled] = race.Elapsed + 1.8f;
            {
                sled.ObstacleHit(ToGlobal(new Vector3(Type == Kind.Snowball ? _movingLane : 0, 0, 0)));
                race.WallImpact(sled, sled.Position + Vector3.Up * .8f, .8f);
                if (sled.IsPlayer) race.Toast(Type == Kind.Snowball ? "VIGILA LA BOLA DE NEU!" : "HAS TOPAT AMB UN NINOT!", 1.2f);
            }
        }
    }
}

}
