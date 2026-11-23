// Migrated from Scripts/Sleigh.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System;
using System.Linq;

namespace SantaDrift {

public partial class Sleigh : Node3D
{
    public bool IsPlayer;
    public bool RemoteHuman;
    public bool HumanControlled=>IsPlayer||RemoteHuman;
    public DriveInput RemoteInput=DriveInput.Stopped;
    private Label3D _nameTag;
    string _shownName;Color _shownPaint;bool _shownPlayer;
    public void RefreshName(){if(_nameTag!=null){if(_shownName!=DriverName){_nameTag.Text=DriverName;_shownName=DriverName;}if(_shownPaint!=Paint){_nameTag.Modulate=Paint;_shownPaint=Paint;}if(_shownPlayer!=IsPlayer){_nameTag.Visible=!IsPlayer;_shownPlayer=IsPlayer;}}}
    public string DriverName = "Noel";
    public Color Paint = Art.Red;
    public int CharacterIndex,StyleIndex,TrimIndex;
    public void RebuildAppearance()
    {
        if(Model!=null){RemoveChild(Model);Model.QueueFree();}
        Model=Art.Sleigh(this,Paint,CharacterIndex,StyleIndex,TrimIndex);
        Team?.SetStyle(AnimalKind,Paint);
        OptimizeVisuals();
    }
    public void OptimizeVisuals()
    {
        // Els models articulats de l'alumnat mantenen el seu rig original.
        if(Alumnat.Rigs.Get(Model)==null&&!Alumnat.Models.Has(Art.SleighSlots[Mathf.Clamp(StyleIndex,0,2)]))
            SantaDrift.UnityDemo.RacerMeshBatch.Combine(Model);
        SantaDrift.UnityDemo.RacerMeshBatch.Combine(_cargoVisual);
        Team?.OptimizeVisuals();
    }
    public float Speed, TrackAngle, Progress, Stun, Boost, DriftCharge;
    public const float TierOneTime=.85f,TierTwoTime=1.65f,TierThreeTime=2.6f;
    public int DriftTier=>!Drifting?0:DriftCharge>=TierThreeTime?3:DriftCharge>=TierTwoTime?2:DriftCharge>=TierOneTime?1:0;
    public int BoostTier {get;private set;}
    public int LastReleasedTier {get;private set;}
    public static Color TierColor(int tier)=>tier>=3?new("ff526b"):tier==2?new("ffd15c"):new("56cfff");
    public static float TierDuration(int tier)=>tier>=3?2f:tier==2?1.3f:tier==1?.75f:0;
    public float AiSpeed = 20, Lane;
    public int NextGate = 1, CompletedLaps;
    public bool Drifting;
    public float FinishTime = -1;
    public int Cargo { get; private set; } = 20;
    public int DeliveredGifts { get; private set; }
    public HolidayAbility Ability { get; private set; }
    public float ShieldTime { get; private set; }
    public float CookieTime { get; private set; }
    private MeshInstance3D _shield;
    public static string AbilityName(HolidayAbility ability) => ability switch {
        HolidayAbility.Snowball=>"BOLA DE NEU", HolidayAbility.Shield=>"ESCUT DE GEL",
        HolidayAbility.Cookies=>"GALETES TURBO", HolidayAbility.Coal=>"CARBÓ",
        HolidayAbility.ReisGift=>"REGAL DELS REIS", _=>"CAP HABILITAT" };
    public bool StoreAbility(HolidayAbility ability)
    {
        if(Ability!=HolidayAbility.None || ability==HolidayAbility.None || FinishTime>=0)return false;
        Ability=ability;_abilityHeld=0;return true;
    }
    public HolidayAbility ConsumeAbility() { var held=Ability;Ability=HolidayAbility.None;return held; }
    public void ActivateShield() { ShieldTime=6; _shield.Visible=true; }
    public void ActivateCookies() { CookieTime=2.5f;Boost=Mathf.Max(Boost,2.5f); }
    public bool BlockProjectile()
    {
        if(ShieldTime<=0)return false;
        ShieldTime=0;_shield.Visible=false;return true;
    }
    public float AdjustedTime => FinishTime - DeliveredGifts;
    public float Invulnerability, FireCooldown, TerrainLimit = 100, GripMultiplier = 1;
    public string SurfaceName = "";
    public bool Airborne { get; private set; }
    public float VerticalVelocity { get; private set; }
    public bool AirTrick { get; private set; }
    public int JumpCount { get; private set; }
    public int LandingCount { get; private set; }
    private float _airTime, _jumpCooldown, _landingBounce;
    public Node3D Model;
    public DraftTeam Team;
    // 0 = rens, 1 = huskies, 2 = camells.
    public int AnimalKind;
    public bool UsesDogs { get => AnimalKind == 1; set => AnimalKind = value ? 1 : 0; }
    private Vector3 _motion;
    private Vector3 _bumpVelocity;
    // Animació de topada (estil Mario Kart 8): trontoll en xocar i trompo en caure.
    private float _wobble, _stunPeak;
    private float _heading, _driftSide, _fireTimer, _steerInput;
    private MeshInstance3D _leftSpark, _rightSpark;
    private StandardMaterial3D _sparkMaterial;
    private Node3D _cargoVisual;
    private int _lastVisualCargo = -1;
    private int _sparkVisualTier = -1;

