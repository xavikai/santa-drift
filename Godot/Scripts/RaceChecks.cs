using Godot;
using System;
using System.Linq;

namespace SantaDrift;

// Opt-in integration checks run against the actual gameplay nodes and input path.
public partial class Race
{
    private bool _smoke, _visualTest, _handlingTest, _mechanicsTest, _testFailed, _resultsPreview, _jumpsTest, _overviewPreview, _jumpPreview, _contactsTest;
    private int _jumpIndex;
    private bool _teamPreview,_dogsPreview;
    private float _maxAirGap;
    private float _testTime;
    private int _testStep;
    private string _capturePath = "";
    private bool AnyTest => _edgeTest || _edgePreview || _nadalTest || _nadalPreview >= 0 || _smoke || _visualTest || _handlingTest || _mechanicsTest || _jumpsTest || _contactsTest || _feedbackTest || _abilitiesTest || _garageTest || _networkHostTest || _networkClientTest || _circuitsTest || _sessionPreview;
    private void ReadTestArguments()
    {
        var args = OS.GetCmdlineUserArgs();
        ReadNadalArguments(args); ReadEdgeArguments(args);
        _networkHostTest=args.Contains("--online-host-test");_networkClientTest=args.Contains("--online-client-test");
        _circuitsTest=args.Contains("--circuits-test");_roomPreview=args.Contains("--room-preview");_sessionPreview=args.Contains("--session-preview")||_roomPreview;
        foreach(string arg in args)
        {
            if(arg.StartsWith("--test-port=")&&int.TryParse(arg.Substring(12),out int port))_networkPort=port;
            if(arg.StartsWith("--circuit=")&&int.TryParse(arg.Substring(10),out int circuit))_testCircuit=Mathf.Clamp(circuit,0,2);
        }
        _garagePreview=args.Contains("--garage-preview");_garageTest=args.Contains("--garage-test")||_garagePreview;
        _abilitiesPreview=args.Contains("--abilities-preview");_abilitiesTest=args.Contains("--abilities-test")||_abilitiesPreview;
        _smoke = args.Contains("--smoke-test"); _visualTest = args.Contains("--visual-test");
        _handlingTest = args.Contains("--handling-test"); _mechanicsTest = args.Contains("--mechanics-test");
        _resultsPreview = args.Contains("--results-preview");
        _jumpsTest = args.Contains("--jumps-test"); _overviewPreview = args.Contains("--overview-preview"); _jumpPreview = args.Contains("--jump-preview");
        _contactsTest=args.Contains("--contacts-test");
        _driftPreview=args.Contains("--drift-preview");_feedbackTest=args.Contains("--feedback-test")||_driftPreview;
        _teamPreview=args.Contains("--team-preview");_dogsPreview=args.Contains("--dogs-preview");
        foreach (string arg in args) if (arg.StartsWith("--capture=")) _capturePath = arg.Substring(10);
    }
    private void StartTestIfRequested()
    {
        if(_testCircuit>0){ChangeCircuit(_testCircuit);Reset();}
        if(_networkHostTest){Check(Online.Host("Amfitrió prova",_networkPort)==Error.Ok,"test room created");return;}
        if(_networkClientTest)
        {
            Appearance.Values[0]=3;Appearance.Values[1]=2;Appearance.Values[2]=1;Appearance.Values[5]=1;
            Check(Online.Join("127.0.0.1","Convidat prova",_networkPort)==Error.Ok,"test client connects");return;
        }
        if(_roomPreview){Online.Host("Noel",24679);return;}
        if(_circuitsTest||_sessionPreview){ModeScreen=true;return;}
        if (AnyTest&&!_garageTest) Start();
        if (_smoke || _handlingTest || _mechanicsTest || _jumpsTest || _contactsTest || _feedbackTest || _abilitiesTest || _nadalTest || _nadalPreview >= 0 || _edgeTest || _edgePreview) Countdown = 0;
    }
    private void Check(bool passed, string label)
    {
        GD.Print($"CHECK {(passed ? "PASS" : "FAIL")}: {label}");
        if (!passed) { _testFailed = true; GetTree().Quit(4); }
    }
    private static void TestKey(Key key, bool pressed)
        => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = pressed });
    private void RunChecks(float dt)
    {
        if (_testFailed) { GetTree().Quit(4); return; }
        _testTime += dt;
        if(_networkHostTest||_networkClientTest){RunNetworkChecks();return;}
        if(_circuitsTest){RunCircuitChecks();return;}
        if(_sessionPreview)
        {
            if(_testTime>1){GetViewport().GetTexture().GetImage().SavePng(_capturePath);GD.Print("SESSION VISUAL PASS");GetTree().Quit();}
            return;
        }
        if(_garageTest){RunGarageChecks();return;}
        if(_edgeTest||_edgePreview){RunEdgeChecks();return;}
        if(_nadalTest||_nadalPreview>=0){RunNadalChecks();return;}
        if(_abilitiesTest){RunAbilityChecks();return;}
        if(_feedbackTest){RunFeedbackChecks();return;}
        if (_contactsTest) { RunContactChecks(); return; }
        if (_mechanicsTest) { RunMechanicsChecks(); return; }
        if (_jumpsTest) RunJumpChecks();
        if (_handlingTest) RunHandlingChecks();
        if (_smoke && _testStep == 0 && _testTime > .15f)
        {
            var target = Racers[1];
            target.Position = Player.Position + Player.Forward * 5;
            target.TrackAngle = SnowTrack.Nearest(target.Position); target.Lane = Player.Lane; target.AiSpeed = 0; target.Stun = 2;
            Check(ThrowGift(Player) && Player.Cargo == 19, "shoot costs one of twenty gifts"); _testStep++;
        }
        if (_smoke && _testStep == 1 && _testTime > .4f)
        {
            GD.Print($"IMPACT SNAPSHOT: hits={Hits}, rivalCargo={Racers[1].Cargo}, dropped={Pickups.Count(p => p.Dropped)}");
            Check(Hits > 0 && Racers[1].Cargo == 17 && Pickups.Count(p => p.Dropped) == 3, "swept hit drops three real pickups");
            Racers[1].AiSpeed = 24; _testStep++;
        }
        if (_smoke && _testTime > 240)
        {
            Check(Finished && Racers.All(r => r.CompletedLaps == Laps && r.FinishTime >= 0), "four racers finish three ordered laps");
            foreach (var r in Racers) GD.Print($"FLIGHT TOTAL {r.DriverName}: jumps={r.JumpCount}, landings={r.LandingCount}");
            Check(Racers.All(r => r.JumpCount >= 3 && r.LandingCount >= r.JumpCount), "all racers complete repeated jumps and landings during combat");
            Check(Standings.Zip(Standings.Skip(1), (a,b) => a.AdjustedTime <= b.AdjustedTime).All(x => x), "final results sorted by time minus delivered gifts");
            GD.Print(_testFailed ? "SMOKE FAIL" : "SMOKE PASS"); GetTree().Quit(_testFailed ? 4 : 0);
        }
        if (_visualTest && _testTime > .6f && _testStep == 0)
        {
            Countdown = 0; Player.Reposition(_teamPreview?.12f:_jumpPreview?.5f:1.45f, 0); Toast(_teamPreview?"V · TRIA RENS O HUSKIES":"VIADUCTE POLAR · CORBES ELEVADES I SALTS", 5);
            if(_teamPreview)
            {
                Player.UsesDogs=_dogsPreview;Player.Team.SetStyle(_dogsPreview,Player.Paint);Player.Speed=14;
                foreach(var r in Racers.Skip(1)){r.Finish(1);r.Visible=false;}
            }
            if (_jumpPreview) { Player.Speed = 27; Player.AiSpeed = 27; TestKey(Key.Space, true); }
            if (_resultsPreview)
            {
                for (int i = 0; i < Racers.Count; i++)
                {
                    Racers[i].TakeGifts(Racers[i].Cargo);
                    Racers[i].GiveGifts(new[] { 8, 15, 20, 10, 12, 6, 18, 9 }[i]);
                    Racers[i].CompletedLaps = Laps;
                    Racers[i].Finish(new[] { 90, 94, 99, 102, 97, 105, 101, 96 }[i]);
                }
                Elapsed = 102; Finished = true;
            }
            _testStep++;
        }
        if (_visualTest && _testStep == 1 && (_jumpPreview ? Player.Airborne && Player.VerticalVelocity < 2 && Player.VerticalVelocity > -4 : _testTime > 2.4f))
        {
            if (_capturePath.Length > 0) GetViewport().GetTexture().GetImage().SavePng(_capturePath);
            GD.Print("VISUAL PASS: " + _capturePath); _testStep++; GetTree().Quit();
        }
    }
    private void RunContactChecks()
    {
        if(_testStep!=0)return;_testStep++;
        var a=Player;var b=Racers[1];var pair=new[]{a,b};
        bool Separated(Sleigh x,Sleigh y) => !SleighContacts.Contact(x,y,out _,out float depth)||depth<.025f;
        foreach(var s in Racers.Skip(2))s.Finish(1);
        a.Reset(0,0);b.Reset(0,0);
        SleighContacts.Resolve(pair);
        Check(Separated(a,b),"coincident sleds separate deterministically");
        a.Reset(0,0);b.Reset(0,0);b.Position=a.Position+a.Forward*4.8f;
        Check(SleighContacts.Contact(a,b,out _,out _),"pulling animals are covered by team collision envelope");
        a.Reset(0,0);b.Reset(0,0);b.Position=a.Position+a.Forward*2.3f;
        a.ApplyBodyImpulse(a.Forward*28);b.ApplyBodyImpulse(b.Forward*6);
        SleighContacts.Resolve(pair);
        Check(a.Speed<28 && b.Speed>6,"rear impact slows attacker and pushes front sled");
        Check(Separated(a,b),"rear collision leaves solid bodies");
        Check(a.Cargo==20&&b.Cargo==20,"body collision does not consume gifts");
        a.Reset(0,-.4f);b.Reset(0,.4f);
        a.ApplyBodyImpulse(SnowTrack.Side(0)*4);b.ApplyBodyImpulse(-SnowTrack.Side(0)*4);
        SleighContacts.Resolve(pair);
        Check(Separated(a,b),"side impact separates sleds");
        Check((b.PlanarVelocity-a.PlanarVelocity).Dot(SnowTrack.Side(0))>=-.1f,"side impact exchanges lateral momentum");
        a.Reset(1.4f,0);b.Reset(1.4f,0);b.Position+=Vector3.Up*5;
        var high=b.Position;var low=a.Position;
        Check(SleighContacts.Resolve(pair)==0&&a.Position==low&&b.Position==high,"jumping above a rival does not cause a false collision");
        a.Reset(1.4f,0);b.Reset(1.4f,.5f);SleighContacts.Resolve(pair);
        Check(Separated(a,b),"banked elevated corners resolve body contacts");

        a.Reset(-.06f,0);b.Reset(0,0);a.AiSpeed=39;b.AiSpeed=0;a.Speed=39;
        int contactsBefore=BodyContacts;SimulateRacers(.25f);
        Check(BodyContacts>contactsBefore,"large frame at turbo speed detects impact");
        Check((b.Position-a.Position).Dot(a.Forward)>1,"fast rear sled cannot tunnel through parked rival");
        Check(Separated(a,b),"AI retains corrected position on following steps");

        foreach(var s in Racers){s.Reset(0,7.8f);s.AiSpeed=0;}
        int passes=0;
        for(;passes<60;passes++){SleighContacts.Resolve(Racers);bool apart=true;for(int i=0;i<Racers.Count;i++)for(int j=i+1;j<Racers.Count;j++)apart&=Separated(Racers[i],Racers[j]);if(apart)break;}
        GD.Print($"PILEUP: separated after {passes+1} solver passes");
        bool allSeparated=true;
        for(int i=0;i<Racers.Count;i++)for(int j=i+1;j<Racers.Count;j++)allSeparated&=Separated(Racers[i],Racers[j]);
        Check(allSeparated,$"{Racers.Count}-sled pileup separates at snowbank");
        Check(Racers.All(s=>Mathf.Abs(s.Lane)<=SnowTrack.HalfWidth+1.01f),"pileup keeps sleds inside track limits");
        foreach(var s in Racers){s.Reset(0,0);s.AiSpeed=0;}
        for(int n=0;n<90;n++)SimulateRacers(1f/60);
        allSeparated=true;
        for(int i=0;i<Racers.Count;i++)for(int j=i+1;j<Racers.Count;j++)allSeparated&=Separated(Racers[i],Racers[j]);
        Check(allSeparated&&Racers.All(s=>float.IsFinite(s.Position.X)&&s.Cargo==20),"continued traffic stays finite, solid and cargo-safe");
        Reset();GD.Print(_testFailed?"CONTACTS FAIL":"CONTACTS PASS");GetTree().Quit(_testFailed?4:0);
    }
    private void RunMechanicsChecks()
    {
        if (_testStep != 0) return; _testStep++;
        var target = Racers[1];
        Check(Racers.All(r => r.Cargo == 20), "all racers start with 20");
        Check(ThrowGift(Player) && Player.Cargo == 19, "shoot consumes one");
        Check(!ThrowGift(Player) && Player.Cargo == 19, "cooldown cannot consume cargo");
        int originalSupply = Pickups.Count;
        Check(GiftImpact(target, Player) && target.Cargo == 17 && target.Stun > 0, "hit stops rival and removes 3");
        Check(Pickups.Count == originalSupply + 3, "three collectible gifts spawned");
        Check(!GiftImpact(target, Player) && target.Cargo == 17, "temporary immunity prevents repeated cargo loss");
        var drop = Pickups.First(p => p.Dropped); Player.Position = drop.GroundPosition;
        Check(!drop.TryCollect(Player, this), "falling package cannot be collected in midair");
        drop.Age = .8f;
        Check(drop.TryCollect(Player, this) && Player.Cargo == 20, "attacker recovers dropped gift");
        Check(!drop.TryCollect(target, this), "pickup cannot be duplicated");
        var own = Pickups.First(p => p.Dropped && p != drop); own.Age = 1; target.Position = own.GroundPosition;
        Check(own.TryCollect(target, this) && target.Cargo == 18, "victim may recover its own gift");
        target.Invulnerability = 0; target.TakeGifts(16);
        int before = Pickups.Count;
        Check(GiftImpact(target, Player) && target.Cargo == 0 && Pickups.Count == before + 2, "low inventory drops only remaining gifts");
        target.FireCooldown = target.Stun = 0;
        Check(!ThrowGift(target) && target.Cargo == 0, "zero gifts cannot shoot or go negative");
        var fixedGift = Pickups.First(p => !p.Dropped); target.Position = fixedGift.GroundPosition;
        Check(fixedGift.TryCollect(target, this) && target.Cargo == fixedGift.Amount, "AI can collect circuit gifts");
        int saved = Player.Cargo, gate = Player.NextGate; Recover();
        Check(Player.Cargo == saved && Player.NextGate == gate, "recover preserves cargo and checkpoints");

        var pad = Features.First(f => f.Type == TrackFeature.Kind.Boost);
        Player.Stun = Player.Boost = 0; Player.Position = pad.Position;
        ApplyTrackEffects(Player, 1f/60); Check(Player.Boost > 0, "turbo pad activates");
        Player.Boost = 0; ApplyTrackEffects(Player, 1f/60); Check(Player.Boost == 0, "pad cooldown prevents standing turbo farm");
        var snow = Features.First(f => f.Type == TrackFeature.Kind.DeepSnow); Player.Position = snow.Position;
        ApplyTrackEffects(Player, 1f/60); Check(Player.TerrainLimit == 12, "deep snow limits speed");
        var ice = Features.First(f => f.Type == TrackFeature.Kind.Ice); Player.Position = ice.Position;
        ApplyTrackEffects(Player, 1f/60); Check(Player.GripMultiplier < .3f, "ice reduces traction");
        var ball = Features.First(f => f.Type == TrackFeature.Kind.Snowball); ball.Animate(1);
        Player.Position = SnowTrack.Surface(ball.Angle, ball.CurrentLane);
        int safeCargo = Player.Cargo; ApplyTrackEffects(Player, 1f/60);
        Check(Player.Stun > 0 && Player.Cargo == safeCargo, "moving snowball stops without inventing gift damage");

        // The later finisher must beat the earlier one when extra cargo compensates.
        foreach (var s in Racers) s.Reset(0,0);
        Player.TakeGifts(12); Player.Finish(90); target.TakeGifts(5); target.Finish(94);
        Check(Player.AdjustedTime == 82 && target.AdjustedTime == 79 && Standings[0] == target, "94s/15 beats 90s/8");
        Player.GiveGifts(100); Player.TakeGifts(5);
        Check(Player.DeliveredGifts == 8 && Player.Cargo == 8 && !ThrowGift(Player), "finished cargo and score are frozen");
        Check(!Finished && Provisional, "results remain provisional before other deliveries");
        Reset(); Check(Racers.All(r => r.Cargo == 20 && r.FinishTime < 0) && Pickups.Count == 39 && !Finished, "restart restores finite supply and cargo");
        GD.Print(_testFailed ? "MECHANICS FAIL" : "MECHANICS PASS"); GetTree().Quit(_testFailed ? 4 : 0);
    }
    private void RunJumpChecks()
    {
        if (_visualTest) return;
        if (_testTime > 30) { Check(false, "jump test timeout"); return; }
        if (_testStep == 0)
        {
            Check(Enumerable.Range(0,480).Max(i=>SnowTrack.Point(i*Mathf.Tau/480).Y)>24, "track climbs above 24m");
            Check(Enumerable.Range(0,480).Max(i=>Mathf.Abs(SnowTrack.Surface(i*Mathf.Tau/480,7).Y-SnowTrack.Surface(i*Mathf.Tau/480,-7).Y))>4, "banked corners have real cross-track elevation");
            float near = SnowTrack.Nearest(SnowTrack.Point(1.4f)+Vector3.Up*100);
            Check(Mathf.Abs(Mathf.AngleDifference(near,1.4f))<.02f, "track lookup ignores flight altitude");
            foreach(var r in Racers.Skip(1))r.Finish(1);
            _testStep=1;
        }
        if (_testStep == 1)
        {
            Player.Reset(SnowTrack.Jumps[_jumpIndex].Start-.03f,0); Player.Speed=27; Player.AiSpeed=27;
            _maxAirGap=0; TestKey(Key.Space,false); _testStep=2;
        }
        if (_testStep == 2 && Player.JumpCount>0)
        {
            Check(Player.Airborne && Player.VerticalVelocity>0,$"ramp {_jumpIndex+1} launches upward");
            TestKey(Key.Space,true); _testStep=3;
        }
        if (_testStep == 3)
        {
            _maxAirGap=Mathf.Max(_maxAirGap,Player.Position.Y-SnowTrack.SurfaceAt(Player.Position).Y);
            if(Player.LandingCount>0)
            {
                Check(_maxAirGap>2,$"ramp {_jumpIndex+1} genuine ballistic flight");
                Check(!Player.Airborne && Player.Boost>0,$"ramp {_jumpIndex+1} trick awards landing boost");
                TestKey(Key.Space,false); _jumpIndex++;
                if(_jumpIndex==SnowTrack.Jumps.Length)
                {
                    // A high jumper cannot collect a ground package through the air.
                    var pickup=Pickups.First(p=>!p.Dropped); Player.Reposition(.3f,0); Player.Position=pickup.GroundPosition+Vector3.Up*7;
                    Check(!pickup.TryCollect(Player,this),"ground gifts respect vertical separation");
                    int saved=Player.Cargo; Recover(); Check(!Player.Airborne && Player.Cargo==saved,"recovery lands on elevated track without cargo reset");
                    var victim=Racers[1]; victim.Reset(1.4f,0);
                    var highShot=new Gift { Sender=Player, Direction=Player.Forward, TravelSpeed=60, Position=victim.Position-Player.Forward*2+Vector3.Up*7 };
                    AddChild(highShot);
                    Check(highShot.Tick(.08f,this) && victim.Cargo==20,"projectile above a rival cannot hit through altitude"); highShot.QueueFree();
                    var lowShot=new Gift { Sender=Player, Direction=Player.Forward, TravelSpeed=60, Position=victim.Position-Player.Forward*2+Vector3.Up*.85f };
                    AddChild(lowShot);
                    Check(!lowShot.Tick(.08f,this) && victim.Cargo==17,"same-height projectile still hits on elevated track"); lowShot.QueueFree();
                    GD.Print(_testFailed?"JUMPS FAIL":"JUMPS PASS");GetTree().Quit(_testFailed?4:0);_testStep=4;
                }
                else _testStep=1;
            }
        }
    }
    private void RunHandlingChecks()
    {
        if (_testStep == 0) { foreach(var rival in Racers.Skip(1))rival.Finish(1); TestKey(Key.W, true); _testStep++; }
        if (_testStep == 1 && _testTime > 1.2f)
        {
            Check(Player.Speed > 12 && Player.Position.DistanceTo(SnowTrack.Point(-.095f)) > 5, "throttle and movement");
            TestKey(Key.Space, true); TestKey(Key.A, true); _testStep++;
        }
        if (_testStep == 2 && _testTime > 2.3f)
        {
            Check(Player.Drifting && Player.DriftCharge >= .9f, "steering and drift charge");
            TestKey(Key.Space, false); TestKey(Key.A, false); _testStep++;
        }
        if (_testStep == 3 && _testTime > 2.4f)
        {
            Check(Player.Boost > 0, "release activates boost");
            TestKey(Key.W, false); TestKey(Key.S, true); _testStep++;
        }
        if (_testStep == 4 && _testTime > 4.8f)
        {
            Check(Player.Speed < 1, "braking stops sleigh"); TestKey(Key.S, false);
            int gate = Player.NextGate, cargo = Player.Cargo; Recover();
            Check(Player.NextGate == gate && Player.Speed == 0 && Player.Cargo == cargo, "recover preserves checkpoints and gifts");
            _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true }); Check(Paused, "pause key");
            _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true }); Check(!Paused, "resume key");
            var oldPaint = Player.Paint; _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.C, Pressed = true }); Check(Player.Paint != oldPaint, "custom paint key");
            Check(Racers.All(r=>r.Team.AnimalCount==2),"every sleigh has two pulling animals");
            int savedCargo=Player.Cargo;bool wasDog=Player.Team.Dogs;
            _UnhandledInput(new InputEventKey {PhysicalKeycode=Key.V,Pressed=true});
            Check(Player.Team.Dogs!=wasDog&&Player.Team.AnimalCount==2&&Player.Cargo==savedCargo,"V switches reindeer and huskies without resetting cargo");
            Check(Player.Team.HarnessColor==Player.Paint,"animal harnesses match customized sleigh color");
            GD.Print(_testFailed ? "HANDLING FAIL" : "HANDLING PASS"); _testStep++; GetTree().Quit(_testFailed ? 4 : 0);
        }
    }
}
