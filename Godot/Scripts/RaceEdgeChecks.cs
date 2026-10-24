using Godot;
using System.Linq;

namespace SantaDrift;

// Proves de la vora de la pista.
//   godot --headless --path . --fixed-fps 60 -- --edge-test
//   godot --path . -- --edge-preview --capture=PreviewVora.png
public partial class Race
{
    private bool _edgeTest, _edgePreview;
    private void ReadEdgeArguments(string[] args) { _edgeTest = args.Contains("--edge-test"); _edgePreview = args.Contains("--edge-preview"); }

    private float FindAngle(System.Func<float, bool> wanted)
    {
        for (int i = 0; i < 480; i++) { float t = i * Mathf.Tau / 480; if (wanted(t)) return t; }
        return 0;
    }
    private static float LaneOf(Sleigh s) { float t = SnowTrack.Nearest(s.Position); var o = s.Position - SnowTrack.Point(t); o.Y = 0; return o.Length(); }
    private void AimAtEdge(Sleigh s, float t, float lane, float degrees, float speed)
    {
        s.Reposition(t, lane); s.Speed = speed;
        float a = Mathf.DegToRad(degrees);
        var dir = SnowTrack.Tangent(t) * Mathf.Cos(a) + SnowTrack.Side(t) * Mathf.Sin(a); dir.Y = 0;
        s.SetHeadingForTest(Mathf.Atan2(-dir.X, -dir.Z));
    }
    // Simula fins al primer contacte; retorna (velocitat abans, després, carril màxim, alineació final).
    private float _laneAfterHit;
    private (float before, float after, float maxLane, float facing) DriveIntoEdge(float t, float degrees)
    {
        AimAtEdge(Player, t, 8, degrees, 26);
        float before = 0, after = -1, maxLane = 0; int hits = Player.WallHits, hitTick = -1;
        for (int i = 0; i < 240; i++)
        {
            float speed = Player.Speed;
            Player.Tick(1f / 120, this);
            maxLane = Mathf.Max(maxLane, LaneOf(Player));
            if (after < 0 && Player.WallHits > hits) { before = speed; after = Player.Speed; hitTick = i; }
            if (hitTick >= 0 && i == hitTick + 72) _laneAfterHit = LaneOf(Player);
        }
        float tt = SnowTrack.Nearest(Player.Position); var outward = Player.Position - SnowTrack.Point(tt); outward.Y = 0;
        return (before, after, maxLane, Player.Forward.Dot(outward.Normalized()));
    }

    private void RunEdgeChecks()
    {
        if (_edgePreview)
        {
            if (_testStep == 0)
            {
                _testStep++;
                foreach (var rival in Racers.Skip(1)) rival.AiSpeed = 0;
                float t = FindAngle(a => a > 5.7f && SnowTrack.ViaductBlend(a) == 0);
                AimAtEdge(Player, t, 7, 28, 27); TestKey(Key.W, true);
            }
            if (_testTime > 1.45f)
            {
                if (_capturePath.Length > 0) GetViewport().GetTexture().GetImage().SavePng(_capturePath);
                GD.Print("EDGE VISUAL PASS: " + _capturePath); GetTree().Quit();
            }
            return;
        }
        if (_testStep != 0) return;
        _testStep++;
        foreach (var rival in Racers.Skip(1)) rival.AiSpeed = 0;
        float ground = FindAngle(a => a > .05f && SnowTrack.ViaductBlend(a) == 0 && SnowTrack.ViaductBlend(a + .3f) == 0);
        float limit = SnowTrack.EdgeLimit(ground);

        var glance = DriveIntoEdge(ground, 14);
        GD.Print($"EDGE glancing: {glance.before:F1} -> {glance.after:F1} m/s, lane {glance.maxLane:F2}/{limit:F2}, facing {glance.facing:F2}");
        Check(glance.after > 0 && glance.after >= glance.before * .9f, "a glancing touch on the snowbank keeps almost all speed");
        Check(glance.maxLane <= limit + .05f, "the sleigh never goes through the snowbank");

        var head = DriveIntoEdge(ground, 65);
        GD.Print($"EDGE head-on: {head.before:F1} -> {head.after:F1} m/s, lane {head.maxLane:F2}/{limit:F2}, facing {head.facing:F2}");
        Check(head.after > 0 && head.after < head.before * .75f && head.after > head.before * .25f, "a head-on hit costs much more speed but does not stop the sleigh dead");
        Check(head.facing < .45f, "after a head-on hit the sleigh is turned back along the track");
        GD.Print($"EDGE lane 0.6 s after the hit: {_laneAfterHit:F2}");
        Check(_laneAfterHit < limit - .4f, "the sleigh bounces back off the snowbank instead of sticking to it");

        float bridge = FindAngle(a => SnowTrack.ViaductBlend(a) >= .999f && SnowTrack.ViaductBlend(a + .25f) >= .999f);
        if (bridge > 0)
        {
            var rail = DriveIntoEdge(bridge, 40);
            GD.Print($"EDGE viaduct: lane {rail.maxLane:F2} (rails at {SnowTrack.HalfWidth + .3f:F2})");
            Check(rail.maxLane <= SnowTrack.HalfWidth - .55f, "on viaducts the railing stops the sleigh before it pokes through");
        }
        Check(SnowTrack.Berm(ground, SnowTrack.HalfWidth + SnowTrack.BermPeak) > 1 && SnowTrack.Berm(ground, 5) == 0, "a visible snow berm lines the ground sections only outside the road");
        GD.Print(_testFailed ? "EDGE FAIL" : "EDGE PASS"); GetTree().Quit(_testFailed ? 4 : 0);
    }
}
