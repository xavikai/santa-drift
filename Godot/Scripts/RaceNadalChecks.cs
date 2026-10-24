using Godot;
using System.Linq;

namespace SantaDrift;

// Proves i captures dels elements nadalencs.
//   godot --headless --path . --fixed-fps 60 -- --nadal-test
//   godot --path . -- --nadal-preview=0 --capture=PreviewPessebre.png   (0 pessebre, 1 tió, 2 caganer, 3 cursa)
public partial class Race
{
    private bool _nadalTest;
    private int _nadalPreview = -1;
    private void ReadNadalArguments(string[] args)
    {
        _nadalTest = args.Contains("--nadal-test");
        foreach (var arg in args)
            if (arg.StartsWith("--nadal-preview=") && int.TryParse(arg.Substring(16), out int view)) _nadalPreview = view;
    }

    private void PlaceNadalCamera(Camera3D camera)
    {
        camera.Fov = 60;
        if (_nadalPreview == 0)
        {
            var road = SnowTrack.Surface(SnowTrack.PessebreAngle - .07f, -SnowTrack.PessebreSide * 4);
            camera.Position = road + Vector3.Up * 7.5f;
            camera.LookAt(SnowTrack.PessebreCenter + Vector3.Up * 2.2f);
        }
        else if (_nadalPreview == 1)
        {
            var tio = Tions[0];
            camera.Position = SnowTrack.Surface(tio.Angle + .045f, tio.Lane - 3.5f) + Vector3.Up * 3.2f;
            camera.LookAt(tio.Position + Vector3.Up * 1.1f);
            camera.Fov = 55;
        }
        else if (_nadalPreview == 2)
        {
            float t = SnowTrack.PessebreAngle + SnowTrack.CaganerOffset;
            camera.Position = SnowTrack.Surface(t + .006f, SnowTrack.PessebreSide * (SnowTrack.HalfWidth - 3.5f)) + Vector3.Up * 2.2f;
            camera.LookAt(SnowTrack.CaganerSpot + Vector3.Up * .8f);
            camera.Fov = 42;
        }
        else
        {
            camera.Position = Player.Position - Player.Forward * 11 + Vector3.Up * 6.5f;
            camera.LookAt(Player.Position + Player.Forward * 8 + Vector3.Up);
            camera.Fov = 73;
        }
    }

