// Migrated from Scripts/TrackFeature.cs; Unity bridge in Port/.
using Godot;
using System.Collections.Generic;

namespace SantaDrift {

public partial class TrackFeature : Node3D
{
    public enum Kind { Boost, DeepSnow, Ice, Snowball, Snowman }
    public Kind Type;
    public float Angle, Lane, Width, Length;
    public float CurrentLane => Type == Kind.Snowball ? Lane + _movingLane : Lane;
    private float _movingLane;
    private Node3D _obstacle;
    private readonly Dictionary<Sleigh, float> _cooldowns = new();
    public override void _Ready()
    {
        Position = SnowTrack.Surface(Angle, Lane);
        Basis = SnowTrack.Frame(Angle, Lane);
        if (Type == Kind.Boost)
        {
            Art.Box(this, new(0, .07f, 0), new(Width, .12f, Length), new("7a3410"));
            foreach (float z in new[] { -1.6f, 0, 1.6f })
                foreach (int s in new[] { -1, 1 })
                { var chevron = Art.Box(this, new(s * .56f, .15f, z), new(.15f, .06f, 1.6f), new("ffb13b"), true); chevron.RotationDegrees = new(0, s * -48, 0); }
            Sign("TURBO", Art.Gold);
        }
        else if (Type == Kind.DeepSnow || Type == Kind.Ice)
        {
            var patch = Art.Ball(this, new(0, .07f, 0), 1, Type == Kind.Ice ? new("f1ece2") : new("c98d52"));
            patch.Scale = new(Width * .5f, Type == Kind.Ice ? .08f : .3f, Length * .5f);
            if (Type == Kind.DeepSnow)
                for (int i = 0; i < 6; i++) { var lump = Art.Ball(this, new((i % 2 - .5f) * Width * .55f, .1f, (i / 2 - 1) * Length * .23f), .8f, new("d9a066")); lump.Scale = new(1, .4f, 1.4f); }
            else for (int i = 0; i < 4; i++) { var crack = Art.Box(this, new(0, .17f, (i - 1.5f) * 2.4f), new(Width * .65f, .02f, .08f), new("b9ad98")); crack.RotationDegrees = new(0, i % 2 == 0 ? 24 : -24, 0); }
            Sign(Type == Kind.Ice ? "SALINAR!" : "SORRA TOVA", Type == Kind.Ice ? Art.Ice : Art.Gold);
        }
        else
        {
            _obstacle = new Node3D(); AddChild(_obstacle);
            if (Type == Kind.Snowball)
            {
                // Roca rodant.
                Art.Ball(_obstacle, new(0, 1.3f, 0), 1.3f, new("a0643c"));
                Art.Ball(_obstacle, new(.65f, 2.1f, .2f), .45f, new("8a5232"));
                Art.Ball(_obstacle, new(-.7f, .9f, -.5f), .4f, new("b5764a"));
                // Striped crossing warns players where the moving snowball rolls.
                Art.Box(this, new(0, .07f, 0), new(SnowTrack.HalfWidth*2-1, .08f, 2.8f), new("6b4a35"));
                for (int i = 0; i < (int)(SnowTrack.HalfWidth*2-1); i++) Art.Box(this, new(-SnowTrack.HalfWidth+1+i, .13f, 0), new(.4f, .03f, 2.8f), Art.Gold);
                Sign("ROCA RODANT!", Art.Gold);
            }
            else
            {
                // Pilar de roca amb franja d'avís.
                Art.Box(_obstacle, new(0, .9f, 0), new(1.6f, 1.8f, 1.5f), new("9a5a34"));
                Art.Box(_obstacle, new(.1f, 2.2f, 0), new(1.2f, 1.0f, 1.1f), new("b36d3f"));
                Art.Box(_obstacle, new(0, 1.4f, 0), new(1.65f, .2f, 1.55f), new("ffb13b"), true);
            }
        }
    }
    private void Sign(string text, Color color)
    {
        float post = SnowTrack.PostLane(Angle) + .9f;
        var side = (Lane > 0 ? post : -post) - Lane;
        Art.Box(this, new(side, 1.2f, 0), new(.12f, 2.4f, .12f), new("34566a"));
        AddChild(new Label3D { Text = text, Position = new(side, 2.6f, 0), FontSize = 42, PixelSize = .008f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = color, OutlineSize = 10 });
    }
    public void Reset() { _cooldowns.Clear(); Animate(0); }
    public void Animate(float time)
    {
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
    public void Apply(Sleigh sled, Race race, float dt)
    {
        if (!Contains(sled.Position)) return;
        if (sled.Airborne && (Type == Kind.DeepSnow || Type == Kind.Ice || Type == Kind.Boost)) return;
        if (Type == Kind.DeepSnow) { sled.TerrainLimit = Mathf.Min(sled.TerrainLimit, 12); sled.SurfaceName = "SORRA TOVA · FRENA"; }
        if (Type == Kind.Ice) { sled.GripMultiplier = .22f; sled.SurfaceName = "SALINAR · POCA ADHERÈNCIA"; }
        if (Type == Kind.Boost || Type == Kind.Snowball || Type == Kind.Snowman)
        {
            if (_cooldowns.TryGetValue(sled, out float next) && race.Elapsed < next) return;
            _cooldowns[sled] = race.Elapsed + (Type == Kind.Boost ? 2.3f : 1.8f);
            if (Type == Kind.Boost)
            {
                if (sled.Stun > 0) return;
                sled.Boost = Mathf.Max(sled.Boost, 1.2f);
                if (sled.IsPlayer) race.Toast("TURBO!", .8f);
            }
            else
            {
                sled.ObstacleHit();
                if (sled.IsPlayer) race.Toast(Type == Kind.Snowball ? "VIGILA LA ROCA!" : "HAS TOPAT AMB UNA ROCA!", 1.2f);
            }
        }
    }
}

}
