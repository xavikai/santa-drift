using Godot;

namespace SantaDrift;

// Ambient de capvespre de Nadal: cel amb degradat, boira suau, resplendor de les llums i neu que cau.
public partial class Race
{
    private void BuildAtmosphere()
    {
        var sky = new ProceduralSkyMaterial {
            SkyTopColor = new("1f3566"), SkyHorizonColor = new("d9a6a0"), SkyCurve = .2f,
            GroundHorizonColor = new("c9d6e6"), GroundBottomColor = new("8fa7bd"),
            SunAngleMax = 24, SunCurve = .08f };
        var environment = new Godot.Environment {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("b4c8ea"), AmbientLightEnergy = .38f,
            TonemapMode = Godot.Environment.ToneMapper.Linear, TonemapExposure = .92f,
            GlowEnabled = true, GlowIntensity = .8f, GlowBloom = 0, GlowHdrThreshold = 1.1f,
            FogEnabled = true, FogLightColor = new("b3bdd9"), FogDensity = .0016f
        };
        AddChild(new WorldEnvironment { Environment = environment });
        AddChild(new DirectionalLight3D { RotationDegrees = new(-30, -32, 0), LightColor = new("ffcf9e"), LightEnergy = .78f, ShadowEnabled = true, DirectionalShadowMaxDistance = 140 });
    }

    private void AddFallingSnow(Camera3D camera)
    {
        if (DisplayServer.GetName() == "headless") return;
        AddChild(new SnowFall { Camera = camera });
    }
}

public partial class SnowFall : CpuParticles3D
{
    public Camera3D Camera;
    public override void _Ready()
    {
        var material = new StandardMaterial3D {
            AlbedoColor = new(1, 1, 1, .9f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled };
        Mesh = new SphereMesh { Radius = .07f, Height = .14f, RadialSegments = 4, Rings = 2, Material = material };
        Amount = 1100; Lifetime = 7; Preprocess = 7; LocalCoords = false;
        EmissionShape = EmissionShapeEnum.Box; EmissionBoxExtents = new(55, 1, 55);
        Direction = new(.25f, -1, .1f); Spread = 18; Gravity = new(0, -1.6f, 0);
        InitialVelocityMin = 1.2f; InitialVelocityMax = 2.6f; ScaleAmountMin = .6f; ScaleAmountMax = 1.6f;
        CastShadow = ShadowCastingSetting.Off;
    }
    public override void _Process(double delta)
    {
        if (Camera == null) return;
        var ahead = -Camera.GlobalBasis.Z; ahead.Y = 0;
        GlobalPosition = Camera.GlobalPosition + ahead.Normalized() * 18 + Vector3.Up * 13;
    }
}
