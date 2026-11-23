// Migrated from Scripts/RaceNadal.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System.Collections.Generic;
using System.Linq;

namespace SantaDrift {

// Regles nadalenques: tió, caganer amagat, carbó i Regal dels Reis.
public partial class Race
{
    public const int CaganerReward = 2, ReisReward = 3;
    public readonly List<TioStation> Tions = new();
    private readonly List<CoalTrap> _coal = new();
    public IReadOnlyList<CoalTrap> CoalTraps => _coal;
    public int TioGiftsSpawned { get; private set; }

    private void BuildTions()
    {
        foreach (var (raw, lane) in new[] { (1.05f, -6f * SnowTrack.LaneScale), (4.55f, 6f * SnowTrack.LaneScale) })
        {
            float angle = SnowTrack.Place(raw);
            var tio = new TioStation { Angle = angle, Lane = SnowTrack.FitLane(angle, lane) }; AddChild(tio); Tions.Add(tio);
        }
    }
    private void RemoveTions()
    {
        foreach (var tio in Tions) { RemoveChild(tio); tio.QueueFree(); }
        Tions.Clear();
    }
    private void ResetNadal()
    {
        foreach (var tio in Tions) tio.Reset();
        foreach (var coal in _coal) coal.QueueFree();
        _coal.Clear();
        TioGiftsSpawned = 0;
    }

    // El tió deixa anar regals davant seu: el que l'ha picat té avantatge, però són de tothom.
    public void TioPoops(TioStation tio, Sleigh sled)
    {
        float t = tio.Angle;
        for (int i = 0; i < TioStation.GiftsPerHit; i++)
        {
            var spot = SnowTrack.Point(t) + SnowTrack.Tangent(t) * (6 + i * 3.2f) + SnowTrack.Side(t) * (tio.Lane * .6f + (i - 1) * 2.6f);
            SpawnPickup(LooseGift.Hover(SnowTrack.OnRoad(spot, tio.Lane < 0 ? -1 : 1), LooseGift.DroppedHover), true, 1, tio.Position + Vector3.Up * 1.2f);
            TioGiftsSpawned++;
        }
        Burst(tio.Position + Vector3.Up * 1.5f, Art.Barretina);
        NotifyDriver(sled, "CAGA, TIÓ! · 3 REGALS A LA PISTA", 1.4f);
        if (sled.IsPlayer) Sound.Cue("tio");
    }

    public bool CoalImpact(Sleigh target, Sleigh owner, Vector3 at)
    {
        if (TryShieldBlock(target) || !target.Hit()) return false;
        int lost = target.TakeGifts(1);
        if (lost > 0) SpawnPickup(LooseGift.Hover(SnowTrack.OnRoad(at + SnowTrack.Tangent(target.TrackAngle) * 5, target.LaneSide), LooseGift.DroppedHover), true, 1, at + Vector3.Up);
        Burst(at + Vector3.Up, new("1d1d24"));
        NotifyDriver(target, lost > 0 ? "CARBÓ! −1 REGAL" : "CARBÓ! T'HAS ATURAT", 1.3f);
        if (owner != null && owner != target) NotifyDriver(owner, $"{target.DriverName.ToUpper()} HA TREPITJAT EL CARBÓ!", 1.3f);
        if (target.IsPlayer || owner?.IsPlayer == true) Sound.Cue("coal");
        return true;
    }

    public CoalTrap DropCoal(Sleigh owner)
    {
        float t = SnowTrack.Nearest(owner.Position - owner.Forward * 5.5f);
        float lane = SnowTrack.SafeLane(t, (owner.Position - SnowTrack.Point(t)).Dot(SnowTrack.Side(t)), owner.LaneSide, 1);
        var trap = new CoalTrap { Owner = owner, NetworkId = ++_nextEntityId, Position = SnowTrack.Surface(t, lane) };
        AddChild(trap); _coal.Add(trap);
        return trap;
    }

    // Caixa sorpresa amb pesos: el Regal dels Reis és més probable per a qui va enrere.
    public HolidayAbility RollAbility(Sleigh sled)
    {
        var running = Racers.Where(r => r.FinishTime < 0).OrderByDescending(r => r.Progress).ToList();
        int rank = running.IndexOf(sled);
        float reis = rank <= 0 ? .4f : rank == running.Count - 1 ? 3.2f : 1.4f;
        var weights = new (HolidayAbility ability, float weight)[] {
            (HolidayAbility.Snowball, 3), (HolidayAbility.Shield, 2.6f), (HolidayAbility.Cookies, 3),
            (HolidayAbility.Coal, 2.6f), (HolidayAbility.ReisGift, reis) };
        float roll = GD.Randf() * weights.Sum(w => w.weight);
        foreach (var (ability, weight) in weights) { if (roll < weight) return ability; roll -= weight; }
        return HolidayAbility.Snowball;
    }

    private void TickNadal(float dt)
    {
        foreach (var tio in Tions) tio.Tick(dt, this);
        for (int i = _coal.Count - 1; i >= 0; i--) if (!_coal[i].Tick(dt, this)) { _coal[i].QueueFree(); _coal.RemoveAt(i); }
        foreach (var sled in Racers) TryFindCaganer(sled);
    }

    public bool TryFindCaganer(Sleigh sled)
    {
        if (sled.FoundCaganer || sled.FinishTime >= 0) return false;
        var offset = sled.Position - SnowTrack.CaganerSpot;
        if (new Vector2(offset.X, offset.Z).Length() > 2.6f || Mathf.Abs(offset.Y) > 3) return false;
        sled.FoundCaganer = true; sled.GiveGifts(CaganerReward);
        NotifyDriver(sled, $"HAS TROBAT EL CAGANER! +{CaganerReward} REGALS", 2.2f);
        if (sled.IsPlayer) Sound.Cue("caganer");
        return true;
    }
}

public partial class Sleigh
{
    public bool FoundCaganer;
    private float _abilityHeld;
}

}
