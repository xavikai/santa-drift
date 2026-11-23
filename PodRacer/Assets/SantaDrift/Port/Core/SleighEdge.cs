// Migrated from Scripts/SleighEdge.cs; Unity bridge in Port/.
using SantaDrift.Engine;

namespace SantaDrift {

// Topada amb la vora de la pista (marge de neu a terra, barana als viaductes).
// El rebot depèn de l'angle: de refilada gairebé no frena; de cara, frena molt i et redreça.
public partial class Sleigh
{
    public const float WallRestitution = .35f;
    public float OffRoad { get; private set; }
    public int WallHits { get; private set; }
    public float LastWallImpact { get; private set; }
    private float _wallCooldown;

    private void CollideWithEdge(float dt, Race race)
    {
        _wallCooldown = Mathf.Max(0, _wallCooldown - dt);
        float t = SnowTrack.Nearest(Position);
        var center = SnowTrack.Point(t);
        var offset = Position - center; offset.Y = 0;
        var sideAxis = SnowTrack.Side(t); sideAxis.Y = 0; sideAxis = sideAxis.Normalized();
        float lane = offset.Dot(sideAxis);
        int edgeSide = lane < 0 ? -1 : 1;
        float limit = SnowTrack.EdgeLimit(t, edgeSide), divider = SnowTrack.DividerHalf(t);
        Vector3 outward;
        if (Mathf.Abs(lane) > limit)
        {
            // Vora exterior: marge de neu, barana del pont o paret de la gorja.
            outward = sideAxis * edgeSide;
            Position += outward * (limit - Mathf.Abs(lane));
        }
        else if (divider > .05f && Mathf.Abs(lane) < divider + .75f)
        {
            // Illa central: et torna al camí d'on venies.
            outward = sideAxis * -LaneSide;
            Position += sideAxis * (LaneSide * (divider + .75f) - lane);
        }
        else
        {
            if (divider <= .05f || Mathf.Abs(lane) > divider + .75f) LaneSide = edgeSide;
            return;
        }
        var velocity = _motion + _bumpVelocity; velocity.Y = 0;
        float into = velocity.Dot(outward);
        if (into <= 0) return;
        // 0 = fregant la vora en paral·lel, 1 = de cara.
        float impact = Mathf.Clamp(into / Mathf.Max(velocity.Length(), .1f), 0, 1);
        _motion -= outward * _motion.Dot(outward);
        _bumpVelocity -= outward * (_bumpVelocity.Dot(outward) + into * WallRestitution);
        // Redreça el trineu perquè no quedi encallat mirant contra el marge.
        var along = SnowTrack.Tangent(t); along.Y = 0; along = along.Normalized();
        if (Forward.Dot(along) < 0) along = -along;
        // Apunta lleugerament cap a dins perquè el trineu se separi sol del marge.
        float side = along.Cross(Vector3.Up).Dot(outward) > 0 ? 1 : -1;
        float targetHeading = Mathf.Atan2(-along.X, -along.Z) + side * Mathf.DegToRad(3 + impact * 9);
        _heading = Mathf.LerpAngle(_heading, targetHeading, Mathf.Clamp(.25f + impact * .6f, 0, .85f));
        Speed *= 1 - (.03f + .5f * impact * impact);
        if (Drifting && impact > .35f) { Drifting = false; DriftCharge = 0; }
        if (into > 3 && _wallCooldown <= 0)
        {
            _wallCooldown = .3f; WallHits++; LastWallImpact = impact;
            race.WallImpact(this, Position + outward * .9f + Vector3.Up * .6f, impact);
        }
    }
    // Només per a proves: encara el trineu en una direcció concreta.
    public void SetHeadingForTest(float heading) { _heading = heading; Rotation = new(0, heading, 0); _motion = Forward * Speed; _bumpVelocity = Vector3.Zero; }
}

public partial class Race
{
    private float _cameraShake;
    public void WallImpact(Sleigh sled, Vector3 at, float impact)
    {
        Snow.Puff(at, 10 + (int)(impact * 26), impact);
        if (!sled.IsPlayer) return;
        _cameraShake = Mathf.Max(_cameraShake, .08f + impact * .32f);
        Sound.Cue("land");
        if (impact > .6f) Toast("COMPTE AMB LA VORA!", .7f);
    }
    private void ShakeCamera(Camera3D camera, float dt)
    {
        if (_cameraShake <= 0) return;
        _cameraShake = Mathf.Max(0, _cameraShake - dt * 1.6f);
        float time = Elapsed * 47;
        camera.Position += new Vector3(Mathf.Sin(time), Mathf.Sin(time * 1.31f + 1), Mathf.Sin(time * .77f + 2)) * _cameraShake;
    }
}

public partial class SnowEffects
{
    // Esquitxada de neu en topar amb el marge.
    public void Puff(Vector3 at, int count, float strength)
    {
        for (int n = 0; n < count; n++)
        {
            int i = _cursor++ % Capacity;
            var dir = new Vector3(_rng.RandfRange(-1, 1), _rng.RandfRange(.6f, 1.6f), _rng.RandfRange(-1, 1));
            _flakes[i] = new Flake { Position = at + dir * .3f, Velocity = dir * _rng.RandfRange(2, 4 + strength * 4), Life = .7f, Duration = .7f,
                Size = _rng.RandfRange(.9f, 1.8f + strength), Color = new("f4faff"), Spark = false };
            SpawnedCount++;
        }
    }
}

}
