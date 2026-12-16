// Migrated from Scripts/Race.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SantaDrift {

public partial class Race : Node3D
{
    public const int Laps = 3;
    // Sempre hi ha 8 trineus a la pista: en local, tu i 7 rivals; online, de 2 a 8 humans i bots a la resta.
    public const int MaxRacers = 8;
    public static readonly string[] RacerNames = { "Tu", "Neus", "Nicolau", "Espurna", "Gebre", "Estel", "Pastoret", "Llum" };
    private static readonly Color[] RacerColors = { Art.Red, new("59d8c0"), new("bd91ef"), new("f6b85b"), new("53aee6"), new("f08fba"), new("7ccf5a"), new("e8d9c4") };
    private static readonly int[] RacerCharacters = { 0, 6, 5, 4, 1, 2, 3, GarageConfig.ClassCharacter };
    // Graella de dues columnes: el jugador local surt a la segona fila, com abans.
    private static readonly int[] GridSlot = { 2, 1, 0, 3, 4, 5, 6, 7 };
    public readonly List<Sleigh> Racers = new();
    public readonly List<TrackFeature> Features = new();
    public readonly List<LooseGift> Pickups = new();
    public readonly List<MysteryBox> MysteryBoxes = new();
    private readonly List<Gift> _gifts = new();
    private readonly List<(Node3D node, Vector3 velocity, float life)> _bursts = new();
    public Sleigh Player;
    public readonly GarageConfig Appearance=new();
    public GarageMenu Garage;
    public OnlineSession Online;
    public bool ModeScreen,RoomOpen,OnlineMenuOpen;
    public DriveInput? NetworkTestInput;
    private SnowTrack _track;
    public bool GarageOpen=>!Started&&!ModeScreen&&!RoomOpen&&!(Online?.InMatch??false);
    public void ChooseLocal(int circuit)
    {
        if(Online.Active)Online.Leave();
        RestoreLocalPlayers();ChangeCircuit(circuit);Reset();ModeScreen=RoomOpen=OnlineMenuOpen=false;Garage.Refresh();
    }
    public void RestoreLocalPlayers()
    {
        for(int i=0;i<Racers.Count;i++)
        {
            var sled=Racers[i];sled.IsPlayer=i==0;sled.RemoteHuman=false;sled.RemoteInput=DriveInput.Stopped;
            sled.DriverName=RacerNames[i];sled.RefreshName();
        }
        Player=Racers[0];Appearance.Apply(Player);
    }
    public void ChangeCircuit(int circuit)
    {
        if(SnowTrack.Circuit==circuit)return;
        RemoveChild(_track);_track.QueueFree();
        foreach(var f in Features){RemoveChild(f);f.QueueFree();}Features.Clear();
        foreach(var box in MysteryBoxes){RemoveChild(box);box.QueueFree();}MysteryBoxes.Clear();
        RemoveTions();
        SnowTrack.Select(circuit);_track=new SnowTrack();AddChild(_track);BuildFeatures();BuildMysteryBoxes();BuildTions();
    }
    public void NotifyDriver(Sleigh sled,string text,float seconds)
    {
        if(sled.IsPlayer)Toast(text,seconds);
        else if(sled.RemoteHuman)Online.Notify(Racers.IndexOf(sled),text,seconds);
    }
    public void BeginConfiguredRace()
    {
        if(Started)return;
        Appearance.Apply(Player);
        if(!AnyTest && Appearance.Save()!=Error.Ok)GD.PushWarning("No s'ha pogut guardar l'estil del garatge.");
        if(Online.Active){Online.UpdateLocalStyle();RoomOpen=true;return;}
        Start();
    }

