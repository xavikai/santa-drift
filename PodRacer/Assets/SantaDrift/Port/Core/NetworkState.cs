// Migrated from Scripts/NetworkState.cs; Unity bridge in Port/.
using SantaDrift.Engine;
using System;
using System.Linq;
using JsonUtility = UnityEngine.JsonUtility;
using System.Text;
using System.IO;
using System.IO.Compression;

namespace SantaDrift {

[Serializable] public sealed class RoomPlayer
{
    public int Peer,Slot;public string Name="";public bool Ready;public int[] Style=Array.Empty<int>();
}
[Serializable] public sealed class RoomState
{
    public int Circuit,Round;public bool Racing;public RoomPlayer[] Players=Array.Empty<RoomPlayer>();
}
[Serializable] public sealed class RacerFrame
{
    public float[] P=Array.Empty<float>(),R=Array.Empty<float>(),Motion=Array.Empty<float>();
    public float Speed,Angle,Lane,Progress,Finish,Stun,Boost,Charge,Shield,Cookies,Immune,Vertical,AirTime,Lift;
    public float FlightEnergy;
    public int Cargo,Delivered,Laps,Gate,Tier,Jumps,Landings,Ability;
    public bool Drift,Air,Trick,Caganer,FlightExhausted;public string Surface="";
}
[Serializable] public sealed class ShotFrame
{
    public int Id,Sender;public float[] P=Array.Empty<float>(),D=Array.Empty<float>();public float Speed;public bool Snowball;
}
[Serializable] public sealed class CoalFrame
{
    public int Id,Owner;public float[] P=Array.Empty<float>();public float Age;
}
[Serializable] public sealed class PickupFrame
{
    public int Id,Amount;public float[] Ground=Array.Empty<float>(),Origin=Array.Empty<float>();public float Age;public bool Dropped;
}
[Serializable] public sealed class RaceFrame
{
    public int Round,Sequence,Hits;public float Elapsed,Countdown;public bool Started,Finished;
    public RacerFrame[] Racers=Array.Empty<RacerFrame>();public ShotFrame[] Shots=Array.Empty<ShotFrame>();
    public PickupFrame[] Pickups=Array.Empty<PickupFrame>();public float[] Boxes=Array.Empty<float>();
    public float[] Tions=Array.Empty<float>();public CoalFrame[] Coal=Array.Empty<CoalFrame>();
}
public static class Wire {
  public static string Encode<T>(T value)=>JsonUtility.ToJson(value);
  public static T Decode<T>(string json,int limit=65536) where T:class {if(string.IsNullOrEmpty(json)||json.Length>limit)return null;try{return JsonUtility.FromJson<T>(json);}catch(ArgumentException){return null;}}
  public static float[] Pack(Vector3 p)=>new[]{p.X,p.Y,p.Z};public static Vector3 Unpack(float[] p)=>p is {Length:3}?new(p[0],p[1],p[2]):Vector3.Zero;
}

public partial class Sleigh
{
    private Vector3 _replicaTarget;
    private Vector3 _replicaRotation, _replicaVelocity;
    private float _replicaAge, _replicaTime, _replicaTurn;
    private bool _receivedReplica;
    public RacerFrame Capture()=>new() {
        P=Wire.Pack(Position),R=Wire.Pack(Rotation),Motion=Wire.Pack(_motion),Speed=Speed,Angle=TrackAngle,Lane=Lane,Progress=Progress,
        Finish=FinishTime,Stun=Stun,Boost=Boost,Charge=DriftCharge,Shield=ShieldTime,Cookies=CookieTime,Immune=Invulnerability,
        Vertical=VerticalVelocity,AirTime=_airTime,Cargo=Cargo,Delivered=DeliveredGifts,Laps=CompletedLaps,Gate=NextGate,Tier=BoostTier,
        Jumps=JumpCount,Landings=LandingCount,Ability=(int)Ability,Drift=Drifting,Air=Airborne,Trick=AirTrick,Caganer=FoundCaganer,Surface=SurfaceName,Lift=Lift,
        FlightEnergy=FlightEnergy,FlightExhausted=FlightExhausted };
    public void RestoreReplica(RacerFrame frame, float snapshotTime = 0)
    {
        var target=Wire.Unpack(frame.P);var rotation=Wire.Unpack(frame.R);
        bool snap=!_receivedReplica||Position.DistanceTo(target)>12;
        float interval=snapshotTime-_replicaTime;
        _replicaVelocity=Vector3.Zero;_replicaTurn=0;
        if(!snap&&interval>.001f&&interval<=.25f)
        {
            _replicaVelocity=(target-_replicaTarget)/interval;
            _replicaTurn=Mathf.Clamp(Mathf.AngleDifference(_replicaRotation.Y,rotation.Y)/interval,-6,6);
        }
        _replicaTarget=target;_replicaRotation=rotation;_replicaTime=snapshotTime;_replicaAge=0;
        if(snap){Position=target;Rotation=rotation;_heading=rotation.Y;}
        _receivedReplica=true;_motion=Wire.Unpack(frame.Motion);
        Speed=frame.Speed;TrackAngle=frame.Angle;Lane=frame.Lane;Progress=frame.Progress;FinishTime=frame.Finish;
        Stun=frame.Stun;Boost=frame.Boost;DriftCharge=frame.Charge;ShieldTime=frame.Shield;CookieTime=frame.Cookies;
        Invulnerability=frame.Immune;VerticalVelocity=frame.Vertical;_airTime=frame.AirTime;Cargo=frame.Cargo;DeliveredGifts=frame.Delivered;
        CompletedLaps=frame.Laps;NextGate=frame.Gate;BoostTier=frame.Tier;JumpCount=frame.Jumps;LandingCount=frame.Landings;
        Ability=(HolidayAbility)frame.Ability;Drifting=frame.Drift;Airborne=frame.Air;AirTrick=frame.Trick;FoundCaganer=frame.Caganer;SurfaceName=frame.Surface;Lift=frame.Lift;_replicaLift=true;
        FlightExhausted = frame.FlightExhausted;
        // Els amfitrions anteriors no envien aquest camp; un dipòsit buit sempre porta l'avís d'esgotament.
        FlightEnergy = frame.FlightEnergy == 0 && !FlightExhausted ? 1 : Mathf.Clamp(frame.FlightEnergy, 0, 1);
        UpdateCargo();
    }
    public void TickReplica(float dt,float elapsed)
    {
        if(!_receivedReplica)return;
        _replicaAge+=Mathf.Max(0,dt);
        // Avança entre paquets, però deixa d'extrapolar si la connexió s'atura.
        float ahead=Mathf.Min(_replicaAge,.1f),blend=1-Mathf.Exp(-22*Mathf.Max(0,dt));
        Position=Position.Lerp(_replicaTarget+_replicaVelocity*ahead,blend);
        var rotation=Rotation;
        var renderedRotation=new Vector3(Mathf.LerpAngle(rotation.X,_replicaRotation.X,blend),
            Mathf.LerpAngle(rotation.Y,_replicaRotation.Y+_replicaTurn*ahead,blend),
            Mathf.LerpAngle(rotation.Z,_replicaRotation.Z,blend));
        _heading=renderedRotation.Y;
        AnimateModel(dt,elapsed);
        Rotation=renderedRotation;
    }
    public void ResetReplica(){_receivedReplica=false;_replicaLift=false;_replicaAge=_replicaTime=_replicaTurn=0;_replicaVelocity=Vector3.Zero;}
}

public partial class Race
{
    private int _nextEntityId;
    public RaceFrame CaptureFrame(int round,int sequence)=>new() {
        Round=round,Sequence=sequence,Elapsed=Elapsed,Countdown=Countdown,Started=Started,Finished=Finished,Hits=Hits,
        Racers=Racers.Select(s=>s.Capture()).ToArray(),
        Shots=_gifts.Select(s=>new ShotFrame {Id=s.NetworkId,Sender=Racers.IndexOf(s.Sender),P=Wire.Pack(s.Position),D=Wire.Pack(s.Direction),Speed=s.TravelSpeed,Snowball=s.IsSnowball}).ToArray(),
        Pickups=Pickups.Select(p=>new PickupFrame {Id=p.NetworkId,Ground=Wire.Pack(p.GroundPosition),Origin=Wire.Pack(p.SpawnOrigin),Age=p.Age,Amount=p.Amount,Dropped=p.Dropped}).ToArray(),
        Boxes=MysteryBoxes.Select(b=>b.Cooldown).ToArray(),Tions=Tions.Select(t=>t.Sleep).ToArray(),
        Coal=_coal.Select(c=>new CoalFrame {Id=c.NetworkId,Owner=Racers.IndexOf(c.Owner),P=Wire.Pack(c.Position),Age=c.Age}).ToArray() };
    public void ApplyFrame(RaceFrame frame)
    {
        if(frame.Racers.Length!=Racers.Count||frame.Boxes.Length!=MysteryBoxes.Count)return;
        Elapsed=frame.Elapsed;Countdown=frame.Countdown;Started=frame.Started;Finished=frame.Finished;Hits=frame.Hits;
        for(int i=0;i<Racers.Count;i++)Racers[i].RestoreReplica(frame.Racers[i],frame.Elapsed);
        var shots=frame.Shots.ToDictionary(s=>s.Id);
        for(int i=_gifts.Count-1;i>=0;i--)if(!shots.ContainsKey(_gifts[i].NetworkId)){_gifts[i].QueueFree();_gifts.RemoveAt(i);}
        foreach(var state in frame.Shots)
        {
            var shot=_gifts.FirstOrDefault(s=>s.NetworkId==state.Id);
            if(shot==null)
            {
                if(state.Sender<0||state.Sender>=Racers.Count)continue;
                shot=new Gift {NetworkId=state.Id,Sender=Racers[state.Sender],IsSnowball=state.Snowball};AddChild(shot);_gifts.Add(shot);
            }
            shot.Position=Wire.Unpack(state.P);shot.Direction=Wire.Unpack(state.D);shot.TravelSpeed=state.Speed;
        }
        var pickups=frame.Pickups.ToDictionary(p=>p.Id);
        for(int i=Pickups.Count-1;i>=0;i--)if(!pickups.ContainsKey(Pickups[i].NetworkId)){Pickups[i].QueueFree();Pickups.RemoveAt(i);}
        foreach(var state in frame.Pickups)
        {
            var pickup=Pickups.FirstOrDefault(p=>p.NetworkId==state.Id);
            if(pickup==null)
            {
                pickup=SpawnPickup(Wire.Unpack(state.Ground),state.Dropped,state.Amount,Wire.Unpack(state.Origin));pickup.NetworkId=state.Id;
            }
            pickup.Age=state.Age;
        }
        for(int i=0;i<MysteryBoxes.Count;i++)MysteryBoxes[i].SetNetworkCooldown(frame.Boxes[i]);
        if(frame.Tions.Length==Tions.Count)for(int i=0;i<Tions.Count;i++)Tions[i].SetNetworkSleep(frame.Tions[i]);
        var coal=frame.Coal.ToDictionary(c=>c.Id);
        for(int i=_coal.Count-1;i>=0;i--)if(!coal.ContainsKey(_coal[i].NetworkId)){_coal[i].QueueFree();_coal.RemoveAt(i);}
        foreach(var state in frame.Coal)
        {
            var trap=_coal.FirstOrDefault(c=>c.NetworkId==state.Id);
            if(trap==null)
            {
                trap=new CoalTrap {NetworkId=state.Id,Owner=state.Owner>=0&&state.Owner<Racers.Count?Racers[state.Owner]:null,Position=Wire.Unpack(state.P)};
                AddChild(trap);_coal.Add(trap);
            }
            trap.Age=state.Age;
        }
    }
    private void TickReplicaWorld(float dt)
    {
        foreach(var shot in _gifts)shot.TickReplica(dt);
        foreach(var pickup in Pickups)pickup.Tick(dt,this,false);
        foreach(var box in MysteryBoxes)box.Tick(dt,this,false);
        foreach(var tio in Tions)tio.Tick(dt,this,false);
        foreach(var trap in _coal)trap.Tick(dt,this,false);
        foreach(var feature in Features)feature.Animate(Elapsed);
    }

    // Moviment i càmera dels convidats al ritme de cada imatge, independent de la física.
    public void RenderReplicas(float dt)
    {
        if(!Online.IsClient||!Online.InMatch||Paused)return;
        foreach(var racer in Racers)racer.TickReplica(dt,Elapsed);
        UpdateRaceView(dt);
    }
}

}