    public Vector3 Forward => new(-Mathf.Sin(_heading), 0, -Mathf.Cos(_heading));
    public Vector3 PlanarVelocity => _motion + _bumpVelocity;
    public (Vector3 from, Vector3 to) CollisionSegment
    {
        get { var center = Position + Basis.Y * .72f; return (center + Basis.Z * .55f, center - Basis.Z * 3.3f); }
    }
    public Vector3 AimDirection => (Forward + Vector3.Up * (Airborne ? Mathf.Clamp(VerticalVelocity / Mathf.Max(Speed, 8), -.25f, .4f) : SlopeAlongHeading())).Normalized();
    public override void _Ready()
    {
        Model = Art.Sleigh(this, Paint,CharacterIndex,StyleIndex,TrimIndex);
        Team=new DraftTeam { Kind=AnimalKind, HarnessColor=Paint };AddChild(Team);
        _cargoVisual = new Node3D(); AddChild(_cargoVisual); UpdateCargo();
        _leftSpark = Art.Ball(this, new(-.66f, .2f, 1.1f), .16f, Art.Ice);
        _rightSpark = Art.Ball(this, new(.66f, .2f, 1.1f), .16f, Art.Ice);
        _leftSpark.Visible = _rightSpark.Visible = false;
        _sparkMaterial=Art.Material(TierColor(1),true);_sparkMaterial.Unique=true;_leftSpark.MaterialOverride=_rightSpark.MaterialOverride=_sparkMaterial;
        _shield=Art.Ball(this,new(0,1,-1.4f),2.4f,new Color(.35f,.85f,1,.18f));
        _shield.Scale=new(1, .8f, 1.55f);
        var shieldMaterial=(StandardMaterial3D)_shield.MaterialOverride;
        shieldMaterial.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
        shieldMaterial.ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded;
        for(int ring=0;ring<2;ring++)
        {
            var rim=Art.Mesh(_shield,new TorusMesh {InnerRadius=2.37f,OuterRadius=2.42f,Rings=32,RingSegments=6},Vector3.Zero,Art.Ice,true);
            if(ring==1)rim.RotationDegrees=new(90,0,0);
        }
        _shield.Visible=false;

        {
            var name = new Label3D { Text = DriverName, Position = new(0, 3.1f, 0), FontSize = 42, PixelSize = .009f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = Paint, OutlineSize = 10 };
            AddChild(name);_nameTag=name;RefreshName();
        }
        OptimizeVisuals();
    }

    public void Reset(float t, float lane)
    {
        Reposition(t, lane);
        Stun = Boost = DriftCharge = Progress = Invulnerability = FireCooldown = 0;
        CompletedLaps = 0; NextGate = 1; FinishTime = -1; Drifting = false; _fireTimer = 2;
        Cargo = 20; DeliveredGifts = 0; Lift = FlightReady = Flight = _altitudeTarget = _climbInput = 0; TerrainLimit = 100; GripMultiplier = 1; SurfaceName = ""; UpdateCargo();
        FlightEnergy = 1;
        FlightExhausted = false;
        JumpCount = LandingCount = RingsPassed = 0;
        BoostTier=LastReleasedTier=0;
        Ability=HolidayAbility.None; ShieldTime=CookieTime=0;_shield.Visible=false;
        FoundCaganer=false;BranchesTaken=0;
        Model.Visible = true;
        Team.Animate(0,0,false,false);
    }

    public void Reposition(float t, float lane)
    {
        // Mai dins de l'illa central d'una bifurcació.
        lane = SnowTrack.DividerHalf(t) > .05f ? SnowTrack.SafeLane(t, lane, lane < 0 ? -1 : 1) : lane;
        LaneSide = lane < 0 ? -1 : 1;
        TrackAngle = t; Lane = lane; Position = SnowTrack.Surface(t, lane);
        _heading = SnowTrack.Heading(t); Rotation = new(0, _heading, 0);
        _motion = _bumpVelocity = Vector3.Zero; Speed = 0; Boost = DriftCharge = 0; Drifting = false;
        _steerInput=0;
        BoostTier=0;
        CookieTime=0;
        Airborne = AirTrick = false; VerticalVelocity = _airTime = _jumpCooldown = _landingBounce = 0;
        Lift = VisualLift = Flight = FlightReady = _altitudeTarget = 0;
    }