    void AssignLocalRivals()
    {
        int count = Art.ConductorSlots.Length;
        int character = SnowTrack.Circuit % count;
        foreach (var racer in Racers)
        {
            if (racer == Player) continue;
            if (character == Player.CharacterIndex) character = (character + 1) % count;
            if (racer.CharacterIndex != character)
            {
                racer.CharacterIndex = character;
                racer.RebuildAppearance();
            }
            character = (character + 1) % count;
        }
    }
    public FestiveAudio Sound;
    public SnowEffects Snow;
    public float Elapsed, Countdown = 3.5f;
    public int Hits;
    public string Message = "";
    public float MessageTime;
    public bool Started, Finished, Paused;
    public bool PlayerFinished => Player.FinishTime >= 0;
    public bool Provisional => PlayerFinished && !Finished;
    private Camera3D _camera;
    private float _contactToastCooldown;
    public int BodyContacts { get; private set; }
    public Sleigh[] Standings => Racers.OrderBy(r => r.FinishTime < 0 ? 1 : 0)
        .ThenBy(r => r.FinishTime < 0 ? -r.Progress : r.AdjustedTime)
        .ThenBy(r => r.FinishTime).ThenByDescending(r => r.DeliveredGifts)
        .ThenBy(r => Racers.IndexOf(r)).ToArray();
    public int Place => PlayerFinished ? Array.IndexOf(Standings, Player) + 1 : Racers.Count(r => r != Player && (r.FinishTime >= 0 || r.Progress > Player.Progress)) + 1;