    private void RunNadalChecks()
    {
        if (_nadalPreview >= 0)
        {
            if (_testStep == 0)
            {
                _testStep++;
                foreach (var rival in Racers.Skip(1)) rival.AiSpeed = 0;
                if (_nadalPreview == 1) { Player.Reposition(Tions[0].Angle - .05f, Tions[0].Lane); Player.AiSpeed = 0; }
                else if (_nadalPreview == 3)
                {
                    var station = Tions[0];
                    Player.Reposition(station.Angle - .085f, station.Lane + 1.5f); Player.AiSpeed = 0; Player.StoreAbility(HolidayAbility.ReisGift);
                    Racers[1].Reposition(station.Angle - .055f, station.Lane - 4.5f); Racers[2].Reposition(station.Angle - .11f, 4);
                    DropCoal(Racers[1]);
                    Toast("CAGA, TIÓ! · 3 REGALS A LA PISTA", 5);
                }
                else { Player.Reposition(SnowTrack.PessebreAngle - .03f, 0); Player.AiSpeed = 0; }
            }
            if (_testStep == 1 && _testTime > .5f && _nadalPreview == 3)
            {
                _testStep++;
                var station = Tions[0]; var hitter = Racers[1];
                hitter.Reposition(station.Angle, station.Lane); hitter.Speed = 20; station.TryHit(hitter, this);
                Racers[1].Reposition(station.Angle - .055f, station.Lane - 4.5f);
            }
            if (_testTime > 1.4f)
            {
                if (_capturePath.Length > 0) GetViewport().GetTexture().GetImage().SavePng(_capturePath);
                GD.Print("NADAL VISUAL PASS: " + _capturePath); GetTree().Quit();
            }
            return;
        }
        if (_testStep != 0) return;
        _testStep++;
        foreach (var rival in Racers.Skip(1)) rival.AiSpeed = 0;

        // Caixes: les cinc habilitats surten, i qui va últim rep més Regals dels Reis.
        for (int i = 0; i < Racers.Count; i++) Racers[i].Progress = 10 - i;
        var leader = Enumerable.Range(0, 3000).Select(_ => RollAbility(Racers[0])).ToList();
        var last = Enumerable.Range(0, 3000).Select(_ => RollAbility(Racers[^1])).ToList();
        Check(System.Enum.GetValues<HolidayAbility>().Skip(1).All(a => last.Contains(a)), "mystery boxes can give all five holiday abilities");
        Check(last.Count(a => a == HolidayAbility.ReisGift) > leader.Count(a => a == HolidayAbility.ReisGift) * 3, "last place receives the Kings' gift far more often than the leader");

        // Tió: caga tres regals compartits i s'adorm.
        var firstTio = Tions[0]; int dropped = Pickups.Count(p => p.Dropped);
        Player.Reposition(firstTio.Angle, firstTio.Lane); Player.Speed = 20;
        Check(firstTio.TryHit(Player, this) && Pickups.Count(p => p.Dropped) == dropped + 3 && !firstTio.Awake && Player.Speed < 12, "hitting the tió makes it poop three shared gifts and slows the sleigh");
        Player.Speed = 20;
        Check(!firstTio.TryHit(Player, this) && Pickups.Count(p => p.Dropped) == dropped + 3, "sleeping tió gives nothing");
        firstTio.Tick(TioStation.SleepSeconds + .05f, this, false);
        Check(firstTio.Awake, "tió wakes up after its nap");
        Player.Speed = 2;
        Check(!firstTio.TryHit(Player, this), "a crawling sleigh does not trigger the tió");

        // Caganer amagat: +2 regals, un sol cop.
        Player.Reposition(.3f, 0); int cargo = Player.Cargo;
        Check(!TryFindCaganer(Player), "caganer is not found from the middle of the track");
        Player.Position = SnowTrack.CaganerSpot + Vector3.Up * .1f;
        Check(TryFindCaganer(Player) && Player.Cargo == cargo + CaganerReward && Player.FoundCaganer, "finding the hidden caganer gives two gifts");
        Check(!TryFindCaganer(Player) && Player.Cargo == cargo + CaganerReward, "caganer only rewards once per race");

        // Carbó: trampa al darrere, atura i fa perdre un regal.
        Player.Reposition(2.0f, 0); Player.Speed = 20;
        Player.ConsumeAbility(); Player.StoreAbility(HolidayAbility.Coal);
        Check(UseAbility(Player) && CoalTraps.Count == 1 && CoalTraps[0].Position.DistanceTo(Player.Position) > 3, "coal ability drops a trap behind the sleigh");
        var victim = Racers[1]; victim.Reposition(SnowTrack.Nearest(CoalTraps[0].Position), 0); victim.Position = CoalTraps[0].Position; victim.Speed = 10;
        int victimCargo = victim.Cargo; int before = Pickups.Count;
        Check(!CoalTraps[0].Tick(.016f, this) && victim.Stun > 0 && victim.Cargo == victimCargo - 1 && Pickups.Count == before + 1, "coal stops the rival and drops one collectible gift");
        CoalTraps[0].QueueFree(); _coal.Clear();
        var shielded = Racers[2]; shielded.Reposition(3, 0); shielded.ActivateShield(); int shieldCargo = shielded.Cargo;
        Check(!CoalImpact(shielded, Player, shielded.Position) && shielded.Cargo == shieldCargo && shielded.ShieldTime == 0, "ice shield also protects from coal");

        // Regal dels Reis: or, encens i mirra.
        Player.ConsumeAbility(); Player.StoreAbility(HolidayAbility.ReisGift); cargo = Player.Cargo;
        Check(UseAbility(Player) && Player.Cargo == cargo + ReisReward, "the Kings' gift adds three gifts");

        // Xarxa: l'estat del tió, el carbó i el caganer viatja dins del paquet de la cursa.
        var napper = Racers[2]; napper.Invulnerability = napper.Stun = 0; napper.Reposition(Tions[1].Angle, Tions[1].Lane); napper.Speed = 20;
        Check(Tions[1].TryHit(napper, this), "rivals can also hit the tió");
        Player.ConsumeAbility(); Player.StoreAbility(HolidayAbility.Coal); UseAbility(Player);
        var wire = Wire.Decode<RaceFrame>(Wire.Decompress(Wire.Compress(Wire.Encode(CaptureFrame(1, 1)))));
        Check(wire != null && wire.Tions.Length == 2 && wire.Tions[1] > 0 && wire.Coal.Length == 1 && wire.Coal[0].Owner == 0 && wire.Racers[0].Caganer,
            "online frames carry tió naps, coal traps and caganer discoveries");
        foreach (var trap in _coal) trap.QueueFree(); _coal.Clear();
        string json = Wire.Encode(CaptureFrame(1, 1)); int packed = Wire.Compress(json).Length;
        GD.Print($"NET FRAME: {Racers.Count} racers, json={json.Length} chars, compressed={packed} bytes, fragments={(packed + 999) / 1000}");
        Check(Racers.Count == MaxRacers && wire.Racers.Length == MaxRacers && json.Length < 60000 && (packed + 999) / 1000 <= 32, "an 8-sleigh race state fits comfortably in the network packet limits");
        ApplyFrame(wire);
        Check(CoalTraps.Count == 1 && !Tions[1].Awake && Player.FoundCaganer, "applying a frame recreates coal and tió state on a client");

        // Reinici i circuits.
        Reset();
        Check(Tions.All(t => t.Awake) && CoalTraps.Count == 0 && Racers.All(r => !r.FoundCaganer && r.Cargo == 20) && Pickups.Count == 39, "restart wakes tions, removes coal and hides the caganer again");
        for (int circuit = 0; circuit < SnowTrack.CircuitNames.Length; circuit++)
        {
            ChangeCircuit(circuit); Reset();
            var center = SnowTrack.PessebreCenter; float t = SnowTrack.Nearest(center);
            var gap = center - SnowTrack.Point(t); gap.Y = 0;
            var spot = SnowTrack.CaganerSpot; float ts = SnowTrack.Nearest(spot);
            var lane = spot - SnowTrack.Point(ts); lane.Y = 0;
            Check(gap.Length() > SnowTrack.HalfWidth + 8 && lane.Length() < SnowTrack.HalfWidth + 2 + 2.4f && Tions.Count == 2,
                $"circuit {circuit}: nativity stays off the road and the caganer is reachable");
        }
        GD.Print(_testFailed ? "NADAL FAIL" : "NADAL PASS"); GetTree().Quit(_testFailed ? 4 : 0);
    }
}