    public bool SpendGift() { if (Cargo <= 0 || FinishTime >= 0) return false; TakeGifts(1); return true; }
    public int TakeGifts(int amount) { if (FinishTime >= 0) return 0; int lost = Math.Min(Cargo, Math.Max(0, amount)); Cargo -= lost; UpdateCargo(); return lost; }
    public void GiveGifts(int amount) { if (FinishTime >= 0) return; Cargo += Math.Max(0, amount); UpdateCargo(); }
    public void Finish(float time)
    {
        if (FinishTime >= 0) return;
        FinishTime = time; DeliveredGifts = Cargo; Speed = Boost = Stun = 0; Model.Visible = true;
        ShieldTime=CookieTime=0;_shield.Visible=false;
        Team?.Animate(0,0,false,false);
    }
    private void UpdateCargo()
    {
        if (_cargoVisual == null || _lastVisualCargo == Cargo) return;
        _lastVisualCargo = Cargo;
        SantaDrift.UnityDemo.RacerMeshBatch.Clear(_cargoVisual);
        foreach (var c in _cargoVisual.GetChildren()) { _cargoVisual.RemoveChild(c); c.QueueFree(); }
        // Pila baixa a la part del darrere (màx. 2 pisos) perquè la càmera vegi el conductor per sobre.
        int visible = Math.Min(8, (Cargo + 2) / 3);
        for (int i = 0; i < visible; i++)
            Art.Present(_cargoVisual, new((i % 2 - .5f) * .46f, .82f + i / 4 * .3f, .42f + (i / 2 % 2) * .36f), i % 2 == 0 ? new("65d9b0") : Art.Gold, .32f);
        SantaDrift.UnityDemo.RacerMeshBatch.Combine(_cargoVisual);
    }

    public void Tick(float dt, Race race, bool autoDrive = false)
    {
        float previousAngle = TrackAngle;
        Stun = Mathf.Max(0, Stun - dt); Boost = Mathf.Max(0, Boost - dt);
        ShieldTime=Mathf.Max(0,ShieldTime-dt);CookieTime=Mathf.Max(0,CookieTime-dt);
        _shield.Visible=ShieldTime>0;
        if(Boost<=0)BoostTier=0;
        _jumpCooldown = Mathf.Max(0, _jumpCooldown - dt); _landingBounce = Mathf.Max(0, _landingBounce - dt);
        Invulnerability = Mathf.Max(0, Invulnerability - dt); FireCooldown = Mathf.Max(0, FireCooldown - dt);
        race.ApplyTrackEffects(this, dt);
        if (!HumanControlled || autoDrive) TickAi(dt, race);
        else TickPlayer(dt, race);
        Position += _bumpVelocity * dt;
        _bumpVelocity *= Mathf.Exp(-4.5f * dt);
        // La IA segueix la pista per carril: si una topada l'ha desplaçada, recalcula el carril des d'on ha quedat.
        if ((!HumanControlled || autoDrive) && _bumpVelocity.LengthSquared() > .04f) MoveForBodyContact(Vector3.Zero);
        if (HumanControlled && !autoDrive) TrackAngle = SnowTrack.Nearest(Position);
        UpdateVertical(dt, race, previousAngle, autoDrive);
        // Ordered quarter-lap gates prevent farming the finish line or reversing for laps.
        int gate = NextGate % 4;
        float target = gate * Mathf.Pi / 2;
        float angleError = Mathf.Abs(Mathf.AngleDifference(TrackAngle, target));
        if (angleError < .12f && _motion.Dot(SnowTrack.Tangent(TrackAngle)) > 0)
        {
            NextGate++;
            if (gate == 0)
            {
                CompletedLaps++;
                if (CompletedLaps == Race.Laps && FinishTime < 0) Finish(race.Elapsed);
            }
        }
        Progress = (NextGate - 1) * Mathf.Pi / 2 + Mathf.Clamp(Mathf.AngleDifference((NextGate - 1) % 4 * Mathf.Pi / 2, TrackAngle), -.3f, Mathf.Pi / 2);
        AnimateModel(dt,race.Elapsed);
    }

