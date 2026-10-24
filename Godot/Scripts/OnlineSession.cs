using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SantaDrift;

// The host simulates every vehicle and all combat; clients send controls only.
public partial class OnlineSession : Node
{
    public Race Race;
    public const int DefaultPort=24565,Protocol=3;
    public bool Active=>_peer!=null;
    public bool IsHost {get;private set;}
    public bool IsClient=>Active&&!IsHost;
    public bool Connecting {get;private set;}
    public bool InMatch {get;private set;}
    public int Circuit {get;private set;}
    public int Round {get;private set;}
    public int LocalSlot {get;private set;}
    public int ReceivedFrames {get;private set;}
    public int AcceptedInputs {get;private set;}
    public string Status="",Address="127.0.0.1",LocalName="Noel";
    public string HostAddresses="127.0.0.1";
    public int Port=DefaultPort;
    public readonly List<RoomPlayer> Players=new();
    public bool CanStart=>Active&&IsHost&&!InMatch&&Players.Count>=2&&Players.All(p=>p.Ready);
    private ENetMultiplayerPeer _peer;
    private float _clock,_connectingAt,_sendAt,_snapshotAt,_preparingAt;
    private int _sequence,_lastSequence=-1,_inputSequence;
    private bool _preparing,_sentFinal;
    private int _assemblingSequence=-1;
    private byte[][] _parts=Array.Empty<byte[]>();
    private int[] _pendingStyle;
    private float _styleRetryAt;
    public bool StylePending=>_pendingStyle!=null;
    private readonly HashSet<int> _loaded=new();
    private readonly Dictionary<int,float> _lastInput=new(),_lastRegistration=new(),_lastAction=new();
    private readonly Dictionary<int,int> _inputSequences=new();
    public override void _Ready()
    {
        Multiplayer.ConnectedToServer+=Connected;
        Multiplayer.ConnectionFailed+=ConnectionFailed;
        Multiplayer.ServerDisconnected+=ServerLost;
        Multiplayer.PeerDisconnected+=PeerLeft;
    }
    public static bool ValidStyle(int[] style)=>style!=null&&style.Length==6&&style.Select((v,i)=>v>=0&&v<GarageConfig.Options[i].Length).All(v=>v);
    private static string CleanName(string name)
    {
        string clean=new string((name??"").Where(c=>!char.IsControl(c)&&c!='\n'&&c!='\r').Take(20).ToArray()).Trim();
        return clean.Length==0?"Noel":clean;
    }
    public Error Host(string name,int port)
    {
        if(Active||port<1024||port>65535)return Error.InvalidParameter;
        var peer=new ENetMultiplayerPeer();var error=peer.CreateServer(port,Race.MaxRacers-1,3);
        if(error!=Error.Ok){peer.Dispose();Status="No es pot crear la sala. Prova un altre port.";return error;}
        _peer=peer;IsHost=true;Port=port;LocalName=CleanName(name);Multiplayer.MultiplayerPeer=peer;
        HostAddresses=string.Join(" / ",IP.GetLocalAddresses().Where(a=>a.Contains('.')&&!a.StartsWith("127.")&&!a.StartsWith("169.254.")).Take(2));
        if(HostAddresses.Length==0)HostAddresses="127.0.0.1";
        Circuit=GD.RandRange(0,SnowTrack.CircuitNames.Length-1);Round=0;
        Players.Add(new RoomPlayer {Peer=1,Slot=0,Name=LocalName,Style=Race.Appearance.Values.ToArray()});
        Race.ModeScreen=false;Race.RoomOpen=true;Race.ChangeCircuit(Circuit);Race.Reset();ApplyRoster();
        Status="Comparteix la teva IP i el port de la sala.";BroadcastLobby();return Error.Ok;
    }
    public Error Join(string address,string name,int port)
    {
        if(Active||port<1024||port>65535||string.IsNullOrWhiteSpace(address)||address.Length>253)return Error.InvalidParameter;
        var peer=new ENetMultiplayerPeer();var error=peer.CreateClient(address.Trim(),port,3);
        if(error!=Error.Ok){peer.Dispose();Status="No es pot iniciar la connexió.";return error;}
        _peer=peer;IsHost=false;Address=address.Trim();Port=port;LocalName=CleanName(name);
        Multiplayer.MultiplayerPeer=peer;Connecting=true;_connectingAt=_clock;
        Race.ModeScreen=false;Race.RoomOpen=true;Status="Connectant amb la sala…";return Error.Ok;
    }
    private void Connected()
    {
        if(!IsClient)return;
        Connecting=false;Status="Entrant a la sala…";
        RpcId(1,MethodName.Register,Protocol,LocalName,Race.Appearance.Values.ToArray());
    }
    private void ConnectionFailed()=>Leave("No s'ha pogut entrar: comprova IP, port i disponibilitat de la sala.");
    private void ServerLost()=>Leave("S'ha perdut la connexió amb l'amfitrió.");
    public void Leave(string status="Has sortit de la sala.")
    {
        Close();Race.RestoreLocalPlayers();Race.Reset();Race.ModeScreen=true;Race.RoomOpen=false;Race.OnlineMenuOpen=false;Status=status;
    }
    private void Close()
    {
        if(_peer!=null){Multiplayer.MultiplayerPeer=new OfflineMultiplayerPeer();_peer.Close();_peer.Dispose();_peer=null;}
        Players.Clear();_loaded.Clear();_lastInput.Clear();_lastRegistration.Clear();_lastAction.Clear();_lastRecovery.Clear();_inputSequences.Clear();
        IsHost=Connecting=InMatch=_preparing=_sentFinal=false;LocalSlot=0;Round=0;_lastSequence=_assemblingSequence=-1;_parts=Array.Empty<byte[]>();_pendingStyle=null;
    }
    public override void _ExitTree()
    {
        Multiplayer.ConnectedToServer-=Connected;Multiplayer.ConnectionFailed-=ConnectionFailed;
        Multiplayer.ServerDisconnected-=ServerLost;Multiplayer.PeerDisconnected-=PeerLeft;Close();
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Register(int protocol,string name,int[] style)
    {
        int sender=Multiplayer.GetRemoteSenderId();
        if(!IsHost||!Multiplayer.GetPeers().Contains(sender))return;
        if(protocol!=Protocol||!ValidStyle(style)){_peer.DisconnectPeer(sender);return;}
        if(InMatch)return;
        if(_lastRegistration.TryGetValue(sender,out float at)&&_clock-at<.2f)return;
        _lastRegistration[sender]=_clock;
        var player=Players.FirstOrDefault(p=>p.Peer==sender);
        if(player==null)
        {
            if(Players.Count>=Race.MaxRacers){_peer.DisconnectPeer(sender);return;}
            int slot=Enumerable.Range(0,Race.MaxRacers).First(i=>Players.All(p=>p.Slot!=i));
            player=new RoomPlayer {Peer=sender,Slot=slot};Players.Add(player);
        }
        player.Name=CleanName(name);player.Style=style.ToArray();player.Ready=false;
        Status="Espera que tothom estigui preparat.";BroadcastLobby();
    }
    public void UpdateLocalStyle()
    {
        if(!Active||InMatch)return;
        if(IsHost)
        {
            var player=Players.First(p=>p.Peer==1);player.Style=Race.Appearance.Values.ToArray();player.Ready=false;BroadcastLobby();
        }
        else if(!Connecting)
        {
            RpcId(1,MethodName.ReadyRequest,false);
            _pendingStyle=Race.Appearance.Values.ToArray();_styleRetryAt=_clock+.25f;
            RpcId(1,MethodName.Register,Protocol,LocalName,_pendingStyle);
        }
    }
    public void ToggleReady()
    {
        if(!Active||Connecting||InMatch||StylePending)return;
        var local=Players.FirstOrDefault(p=>p.Slot==LocalSlot);if(local==null)return;
        if(IsHost)SetReady(1,!local.Ready);else RpcId(1,MethodName.ReadyRequest,!local.Ready);
    }
    private void SetReady(int sender,bool ready)
    {
        var player=Players.FirstOrDefault(p=>p.Peer==sender);if(player==null)return;
        player.Ready=ready;BroadcastLobby();
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReadyRequest(bool ready){if(IsHost&&!InMatch)SetReady(Multiplayer.GetRemoteSenderId(),ready);}
    private RoomState Room()=>new(){Circuit=Circuit,Round=Round,Racing=InMatch,Players=Players.OrderBy(p=>p.Slot).ToArray()};
    private void BroadcastLobby()
    {
        ApplyRoster();if(Multiplayer.GetPeers().Length>0)Rpc(MethodName.ReceiveLobby,Wire.Encode(Room()));
    }
    [Rpc(TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveLobby(string json)
    {
        if(!IsClient)return;var room=Wire.Decode<RoomState>(json,4096);
        if(room==null||room.Circuit<0||room.Circuit>=3||room.Players.Length>Race.MaxRacers||room.Players.Any(p=>!ValidStyle(p.Style)||p.Slot<0||p.Slot>=Race.MaxRacers))return;
        bool returning=InMatch&&!room.Racing,entering=Players.Count==0;
        Circuit=room.Circuit;Round=room.Round;Players.Clear();Players.AddRange(room.Players);ApplyRoster();
        if(!room.Racing)
        {
            InMatch=false;Race.ChangeCircuit(Circuit);
            if(returning)Race.Reset();
            Race.ModeScreen=false;if(returning||entering)Race.RoomOpen=true;Race.OnlineMenuOpen=false;
        }
        Connecting=false;Status="Espera que tothom estigui preparat.";
    }
    private void ApplyRoster()
    {
        int id=IsHost?1:Multiplayer.GetUniqueId();
        LocalSlot=Players.FirstOrDefault(p=>p.Peer==id)?.Slot??0;
        for(int i=0;i<Race.Racers.Count;i++)
        {
            var sled=Race.Racers[i];var player=Players.FirstOrDefault(p=>p.Slot==i);
            sled.IsPlayer=i==LocalSlot;sled.RemoteHuman=player!=null&&!sled.IsPlayer;
            if(player!=null)
            {
                var config=new GarageConfig();Array.Copy(player.Style,config.Values,6);
                if(sled.CharacterIndex!=player.Style[0]||sled.Paint!=GarageConfig.Paints[player.Style[1]]||sled.StyleIndex!=player.Style[2]||sled.TrimIndex!=player.Style[3]||sled.DecorationIndex!=player.Style[4]||sled.UsesDogs!=(player.Style[5]==1))config.Apply(sled);
                sled.DriverName=player.Name;
            }
            else {sled.DriverName=$"Bot {i+1}";sled.RemoteInput=DriveInput.Stopped;}
            sled.RefreshName();
        }
        Race.Player=Race.Racers[LocalSlot];
    }
    public void StartRoomRace()
    {
        if(!CanStart)return;
        Round++;_sequence=0;_sentFinal=false;_loaded.Clear();_loaded.Add(1);
        InMatch=_preparing=true;_preparingAt=_clock;_peer.RefuseNewConnections=true;
        Race.ChangeCircuit(Circuit);Race.Reset();ApplyRoster();Race.RoomOpen=false;
        Rpc(MethodName.PrepareRound,Wire.Encode(Room()));Status="Preparant la cursa…";
    }
    [Rpc(TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PrepareRound(string json)
    {
        if(!IsClient)return;var room=Wire.Decode<RoomState>(json,4096);
        if(room==null||room.Circuit<0||room.Circuit>=3||room.Players.Any(p=>!ValidStyle(p.Style)))return;
        Circuit=room.Circuit;Round=room.Round;InMatch=true;_lastSequence=_assemblingSequence=-1;_parts=Array.Empty<byte[]>();
        Players.Clear();Players.AddRange(room.Players);
        Race.ChangeCircuit(Circuit);Race.Reset();ApplyRoster();Race.RoomOpen=false;Race.Start();
        RpcId(1,MethodName.LoadedRound,Round);
    }
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void LoadedRound(int round)
    {
        int sender=Multiplayer.GetRemoteSenderId();if(IsHost&&_preparing&&round==Round&&Players.Any(p=>p.Peer==sender))_loaded.Add(sender);
    }
    public void ReturnToRoom()
    {
        if(!IsHost||!Race.Finished)return;
        InMatch=_preparing=false;_peer.RefuseNewConnections=false;
        foreach(var player in Players)player.Ready=false;
        Circuit=GD.RandRange(0,2);Race.ChangeCircuit(Circuit);Race.Reset();Race.RoomOpen=true;Race.OnlineMenuOpen=false;
        BroadcastLobby();
    }
    private void PeerLeft(long peer)
    {
        if(!IsHost)return;
        Players.RemoveAll(p=>p.Peer==(int)peer);_lastInput.Remove((int)peer);_inputSequences.Remove((int)peer);
        BroadcastLobby();Race.Toast("UN JUGADOR HA SORTIT · EL BOT CONTINUA",2);
    }
    public void SendAction(int action)
    {
        if(!InMatch||Race.OnlineMenuOpen)return;
        if(IsHost)ApplyAction(1,action);else RpcId(1,MethodName.ActionRequest,action,Round);
    }
    private void ApplyAction(int sender,int action)
    {
        if(!InMatch||!Race.Started||Race.Countdown>0||Race.Finished)return;
        var player=Players.FirstOrDefault(p=>p.Peer==sender);if(player==null)return;
        var sled=Race.Racers[player.Slot];if(sled.FinishTime>=0||sled.Stun>0)return;
        if(_lastAction.TryGetValue(sender,out float last)&&_clock-last<.1f)return;
        _lastAction[sender]=_clock;
        if(action==1)Race.ThrowGift(sled);if(action==2)Race.UseAbility(sled);
        if(action==3&&(!_lastRecovery.TryGetValue(sender,out float recovery)||_clock-recovery>1))
        {sled.Reposition(SnowTrack.Nearest(sled.Position),0);_lastRecovery[sender]=_clock;}
    }
    private readonly Dictionary<int,float> _lastRecovery=new();
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ActionRequest(int action,int round){if(IsHost&&round==Round)ApplyAction(Multiplayer.GetRemoteSenderId(),action);}
    [Rpc(MultiplayerApi.RpcMode.AnyPeer,TransferMode=MultiplayerPeer.TransferModeEnum.UnreliableOrdered,TransferChannel=1)]
    private void DriverInput(int round,int sequence,float steer,bool throttle,bool brake,bool drift)
    {
        if(!IsHost||!InMatch||round!=Round||!float.IsFinite(steer)||Mathf.Abs(steer)>1)return;
        int sender=Multiplayer.GetRemoteSenderId();var player=Players.FirstOrDefault(p=>p.Peer==sender);
        if(player==null||(_inputSequences.TryGetValue(sender,out int previous)&&sequence<=previous))return;
        _inputSequences[sender]=sequence;_lastInput[sender]=_clock;AcceptedInputs++;
        Race.Racers[player.Slot].RemoteInput=new(steer,throttle,brake,drift);
    }
    [Rpc(TransferMode=MultiplayerPeer.TransferModeEnum.UnreliableOrdered,TransferChannel=2)]
    private void ReceiveFrame(int round,int sequence,int index,int count,byte[] payload)
    {
        if(!IsClient||!InMatch||round!=Round||sequence<=_lastSequence||sequence<_assemblingSequence||count<1||count>32||index<0||index>=count||payload.Length>1000)return;
        if(sequence!=_assemblingSequence){_assemblingSequence=sequence;_parts=new byte[count][];}
        if(_parts.Length!=count)return;
        _parts[index]=payload;
        if(_parts.All(p=>p!=null))AcceptFrame(Wire.Decompress(_parts.SelectMany(p=>p).ToArray()));
    }
    [Rpc(TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveFinal(string json)=>AcceptFrame(json);
    private void AcceptFrame(string json)
    {
        if(!IsClient||!InMatch)return;var frame=Wire.Decode<RaceFrame>(json);
        if(frame==null||frame.Round!=Round||frame.Sequence<=_lastSequence)return;
        _lastSequence=frame.Sequence;ReceivedFrames++;Race.ApplyFrame(frame);
    }
    public void Notify(int slot,string text,float seconds)
    {
        if(!IsHost)return;var owner=Players.FirstOrDefault(p=>p.Slot==slot);
        if(owner!=null&&owner.Peer!=1)RpcId(owner.Peer,MethodName.DriverNotice,text,seconds);
    }
    [Rpc(TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DriverNotice(string text,float seconds){if(IsClient)Race.Toast(text,seconds);}
    public void Tick(float dt)
    {
        _clock+=dt;if(!Active)return;
        if(IsClient&&_pendingStyle!=null&&!InMatch)
        {
            var local=Players.FirstOrDefault(p=>p.Slot==LocalSlot);
            if(local!=null&&local.Style.SequenceEqual(_pendingStyle))_pendingStyle=null;
            else if(_clock>=_styleRetryAt){_styleRetryAt=_clock+.25f;RpcId(1,MethodName.Register,Protocol,LocalName,_pendingStyle);}
        }
        if(Connecting&&_clock-_connectingAt>8){ConnectionFailed();return;}
        if(IsHost&&_preparing)
        {
            if(Players.All(p=>_loaded.Contains(p.Peer))){_preparing=false;Race.Start();}
            else if(_clock-_preparingAt>12)
            {
                InMatch=_preparing=false;_peer.RefuseNewConnections=false;Race.RoomOpen=true;Status="Un jugador no ha carregat. Torna-ho a provar.";BroadcastLobby();
            }
        }
        if(!InMatch)return;
        if(IsHost)
        {
            foreach(var player in Players.Where(p=>p.Peer!=1))
                if(!_lastInput.TryGetValue(player.Peer,out float at)||_clock-at>.5f)Race.Racers[player.Slot].RemoteInput=DriveInput.Stopped;
            if(_clock>=_snapshotAt&&!_preparing)
            {
                _snapshotAt=_clock+.05f;string frame=Wire.Encode(Race.CaptureFrame(Round,++_sequence));
                byte[] compressed=Wire.Compress(frame);int count=(compressed.Length+999)/1000;
                for(int i=0;i<count;i++)Rpc(MethodName.ReceiveFrame,Round,_sequence,i,count,compressed.Skip(i*1000).Take(1000).ToArray());
                if(Race.Finished&&!_sentFinal){Rpc(MethodName.ReceiveFinal,frame);_sentFinal=true;}
            }
        }
        else if(_clock>=_sendAt)
        {
            _sendAt=_clock+1f/30;
            var input=Race.OnlineMenuOpen?DriveInput.Stopped:Race.NetworkTestInput??DriveInput.Keyboard();
            RpcId(1,MethodName.DriverInput,Round,++_inputSequence,input.Steer,input.Throttle,input.Brake,input.Drift);
        }
    }
}