    public override void _Ready()
    {
        ReadTestArguments();
        ModeScreen=!AnyTest;
        BuildAtmosphere();
        SnowTrack.Select(0);_track=new SnowTrack();AddChild(_track);
        for (int i = 0; i < MaxRacers; i++)
        {
            var sled = new Sleigh { IsPlayer = i == 0, DriverName = RacerNames[i], Paint = RacerColors[i], AnimalKind=RacerCharacters[i]==GarageConfig.KingCharacter?GarageConfig.Camels:i%2, CharacterIndex=RacerCharacters[i], StyleIndex=i%3, AiSpeed = 23.4f + i * .4f };
            AddChild(sled); Racers.Add(sled);
        }
        Player = Racers[0];
        if(!AnyTest)Appearance.Load();
        Appearance.Apply(Player);
        Sound=new FestiveAudio();AddChild(Sound);Snow=new SnowEffects();AddChild(Snow);
        Online=new OnlineSession {Race=this,Name="Online"};AddChild(Online);
        BuildFeatures();
        BuildMysteryBoxes();
        BuildTions();
        _camera = new Camera3D { Fov = 74, Far = LowPower ? 430 : 650, Current = true }; AddChild(_camera); AddFallingSnow(_camera);
        var canvas = new CanvasLayer(); AddChild(canvas); canvas.AddChild(new Hud { Race = this });
        Garage=new GarageMenu {Race=this};canvas.AddChild(Garage);
        canvas.AddChild(new SessionMenu {Race=this});
        Reset(); StartTestIfRequested();
        GD.Print("Santa Drift — Local / Online");
    }
    private void BuildMysteryBoxes()
    {
        foreach(float raw in new[]{.35f,1.45f,2.85f,4.35f,5.75f})
            foreach(float lane in new[]{-5f*SnowTrack.LaneScale,0f,5f*SnowTrack.LaneScale})
            {
                float angle=SnowTrack.Place(raw);
                var box=new MysteryBox {Angle=angle,Lane=SnowTrack.FitLane(angle,lane)};AddChild(box);MysteryBoxes.Add(box);
            }
    }
    private void BuildFeatures()
    {
        void Add(TrackFeature.Kind kind, float angle, float lane, float width, float length)
        {
            var f = new TrackFeature { Type = kind, Angle = angle, Lane = lane, Width = width, Length = length };
            AddChild(f); Features.Add(f);
        }
        void Feature(TrackFeature.Kind kind, float angle, float lane, float width, float length)
        {
            angle = SnowTrack.Place(angle);
            bool area = kind != TrackFeature.Kind.Snowman && kind != TrackFeature.Kind.Snowball;
            lane *= SnowTrack.LaneScale; if (area) width *= SnowTrack.LaneScale;
            int fork = Math.Max(SnowTrack.ForkIndex(angle - .04f), SnowTrack.ForkIndex(angle + .04f));
            if (fork >= 0)
            {
                // La bola de neu travessa tota la calçada: a les bifurcacions es posa just després.
                if (kind == TrackFeature.Kind.Snowball) angle = SnowTrack.Forks[fork].End + .07f;
                else { lane = SnowTrack.FitLane(angle, lane); width = Mathf.Min(width, SnowTrack.HalfWidthAt(angle) - SnowTrack.DividerHalf(angle) - 4); }
            }
            Add(kind, angle, lane, width, length);
        }
        // Anelles de vent: passar-hi per dins dona turbo. Les baixes es poden agafar per terra;
        // les altes només volant (els rens s'enlairen a partir de mitja velocitat).
        Ring(.24f, -3.7f, false);
        Ring(1.27f, 3.8f, true);
        Ring(2.65f, -3.8f, false);
        Ring(4.12f, 3.8f, true);
        Ring(5.62f, -3.7f, false);
        void Ring(float angle, float lane, bool high)
        {
            angle = SnowTrack.Place(angle);
            lane *= SnowTrack.LaneScale; lane = SnowTrack.FitLane(angle, lane);
            var f = new TrackFeature { Type = TrackFeature.Kind.Ring, Angle = angle, Lane = lane, High = high };
            f.Width = f.Length = f.Radius * 2; AddChild(f); Features.Add(f);
        }
        Feature(TrackFeature.Kind.DeepSnow, .82f, 2.8f, 6.2f, 13);
        Feature(TrackFeature.Kind.DeepSnow, 2.34f, -2.8f, 6.2f, 13);
        Feature(TrackFeature.Kind.DeepSnow, 4.8f, 2.8f, 6.2f, 13);
        Feature(TrackFeature.Kind.Ice, 1.76f, 0, 12.5f, 15);
        Feature(TrackFeature.Kind.Ice, 3.72f, 0, 12.5f, 15);
        Feature(TrackFeature.Kind.Snowball, 2.08f, 0, 3, 3);
        Feature(TrackFeature.Kind.Snowball, 5.1f, 0, 3, 3);
        Feature(TrackFeature.Kind.Snowman, 3.18f, -3, 3, 3);
        Feature(TrackFeature.Kind.Snowman, 3.32f, 3, 3, 3);
        Feature(TrackFeature.Kind.Snowman, 3.46f, -3, 3, 3);
        // Camí alt: dues anelles sobre el pont (una baixa i una alta). Camí baix: neu fonda (i regals, vegeu Reset).
        foreach (var fork in SnowTrack.Forks)
        {
            float up = SnowTrack.BranchCenter(fork.UpSide), low = SnowTrack.BranchCenter(fork.LowSide);
            foreach (var (u, offset, high) in new[] { (.47f, -3.5f, false), (.61f, 3.5f, true) })
            {
                var ring = new TrackFeature { Type = TrackFeature.Kind.Ring, Angle = fork.At(u), Lane = up + fork.UpSide * offset, High = high };
                ring.Width = ring.Length = ring.Radius * 2; AddChild(ring); Features.Add(ring);
            }
            Add(TrackFeature.Kind.DeepSnow, fork.At(.58f), low + fork.LowSide * 4.5f, 6.5f, 11);
        }
    }
    public void Reset()
    {
        _nextEntityId=0;
        foreach (var g in _gifts) g.QueueFree(); _gifts.Clear();
        foreach (var p in Pickups) p.QueueFree(); Pickups.Clear();
        foreach (var b in _bursts) b.node.QueueFree(); _bursts.Clear();
        for (int i = 0; i < Racers.Count; i++){ int g = GridSlot[i]; Racers[i].Reset(-.025f - g / 2 * .1f, (g % 2 == 0 ? -2.1f : 2.1f) * SnowTrack.LaneScale);Racers[i].ResetReplica();}
        foreach (var f in Features) f.Reset();
        foreach(var box in MysteryBoxes)box.Reset();
        ResetNadal();
        // Finite, shared supply: no passive refill or farming one respawn point.
        for (int i = 0; i < 30; i++)
        {
            float t = SnowTrack.Place(.48f + i * (Mathf.Tau - .65f) / 30);
            float lane = (i % 3 == 0 ? -5.3f : i % 3 == 1 ? 5.3f : 0) * SnowTrack.LaneScale;
            // Els regals suren: uns a l'abast anant per terra i, un de cada tres, alts (només volant).
            var surface = SnowTrack.Surface(t, SnowTrack.FitLane(t, lane));
            SpawnPickup(LooseGift.Hover(surface, i % 3 == 0 ? LooseGift.HighHover : LooseGift.LowHover), false, i % 3 == 2 ? 1 : 2);
        }
        // El camí baix té més regals per recollir: compensa que el pont és més ràpid.
        foreach (var fork in SnowTrack.Forks)
            for (int i = 0; i < 6; i++)
            {
                float t = fork.At(.4f + i / 2 * .1f), lane = SnowTrack.BranchCenter(fork.LowSide) + (i % 2 == 0 ? -4f : 4f) + (i / 2 == 1 ? fork.LowSide * 3 : 0);
                SpawnPickup(LooseGift.Hover(SnowTrack.Surface(t, lane), LooseGift.LowHover), false, 2);
            }
        foreach (var jump in SnowTrack.Jumps)
            for (int i = 0; i < 3; i++)
                SpawnPickup(SnowTrack.Surface(jump.Lip + .035f + i * .035f) + Vector3.Up * (3.8f + Mathf.Sin((i+1) * Mathf.Pi/4) * 1.1f), false, 2);
        Started = Finished = Paused = false; Elapsed = 0; Hits = 0;
        Countdown = 3.5f; MessageTime = 0;
        BodyContacts = 0; _contactToastCooldown = 0;
        Sound.Reset(Player);Snow.Reset();
        _camera.Position = Player.Position - Player.Forward * CameraBack + Vector3.Up * CameraHeight;
        _camera.LookAt(Player.Position + Player.Forward * CameraAim + Vector3.Up * .6f);
        _camera.Fov = 64;
    }
    // Càmera de seguiment (m): distància darrere el trineu, alçada i punt on mira per davant.
    public const float CameraBack = 6.6f, CameraHeight = 3.7f, CameraAim = 9f;
    public void Start()
    {
        if (!Online.Active) AssignLocalRivals();
        Started = true;
        Paused = false;
    }
    public void Toast(string text, float seconds) { Message = text; MessageTime = seconds; }
    public override void _UnhandledInput(InputEvent input)
    {
        if (input is not InputEventKey key || !key.Pressed || key.Echo) return;
        if(key.PhysicalKeycode==Key.M)Sound.ToggleMute();
        if(key.PhysicalKeycode==Key.N)Sound.ToggleMusic();
        if(key.PhysicalKeycode==Key.Equal||key.PhysicalKeycode==Key.Plus)Sound.ChangeVolume(.1f);
        if(key.PhysicalKeycode==Key.Minus)Sound.ChangeVolume(-.1f);
        if(ModeScreen||RoomOpen)return;
        if(GarageOpen){Garage.HandleKey(key.PhysicalKeycode);return;}
        if(Online.Active)
        {
            if(key.PhysicalKeycode==Key.Escape)OnlineMenuOpen=!OnlineMenuOpen;
            if(OnlineMenuOpen)return;
            if(key.PhysicalKeycode==Key.Enter&&Finished){if(Online.IsHost)Online.ReturnToRoom();else Toast("ESPERANT QUE L'AMFITRIÓ TORNI A LA SALA",2);}
            if(key.PhysicalKeycode==Key.E)Online.SendAction(1);
            if(key.PhysicalKeycode==Key.F)Online.SendAction(2);
            if(key.PhysicalKeycode==Key.R)Online.SendAction(3);
            return;
        }
        if (key.PhysicalKeycode == Key.Enter && Finished) { Reset(); Garage.Refresh(); return; }
        if (key.PhysicalKeycode == Key.Escape && Started && !Finished) Paused = !Paused;
        if (key.PhysicalKeycode == Key.R && Started && !Paused && !PlayerFinished) Recover();
        if (key.PhysicalKeycode == Key.E && Started && Countdown <= 0 && !Paused && !PlayerFinished) ThrowGift(Player);
        if (key.PhysicalKeycode == Key.F) UseAbility(Player);
        if (key.PhysicalKeycode == Key.C) { Appearance.Cycle(1,1);Appearance.Apply(Player); }
        if(key.PhysicalKeycode==Key.V)
        {
            Appearance.Cycle(GarageConfig.AnimalField,1);Appearance.Apply(Player);
            Toast(GarageConfig.OptionName(GarageConfig.AnimalField, Player.AnimalKind).ToUpperInvariant(),1);
        }
    }
    private void Recover()
    {
        float t = SnowTrack.Nearest(Player.Position);
        Player.Reposition(t, SnowTrack.DividerHalf(t) > .05f ? SnowTrack.BranchCenter(Player.LaneSide) : 0); Toast("TRINEU RECOL·LOCAT", 1);
    }
    public bool ThrowGift(Sleigh owner)
    {
        if (owner.Stun > 0 || owner.FinishTime >= 0 || owner.FireCooldown > 0) return false;
        if (!owner.SpendGift()) { if (owner.IsPlayer) Toast("SENSE REGALS: RECULL-NE A LA PISTA", 1.1f); return false; }
        owner.FireCooldown = .5f;
        var g = new Gift { Sender = owner, Direction = owner.AimDirection, TravelSpeed = 38 + owner.Speed * .5f, Position = owner.Position + owner.AimDirection * 4.8f + Vector3.Up * .85f };
        g.NetworkId=++_nextEntityId;AddChild(g); _gifts.Add(g);if(owner.IsPlayer)Sound.Cue("throw");return true;
    }
    public bool GiftImpact(Sleigh target, Sleigh attacker)
    {
        if(TryShieldBlock(target))return false;
        if (!target.Hit()) return false;
        int lost = target.TakeGifts(3);
        for (int i = 0; i < lost; i++)
        {
            var spot = target.Position + SnowTrack.Tangent(target.TrackAngle) * (3.6f + i * .6f) + SnowTrack.Side(target.TrackAngle) * (i - 1) * 2.1f;
            SpawnPickup(LooseGift.Hover(SnowTrack.OnRoad(spot, target.LaneSide), LooseGift.DroppedHover), true, 1, target.Position + Vector3.Up);
        }
        Burst(target.Position + Vector3.Up, attacker.Paint);
        if (attacker.HumanControlled) { Hits++; NotifyDriver(attacker,$"IMPACTE! {target.DriverName.ToUpper()} PERD {lost} REGALS", 1.6f); }
        NotifyDriver(target,$"T'HAN TOCAT! −{lost} REGALS", 1.5f);
        return true;
    }
    private bool TryShieldBlock(Sleigh target)
    {
        if(target.FinishTime>=0 || !target.BlockProjectile())return false;
        Burst(target.Position+Vector3.Up,Art.Ice);
        NotifyDriver(target,"L'ESCUT HA BLOQUEJAT L'IMPACTE!",1.2f);if(target.IsPlayer)Sound.Cue("hit");
        return true;
    }
    public bool SnowballImpact(Sleigh target,Sleigh attacker)
    {
        if(TryShieldBlock(target)||!target.Hit())return false;
        Burst(target.Position+Vector3.Up,Colors.White);
        NotifyDriver(target,"BOLA DE NEU! CONSERVES ELS REGALS",1.3f);NotifyDriver(attacker,"RIVAL CONGELAT!",1.3f);
        if(target.IsPlayer||attacker.IsPlayer)Sound.Cue("hit");
        return true;
    }
    public bool HasIncomingShot(Sleigh sled)=>_gifts.Any(g=>g.Sender!=sled&&g.Position.DistanceTo(sled.Position)<22&&(sled.Position-g.Position).Normalized().Dot(g.Direction)>.85f);
    public bool UseAbility(Sleigh owner)
    {
        if(!Started||Countdown>0||Paused||Finished||owner.FinishTime>=0||owner.Stun>0||owner.Ability==HolidayAbility.None)return false;
        var ability=owner.ConsumeAbility();
        if(ability==HolidayAbility.Snowball)
        {
            var shot=new Gift {Sender=owner,IsSnowball=true,Direction=owner.AimDirection,TravelSpeed=45+owner.Speed*.5f,
                Position=owner.Position+owner.AimDirection*4.8f+Vector3.Up*.85f};
            shot.NetworkId=++_nextEntityId;AddChild(shot);_gifts.Add(shot);
        }
        else if(ability==HolidayAbility.Shield)owner.ActivateShield();
        else if(ability==HolidayAbility.Coal)DropCoal(owner);
        else if(ability==HolidayAbility.ReisGift){owner.GiveGifts(ReisReward);Burst(owner.Position+Vector3.Up*1.5f,new("6a3fa0"));}
        else owner.ActivateCookies();
        if(owner.IsPlayer)
        {
            Sound.Cue(ability switch{HolidayAbility.Cookies=>"boost",HolidayAbility.Shield=>"pickup",HolidayAbility.Coal=>"coal",HolidayAbility.ReisGift=>"reis",_=>"throw"});
            Toast(ability switch{HolidayAbility.Cookies=>"GALETES! SOM-HI, EQUIP!",HolidayAbility.Shield=>"ESCUT ACTIU · 6 SEGONS",
                HolidayAbility.Coal=>"CARBÓ AL DARRERE! COMPTE QUI VE",HolidayAbility.ReisGift=>"OR, ENCENS I MIRRA: +3 REGALS!",_=>"BOLA DE NEU!"},1.2f);
        }
        else if(owner.RemoteHuman&&ability==HolidayAbility.ReisGift)NotifyDriver(owner,"OR, ENCENS I MIRRA: +3 REGALS!",1.2f);
        return true;
    }
    public LooseGift SpawnPickup(Vector3 spot, bool dropped, int amount, Vector3? origin = null)
    {
        var p = new LooseGift { GroundPosition = spot, Dropped = dropped, Amount = amount, SpawnOrigin = origin ?? spot + Vector3.Up * .8f };
        p.NetworkId=++_nextEntityId;AddChild(p); Pickups.Add(p); return p;
    }
    public void ApplyTrackEffects(Sleigh sled, float dt)
    {
        sled.TerrainLimit = 100; sled.GripMultiplier = 1; sled.SurfaceName = "";
        foreach (var f in Features) f.Apply(sled, this, dt);
    }
    public float ChooseAiLane(Sleigh sled)
    {
        float desired = Mathf.Sin(sled.TrackAngle * 3 + Racers.IndexOf(sled)) * 2.8f * SnowTrack.LaneScale, best = .25f;
        foreach (var p in Pickups)
        {
            if (!p.Available) continue;
            float t = p.TrackAngle, ahead = Mathf.PosMod(t - sled.TrackAngle, Mathf.Tau);
            if (ahead > .015f && ahead < best)
            { best = ahead; desired = (p.GroundPosition - SnowTrack.Point(t)).Dot(SnowTrack.Side(t)); }
        }
        // Alguns rivals van a picar el tió quan està despert.
        if(Racers.IndexOf(sled)%2==1)
            foreach(var tio in Tions)
            {
                float ahead=Mathf.PosMod(tio.Angle-sled.TrackAngle,Mathf.Tau);
                if(tio.Awake&&ahead>.02f&&ahead<best){best=ahead;desired=tio.Lane;}
            }
        if(sled.Ability==HolidayAbility.None)
            foreach(var box in MysteryBoxes)
            {
                float ahead=Mathf.PosMod(box.Angle-sled.TrackAngle,Mathf.Tau);
                if(box.Available&&ahead>.015f&&ahead<best){best=ahead;desired=box.Lane;}
            }
        foreach (var f in Features)
        {
            float ahead = Mathf.PosMod(f.Angle - sled.TrackAngle, Mathf.Tau);
            if (ahead > .32f) continue;
            if (f.Type == TrackFeature.Kind.Ring && best >= .24f && (!f.High || sled.Flight > .5f)) desired = f.Lane;
            if ((f.Type == TrackFeature.Kind.DeepSnow || f.Type == TrackFeature.Kind.Snowman || f.Type == TrackFeature.Kind.Snowball) && Mathf.Abs(desired - f.CurrentLane) < f.Width * .5f + 1)
                desired = (f.CurrentLane >= 0 ? -4.8f : 4.8f) * SnowTrack.LaneScale;
        }
        desired = Mathf.Clamp(desired, -5.4f * SnowTrack.LaneScale, 5.4f * SnowTrack.LaneScale);
        // Bifurcacions: cada rival tria un camí (va canviant segons el rival, la bifurcació i la volta).
        int fork = UpcomingFork(sled, out float until);
        if (fork >= 0)
        {
            var f = SnowTrack.Forks[fork];
            int side = (Racers.IndexOf(sled) + fork + sled.CompletedLaps) % 2 == 0 ? f.UpSide : f.LowSide;
            if (until > 0 || SnowTrack.DividerHalf(sled.TrackAngle) < .05f) { if (sled.LaneSide != side || until > .05f) desired = SnowTrack.BranchCenter(side); }
            else side = sled.LaneSide;
            float t = Mathf.PosMod(sled.TrackAngle + .03f, Mathf.Tau);
            if (SnowTrack.DividerHalf(t) > .05f || SnowTrack.DividerHalf(sled.TrackAngle) > .05f)
            {
                if (Mathf.Sign(desired) != side) desired = SnowTrack.BranchCenter(side);
                desired = SnowTrack.SafeLane(t, desired, side, 2);
            }
        }
        return SnowTrack.DividerHalf(sled.TrackAngle) > .05f ? desired : SnowTrack.ClampLaneToBend(sled.TrackAngle, desired);
    }
    // Bifurcació que ve (o on ja és el trineu) i quant falta per arribar-hi (negatiu si ja hi és).
    public int UpcomingFork(Sleigh sled, out float until)
    {
        until = 0;
        for (int i = 0; i < SnowTrack.Forks.Length; i++)
        {
            var f = SnowTrack.Forks[i];
            float ahead = Mathf.PosMod(f.Start - sled.TrackAngle, Mathf.Tau);
            if (ahead < .42f) { until = ahead; return i; }
            if (SnowTrack.ForkIndex(sled.TrackAngle) == i) { until = -1; return i; }
        }
        return -1;
    }
    public bool NearFork(Sleigh sled) => UpcomingFork(sled, out _) >= 0;
    public void Burst(Vector3 point, Color color)
    {
        for (int i = 0; i < 10; i++)
        {
            var cube = Art.Box(this, point, Vector3.One * .2f, i % 2 == 0 ? color : Art.Gold);
            float t = i * Mathf.Tau / 10;
            _bursts.Add((cube, new(Mathf.Cos(t) * 4, 3 + i % 3, Mathf.Sin(t) * 4), .7f));
        }
    }
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (AnyTest) RunChecks(dt);
        if (Paused) {Sound.Tick(dt,this);return;}
        MessageTime = Mathf.Max(0, MessageTime - dt);
        if(Online.IsClient&&Online.InMatch)TickReplicaWorld(dt);
        if (Started && !Finished && !Online.IsClient)
        {
            Countdown -= dt;
            if (Countdown <= 0)
            {
                Elapsed += dt;
                foreach (var f in Features) f.Animate(Elapsed);
                SimulateRacers(dt);
                foreach(var box in MysteryBoxes)box.Tick(dt,this);
                TickNadal(dt);
                for (int i = _gifts.Count - 1; i >= 0; i--) if (!_gifts[i].Tick(dt, this)) { _gifts[i].QueueFree(); _gifts.RemoveAt(i); }
                for (int i = Pickups.Count - 1; i >= 0; i--) if (!Pickups[i].Tick(dt, this)) { Pickups[i].QueueFree(); Pickups.RemoveAt(i); }
                if (Racers.All(s => s.FinishTime >= 0)) { Finished = true; GD.Print($"Race complete: delivery winner {Standings[0].DriverName}, score={Standings[0].AdjustedTime:F2}"); }
            }
        }
        for (int i = _bursts.Count - 1; i >= 0; i--)
        {
            var b = _bursts[i]; b.node.Position += b.velocity * dt; b.velocity += Vector3.Down * 10 * dt; b.life -= dt;
            if (b.life <= 0) { b.node.QueueFree(); _bursts.RemoveAt(i); } else _bursts[i] = b;
        }
        Snow.Tick(dt,this);Sound.Tick(dt,this);
        if(!Online.IsClient||!Online.InMatch)UpdateRaceView(dt);
    }

    private void UpdateRaceView(float dt)
    {
        if(_visualTest && _teamPreview)
        {
            _camera.Position=Player.Position-Player.Forward*3+SnowTrack.Side(Player.TrackAngle)*8+Vector3.Up*3.6f;
            _camera.LookAt(Player.Position+Player.Forward*1.5f+Vector3.Up*.9f);_camera.Fov=52;return;
        }
        if (_nadalPreview >= 0) { PlaceNadalCamera(_camera); return; }
        if (_visualTest && _overviewPreview)
        {
            _camera.Position = new Vector3(110,90,135)*SnowTrack.RouteScale; _camera.LookAt(new(0,8,0)); _camera.Fov = 58;
            return;
        }
        // Càmera de curses estil kart: alta i picada (mira cap avall uns 16°), el trineu queda al terç de baix
        // i es veu bé la pista que ve. S'allunya una mica amb la velocitat i segueix els rens quan volen.
        float speedK = Mathf.Clamp(Player.Speed / 28, 0, 1.3f), flightLift = Player.VisualLift;
        var cameraTarget = Player.Position - Player.Forward * (CameraBack + speedK * .9f) + Vector3.Up * (CameraHeight + speedK * .3f + flightLift * .9f);
        if (Player.Airborne) cameraTarget.Y = Mathf.Lerp(SnowTrack.SurfaceAt(Player.Position).Y, Player.Position.Y, .65f) + CameraHeight + .4f + flightLift * .9f;
        // Es corregeix amb força perquè a 100 km/h la càmera no quedi enrere.
        _camera.Position = _camera.Position.Lerp(cameraTarget, 1 - Mathf.Exp(-16 * dt));
        // Keep the banked road from hiding the sleigh during a long drift.
        float lift=0;var focus=Player.Position+Vector3.Up*1.25f;
        for(int sample=1;sample<=4;sample++)
        {
            float u=sample*.2f;var point=_camera.Position.Lerp(focus,u);
            float angle=SnowTrack.Nearest(point);var offset=point-SnowTrack.Point(angle);offset.Y=0;
            if(offset.Length()>SnowTrack.HalfWidthAt(angle)+.5f)continue;
            float ground=SnowTrack.SurfaceAt(point).Y;
            lift=Mathf.Max(lift,(ground+.5f-point.Y)/(1-u));
        }
        if(lift>0)_camera.Position+=Vector3.Up*Mathf.Min(lift,10);
        var lookAhead = SnowTrack.Surface(Player.TrackAngle + .11f);
        var aim = Player.Position + Player.Forward * CameraAim + Vector3.Up * (.6f + flightLift);
        aim.Y = Mathf.Lerp(aim.Y, lookAhead.Y + .8f + flightLift, Player.Airborne ? .15f : .45f);
        _camera.LookAt(aim);
        RacerCameraEffects(_camera, dt, speedK);
        ShakeCamera(_camera, dt);
        _camera.Fov = Mathf.Lerp(_camera.Fov, 64 + Mathf.Min(speedK, 1.15f) * 10 + (Player.Boost > 0 ? 7 : 0) + (Player.Airborne ? 3 : 0), dt * 4);
        AnnounceFlight();
    }

    public void SimulateRacers(float dt)
    {
        // Short steps prevent fast or boosted sleds crossing between collision checks.
        int steps=Math.Max(1,Mathf.CeilToInt(dt*120));
        float step=dt/steps;
        for(int i=0;i<steps;i++)
        {
            foreach(var s in Racers) if(s.FinishTime<0)
            {
                s.Tick(step,this,(_smoke||_jumpsTest||_contactsTest||(_visualTest&&_jumpPreview))&&s.IsPlayer);
                // Registre dels camins fets (per a les proves i les estadístiques).
                int fork=SnowTrack.ForkIndex(s.TrackAngle);
                if(fork>=0&&SnowTrack.DividerHalf(s.TrackAngle)>SnowTrack.DividerMax*.9f)s.BranchesTaken|=1<<(fork*2+(s.LaneSide==SnowTrack.Forks[fork].UpSide?0:1));
            }
            int contacts=SleighContacts.Resolve(Racers); BodyContacts+=contacts;
            _contactToastCooldown=Mathf.Max(0,_contactToastCooldown-step);
            if(contacts>0 && _contactToastCooldown<=0)
            {
                bool near=Racers.Any(r=>r!=Player&&r.FinishTime<0&&r.Position.DistanceTo(Player.Position)<3.5f);
                if(near && !PlayerFinished) { Toast("TOPADA!",.5f);Sound.Cue("hit");_contactToastCooldown=1.5f; }
            }
        }
    }
}

}