    // Vol màgic: a poca velocitat els rens galopen per terra; quan agafen velocitat poden volar.
    // El jugador tria l'alçada amb W/S o amb la barra tàctil; la IA vola automàticament.
    // La física de la pista no canvia: l'alçada decideix què es toca (regals, anelles, tió, obstacles).
    public const float FlightStart=14,FlightFull=25,FlightHeight=2.1f,FlightCeiling=4.6f,ClimbRate=3.4f;
    public const float FlightDuration = 6f, FlightRechargeDuration = 5f;
    public float Flight { get; private set; }        // 0..1, per a les animacions
    public float FlightReady { get; private set; }   // 0..1, velocitat suficient per volar
    public float FlightEnergy { get; private set; } = 1f;
    public bool FlightExhausted { get; private set; }
    public float Lift { get; private set; }          // alçada de vol (m)
    public float VisualLift { get; private set; }
    public bool ManualAltitude => _manualAltitude;
    private float _altitudeTarget, _climbInput, _altitudeLevel=-1; private bool _manualAltitude, _replicaLift;
    // Volum que ocupa el trineu amb el conductor, a l'alçada on es veu (els rens el fan volar fins a uns 2 m).
    public int RingsPassed;
    public float ReachBottom => Position.Y + VisualLift - .9f;
    public float ReachTop => Position.Y + VisualLift + 3.0f;
    public Vector3 BodyCenter => Position + Vector3.Up * (VisualLift + 1.0f);
    // Un objecte flotant és a l'abast si és a prop en planta i dins la franja d'alçada del trineu.
    public bool Reaches(Vector3 point, float radius)
    {
        var flat = point - Position; flat.Y = 0;
        return flat.Length() <= radius && point.Y >= ReachBottom && point.Y <= ReachTop;
    }
    private void UpdateFlight(float dt,float elapsed)
    {
        float ready=Stun>0||FinishTime>=0?0:Mathf.SmoothStep(FlightStart,FlightFull,Speed);
        FlightReady=Mathf.MoveToward(FlightReady,ready,dt*(ready>FlightReady?.75f:1.5f));
        if(!_replicaLift)
        {
            if (FlightExhausted)
            {
                _altitudeTarget = 0;
                Lift = Mathf.MoveToward(Lift, 0, dt * 4.5f);
            }
            else if(_manualAltitude)
            {
                // Sense prou velocitat el sostre baixa i el trineu torna a terra.
                if(_altitudeLevel>=0)_altitudeTarget=_altitudeLevel*FlightCeiling; // barra d'alçada del mòbil
                _altitudeTarget=Mathf.Clamp(_altitudeTarget+_climbInput*ClimbRate*dt,0,FlightReady*FlightCeiling);
                Lift=Mathf.MoveToward(Lift,_altitudeTarget,dt*4.5f);
            }
            else Lift=FlightReady*FlightHeight;

            if (Lift > 0 && !FlightExhausted)
            {
                FlightEnergy = Mathf.MoveToward(FlightEnergy, 0, dt / FlightDuration);
                FlightExhausted = FlightEnergy <= 0;
            }
            else if (Lift <= 0 && !Airborne)
            {
                FlightEnergy = Mathf.MoveToward(FlightEnergy, 1, dt / FlightRechargeDuration);
                if (FlightEnergy >= 1) FlightExhausted = false;
            }
        }
        Flight=Mathf.Clamp(Lift/FlightHeight,0,1);
        VisualLift=Lift+Mathf.Sin(elapsed*2.3f+CharacterIndex)*.14f*Flight;
        var lift=Vector3.Up*VisualLift;
        Team.Position=lift+Vector3.Up*Flight*.35f;
        Team.Rotation=new(Flight*.12f,0,0);
        _cargoVisual.Position=lift;_shield.Position=new Vector3(0,1,-1.4f)+lift;
        if(_nameTag!=null)_nameTag.Position=new Vector3(0,3.1f,0)+lift;
        _leftSpark.Position=new Vector3(-.66f,.2f,1.1f)+lift;_rightSpark.Position=new Vector3(.66f,.2f,1.1f)+lift;
    }
    private void AnimateModel(float dt,float elapsed)
    {
        UpdateFlight(dt,elapsed);
        float slope = SlopeAlongHeading();
        float pitch = Airborne ? Mathf.Clamp(VerticalVelocity * .035f, -.3f, .42f) : Mathf.Atan(slope);
        float roll = Airborne ? 0 : SnowTrack.Bank(TrackAngle) * Mathf.Cos(Mathf.AngleDifference(_heading, SnowTrack.Heading(TrackAngle)));
        Rotation = new(pitch, _heading, roll);
        Model.Rotation = new(0, 0, Drifting ? _driftSide * -.12f : 0);
        Model.Position = new(0, VisualLift + Mathf.Sin(elapsed * 11) * .018f * Mathf.Min(Speed / 10, 1) * (1 - Flight) - Mathf.Sin(_landingBounce * 12) * .08f, 0);
        if (Flight > .05f) Model.Rotation = new(Model.Rotation.X + Flight * .08f, Model.Rotation.Y, Model.Rotation.Z);
        if (Airborne && AirTrick) Model.Rotation = new(0, Mathf.Sin(_airTime * 8) * .35f, Mathf.Sin(_airTime * 8) * .15f);
        Model.Visible = FinishTime >= 0 || Invulnerability <= 0 || (int)(Invulnerability * 12) % 2 == 0;
        _leftSpark.Visible = _rightSpark.Visible = DriftTier>0 || Boost > 0;
        int sparkTier=DriftTier>0?DriftTier:Math.Max(1,BoostTier);
        if(_sparkVisualTier!=sparkTier){_sparkVisualTier=sparkTier;var sparkColor=TierColor(sparkTier);_sparkMaterial.AlbedoColor=_sparkMaterial.Emission=sparkColor;}
        _leftSpark.Scale = _rightSpark.Scale = Vector3.One * (.65f+sparkTier*.35f)*(1+Mathf.Sin(elapsed*40)*.12f);
        _shield.Visible=ShieldTime>0;RefreshName();
        AnimateKnock(dt);
        Team.Flight=Flight;Team.Animate(dt,Speed*(CookieTime>0?1.3f:1),Airborne,Stun>0);
        AnimateStudentDriver(elapsed);
    }

    // Conductor de l'alumnat: s'inclina als revolts, gira el cap i aixeca els braços en llançar o amb turbo.
    private void AnimateStudentDriver(float elapsed)
    {
        var rig = Alumnat.Rigs.Get(Model);
        if (rig == null) return;
        float steer = _steerInput, speedK = Mathf.Clamp(Speed / 25, 0, 1);
        float bounce = Mathf.Sin(elapsed * 9) * .03f * speedK * (1 - Flight);
        float lean = -steer * .14f * speedK + (Drifting ? _driftSide * -.12f : 0) + (Stun > 0 ? Mathf.Sin(elapsed * 30) * .2f : 0);
        rig.Set("cos", bounce - (Boost > 0 ? .08f : 0), steer * .12f, lean);
        rig.Set("cap", Mathf.Sin(elapsed * 2.2f) * .03f, steer * .35f, 0);
        bool throwing = FireCooldown > 0;
        float wave = Mathf.Sin(elapsed * 14) * .25f;
        rig.Set("bras.R", throwing ? -2.3f : Boost > 0 ? -1.2f + wave : Mathf.Sin(elapsed * 3) * .05f, 0, 0);
        rig.Set("bras.L", Boost > 0 ? -1.2f - wave : Mathf.Sin(elapsed * 3 + 1) * .05f, 0, 0);
        rig.Apply();
    }

    public void ApplyBodyImpulse(Vector3 impulse)
    {
        impulse.Y = 0;
        float along = impulse.Dot(Forward);
        float before = Speed;
        // Com al Mario Kart 8: la topada et desplaça de costat i gairebé no et treu velocitat.
        Speed = Mathf.Clamp(Speed + along * .45f, 0, 42);
        _motion += Forward * (Speed - before);
        _bumpVelocity += (impulse - Forward * along) * 1.35f + Forward * along * .35f;
        if (_bumpVelocity.Length() > 14) _bumpVelocity = _bumpVelocity.Normalized() * 14;
        if (impulse.Length() > 2) _wobble = Mathf.Max(_wobble, Mathf.Clamp(impulse.Length() * .05f, .18f, .45f));
    }

    // Trontoll després d'una topada i trompo amb salt quan et toquen o xoques amb un obstacle.
    // Es calcula a partir de Stun, que també arriba als convidats online.
    private void AnimateKnock(float dt)
    {
        _wobble = Mathf.Max(0, _wobble - dt);
        if (Stun > 0)
        {
            if (Stun > _stunPeak + .02f) _stunPeak = Stun;
            float phase = Mathf.Clamp((_stunPeak - Stun) / .5f, 0, 1);
            Model.Rotation = new(Model.Rotation.X, Model.Rotation.Y + Stun * 7.4f, Model.Rotation.Z);
            Model.Position = Model.Position + Vector3.Up * Mathf.Sin(phase * Mathf.Pi) * .7f;
        }
        else _stunPeak = 0;
        if (_wobble > 0) Model.Rotation = new(Model.Rotation.X, Model.Rotation.Y + Mathf.Sin(_wobble * 38) * _wobble * .35f, Model.Rotation.Z + Mathf.Sin(_wobble * 45) * _wobble * .5f);
    }

    public void MoveForBodyContact(Vector3 correction)
    {
        Position += new Vector3(correction.X, 0, correction.Z);
        TrackAngle = SnowTrack.Nearest(Position);
        float width = SnowTrack.HalfWidthAt(TrackAngle);
        Lane = Mathf.Clamp((Position - SnowTrack.Point(TrackAngle)).Dot(SnowTrack.Side(TrackAngle)), -width - 1, width + 1);
        // Les topades no poden empènyer ningú a través de l'illa central.
        float divider = SnowTrack.DividerHalf(TrackAngle);
        if (divider > .05f && Mathf.Abs(Lane) < divider + .8f) Lane = LaneSide * (divider + .8f);
        else if (divider <= .05f || Mathf.Abs(Lane) > divider + .8f) LaneSide = Lane < 0 ? -1 : 1;
        var road = SnowTrack.Surface(TrackAngle, Lane);
        Position = new(road.X, Airborne ? Position.Y : road.Y, road.Z);
        Progress = (NextGate - 1) * Mathf.Pi / 2 + Mathf.Clamp(Mathf.AngleDifference((NextGate - 1) % 4 * Mathf.Pi / 2, TrackAngle), -.3f, Mathf.Pi / 2);
    }

    private void TickPlayer(float dt, Race race)
    {
        var controls=RemoteHuman?RemoteInput:race.OnlineMenuOpen?DriveInput.Stopped:DriveInput.Keyboard();
        _manualAltitude=!controls.AutoAltitude;_climbInput=Stun>0?0:controls.Climb;_altitudeLevel=controls.Level;
        float steer = controls.Steer;
        _steerInput=Mathf.MoveToward(_steerInput,steer,dt*(steer==0?9:5));
        steer=_steerInput;
        if (Stun > 0) steer = 0; // Durant el trompo no es governa.
        bool throttle = controls.Throttle;
        bool brake = controls.Brake;
        bool wantsDrift = controls.Drift && Speed > 8 && Stun <= 0 && !Airborne;
        if (wantsDrift && !Drifting && steer != 0) { Drifting = true; _driftSide = Mathf.Sign(steer); }
        if (Drifting && !wantsDrift)
        {
            int tier=DriftTier;
            bool released=!controls.Drift&&!Airborne&&Stun<=0&&Speed>8;
            if(released&&tier>0)
            {
                Boost=Mathf.Max(Boost,TierDuration(tier));BoostTier=LastReleasedTier=tier;
                race.NotifyDriver(this,tier==3?"SUPERIMPULS VERMELL!":tier==2?"IMPULS DAURAT!":"IMPULS BLAU!",1);
            }
            Drifting = false; DriftCharge = 0;
        }
        if (Drifting) DriftCharge = Mathf.Min(TierThreeTime, DriftCharge + dt);
        float t = SnowTrack.Nearest(Position);
        var roadOffset = Position - SnowTrack.Point(t); roadOffset.Y = 0;
        float roadDistance = Mathf.Abs(roadOffset.Dot(SnowTrack.Side(t)));
        // Voral de neu tova: frena progressivament i fa perdre una mica d'adherència.
        float offroad=Mathf.SmoothStep(0,2.5f,Mathf.Max(0,roadDistance-SnowTrack.HalfWidthAt(t)));
        OffRoad=Airborne?0:offroad;
        if(OffRoad>.25f&&SurfaceName.Length==0)SurfaceName="FORA DE PISTA · NEU TOVA";
        float boostLimit=CookieTime>0||BoostTier==3?43:BoostTier==1?34:39;
        float maxSpeed = Mathf.Lerp(Boost>0?boostLimit:28,19,offroad);
        if (!Airborne) maxSpeed = Mathf.Min(maxSpeed, TerrainLimit);
        if (Stun > 0) { maxSpeed = 0; Drifting = false; DriftCharge = 0; }
        float acceleration = throttle && Stun <= 0 ? 14 : -5;
        if (brake) acceleration = -24;
        if (Boost > 0 && Stun <= 0) acceleration = BoostTier==3?36:BoostTier==1?28:32;
        if (!Airborne && throttle && Stun <= 0) acceleration -= SlopeAlongHeading() * 7;
        // Per sobre del límit (voral, neu fonda, final d'un impuls) es frena progressivament, no de cop.
        Speed = Mathf.Max(0, Speed + Mathf.Min(acceleration, Speed > maxSpeed ? 0 : acceleration) * dt);
        if (Speed > maxSpeed) Speed = Mathf.MoveToward(Speed, maxSpeed, (Stun > 0 ? 30 : 18 + offroad * 8) * dt);
        float turn = (Drifting ? 1.35f : 1.1f) * Mathf.Clamp(Speed / 11, 0, 1);
        if (Airborne) turn *= .35f;
        _heading += (Drifting ? steer * .72f + _driftSide * .48f : steer) * turn * dt;
        float grip = Airborne ? 1.5f : (Drifting ? 3.1f : 9.5f) * GripMultiplier * (1 - OffRoad * .3f);
        _motion = _motion.Lerp(Forward * Speed, 1 - Mathf.Exp(-grip * dt));
        Position += _motion * dt;
        CollideWithEdge(dt, race);
    }

    private void TickAi(float dt, Race race)
    {
        _manualAltitude=false;_climbInput=0;_altitudeLevel=-1;
        float old = TrackAngle;
        // Slow for sharp corners and choose lines instead of following a fixed lane.
        float bend = Mathf.Abs(Mathf.AngleDifference(SnowTrack.Heading(old), SnowTrack.Heading(old + .16f)));
        float cruise = AiSpeed <= 0 ? 0 : Mathf.Clamp(AiSpeed - bend * 12, 15, AiSpeed);
        float limit = Stun > 0 ? 0 : Mathf.Min(TerrainLimit, CookieTime>0?43:Boost > 0 ? 38 : cruise);
        Speed = Mathf.MoveToward(Speed, limit, (Boost > 0 ? 26 : 16) * dt);
        if (Stun > 0) Speed = Mathf.MoveToward(Speed, 0, 30 * dt);
        float laneTarget = race.ChooseAiLane(this);
        // Abans d'una bifurcació la IA canvia de carril més de pressa per triar camí a temps.
        float laneRate = GripMultiplier < .5f ? 1.5f : race.NearFork(this) ? 7.5f : 5;
        if (Stun <= 0 && AiSpeed > 0) Lane = Mathf.MoveToward(Lane, laneTarget, laneRate * dt);
        float derivative = (SnowTrack.Point(old + .001f) - SnowTrack.Point(old)).Length() / .001f;
        TrackAngle = Mathf.PosMod(old + Speed / derivative * dt, Mathf.Tau);
        // La IA va per carrils: es manté dins del seu camí i fora de l'illa central.
        float divider = SnowTrack.DividerHalf(TrackAngle), width = SnowTrack.HalfWidthAt(TrackAngle);
        if (divider > .05f) { if (Mathf.Abs(Lane) < divider + 1.2f) Lane = LaneSide * (divider + 1.2f); }
        else LaneSide = (Mathf.Abs(Lane) > .3f ? Lane : laneTarget) < 0 ? -1 : 1;
        Lane = SnowTrack.ClampLaneToBend(TrackAngle, Mathf.Clamp(Lane, -width + 1.2f, width - 1.2f));
        var next = SnowTrack.Surface(TrackAngle, Lane); next.Y = Position.Y;
        _motion = (next - Position) / dt;
        Position = next;
        _heading = SnowTrack.Heading(TrackAngle);
        if (!IsPlayer && Stun <= 0)
        {
            if(Ability!=HolidayAbility.None)
            {
                _abilityHeld+=dt;
                bool target=race.Racers.Any(r=>r!=this&&r.FinishTime<0&&r.Position.DistanceTo(Position)<28&&(r.Position-Position).Normalized().Dot(Forward)>.96f);
                bool chaser=race.Racers.Any(r=>r!=this&&r.FinishTime<0&&r.Position.DistanceTo(Position)<16&&(r.Position-Position).Normalized().Dot(Forward)<-.85f);
                bool use=Ability switch{
                    HolidayAbility.Snowball=>target,HolidayAbility.Shield=>race.HasIncomingShot(this),
                    HolidayAbility.Coal=>!Airborne&&(chaser||_abilityHeld>6),HolidayAbility.ReisGift=>true,
                    _=>!Airborne&&bend<.35f};
                if(use)race.UseAbility(this);
            }
            _fireTimer -= dt;
            if (_fireTimer <= 0)
            {
                _fireTimer = 1.2f;
                bool targetAhead = race.Racers.Any(r => r != this && r.FinishTime < 0 && r.Invulnerability <= 0 && r.Position.DistanceTo(Position) < 23 && r.Position.DistanceTo(Position) > 3 && (r.Position - Position).Normalized().Dot(Forward) > .96f);
                if (Cargo > 5 && targetAhead && race.ThrowGift(this)) _fireTimer = 3.8f;
            }
        }
    }

    private float SlopeAlongHeading()
    {
        // Samples the banked surface in the actual driving direction, including sideways travel.
        var surfaceForward = SnowTrack.SurfaceForward(TrackAngle, (Position - SnowTrack.Point(TrackAngle)).Dot(SnowTrack.Side(TrackAngle)));
        float forwardSlope = surfaceForward.Y / Mathf.Max(new Vector2(surfaceForward.X, surfaceForward.Z).Length(), .1f);
        var route = SnowTrack.Tangent(TrackAngle); route.Y = 0; route = route.Normalized();
        return forwardSlope * Forward.Dot(route) + Mathf.Tan(SnowTrack.Bank(TrackAngle)) * Forward.Dot(SnowTrack.Side(TrackAngle));
    }

    private void UpdateVertical(float dt, Race race, float previousAngle, bool autoDrive)
    {
        float ground = SnowTrack.SurfaceAt(Position).Y;
        float advance = Mathf.PosMod(TrackAngle - previousAngle, Mathf.Tau);
        // El pont del camí alt s'acaba de cop: el trineu surt volant i pot fer un truc.
        if (!Airborne && _jumpCooldown <= 0 && advance > .000001f && advance < .2f)
            foreach (var fork in SnowTrack.Forks)
            {
                float drop = fork.At(SnowTrack.DropU);
                if (fork.Rise <= 0 || Mathf.PosMod(drop - previousAngle, Mathf.Tau) > advance) continue;
                float lane = (Position - SnowTrack.Point(TrackAngle)).Dot(SnowTrack.Side(TrackAngle));
                // Només si va per dalt del pont (no si ve de sota, pel camí del costat).
                if (Mathf.Sign(lane) != fork.UpSide || Position.Y < SnowTrack.EdgeY(drop - .01f, fork.UpSide) - 1.5f) break;
                Airborne = true; AirTrick = false; _airTime = 0; _jumpCooldown = 1.2f;
                VerticalVelocity = Speed < 8 ? 0 : 5.5f; Drifting = false; DriftCharge = 0; JumpCount++;
                if (IsPlayer) race.Toast("SALT DEL PONT!  ·  SHIFT PER FER UN TRUC", .9f);
                break;
            }
        if (!Airborne && _jumpCooldown <= 0 && advance > .000001f && advance < .2f)
        {
            foreach (var j in SnowTrack.Jumps)
            {
                if (Mathf.PosMod(j.Lip - previousAngle, Mathf.Tau) > advance) continue;
                if (Speed < 8) break;
                float lane = (Position - SnowTrack.Point(TrackAngle)).Dot(SnowTrack.Side(TrackAngle));
                Position = new(Position.X, Mathf.Max(Position.Y, SnowTrack.Surface(j.Lip - .0001f, lane).Y), Position.Z);
                Airborne = true; AirTrick = false; _airTime = 0; _jumpCooldown = 1.7f;
                VerticalVelocity = j.Impulse; Drifting = false; DriftCharge = 0; JumpCount++;
                if (IsPlayer) race.Toast("SALT!  ·  SHIFT PER FER UN TRUC", .8f);
                break;
            }
        }
        if (!Airborne && ground < Position.Y - .7f) { Airborne = true; VerticalVelocity = 0; _airTime = 0; }
        if (Airborne)
        {
            _airTime += dt;
            if (!AirTrick && _airTime > .12f && Stun <= 0 && (!HumanControlled || (RemoteHuman?RemoteInput.Drift:DriveInput.Keyboard().Drift)))
            { AirTrick = true; if (IsPlayer) race.Toast("TRUC!  ·  IMPULS EN ATERRAR", .8f); }
            VerticalVelocity -= 22 * dt;
            Position += Vector3.Up * VerticalVelocity * dt;
            if (Position.Y <= ground && VerticalVelocity < 0)
            {
                Position = new(Position.X, ground, Position.Z); Airborne = false; VerticalVelocity = 0; LandingCount++; _landingBounce = .25f;
                if (AirTrick && Stun <= 0) { Boost = Mathf.Max(Boost, .9f); if (IsPlayer) race.Toast("BON ATERRATGE! +IMPULS", .8f); }
                AirTrick = false;
            }
        }
        else Position = new(Position.X, ground, Position.Z);
    }

    // Carril respecte a l'illa central (−1 esquerra, 1 dreta) i camins que ha fet a cada bifurcació.
    public int LaneSide = 1;
    public int BranchesTaken;
    public bool Hit()
    {
        if (Invulnerability > 0 || FinishTime >= 0) return false;
        // Com un closca al Mario Kart 8: el trineu salta i fa un trompo, i frena ràpid però no en sec.
        Invulnerability = 2.7f; Stun = 1.1f; Speed *= .4f; _motion = Forward * Speed; _bumpVelocity = Vector3.Zero;
        Boost = CookieTime = 0; DriftCharge = 0; Drifting = false; return true;
    }
    // Xoc amb un obstacle: rebota enrere i cap a fora, fa un trompo i en menys d'un segon tornes a accelerar.
    public void ObstacleHit(Vector3 obstacle)
    {
        float speed = Mathf.Max(Speed, PlanarVelocity.Length());
        var away = Position - obstacle; away.Y = 0;
        away = away.LengthSquared() > .01f ? away.Normalized() : -Forward;
        var push = away * .7f - Forward * .7f; push.Y = 0;
        push = (push.LengthSquared() > .001f ? push.Normalized() : -Forward) * Mathf.Clamp(speed * .42f, 3.5f, 11);
        Stun = Mathf.Max(Stun, .8f); Boost = CookieTime = DriftCharge = 0; Drifting = false;
        Speed = speed * .12f; _motion = Forward * Speed; _bumpVelocity = push; _wobble = .35f;
    }
}

}
