using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.InteropServices;
using SantaDrift.Engine;
using U=UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
#endif
namespace SantaDrift {
[Serializable] public sealed class NetPacket {public string op="",code="",name="",data="",message="";public int peer,slot,circuit,round,seq,action,characters;public int[] style;public RoomPlayer[] players;public bool ready,throttle,brake,drift,manual;public float steer,climb,level=-1;}
public sealed class OnlineSession:Node {
 public Race Race;public bool Active{get;private set;}public bool IsHost{get;private set;}public bool IsClient=>Active&&!IsHost;public bool InMatch{get;private set;}public bool Connecting{get;private set;}public bool CanStart=>IsHost&&!InMatch&&Players.Count>=2&&Players.All(p=>p.Ready);
 public string Status="Crea una sala o entra amb un codi.",Code="",Endpoint="",LocalName="Noel";public int LocalSlot,Round,Circuit,ReceivedFrames;public readonly List<RoomPlayer> Players=new();public readonly ConcurrentQueue<string> Inbox=new();
 float clock,lastFrame,lastInput,connectingAt,lastHeartbeat;int peer,sequence,lastSequence=-1,roomCharacterCount=GarageConfig.LegacyCharacterCount;string connectOp,requestedCode;readonly Dictionary<int,float> lastControls=new();
#if UNITY_WEBGL && !UNITY_EDITOR
 [DllImport("__Internal")]static extern void SantaDriftConnect(string url,string receiver);
 [DllImport("__Internal")]static extern void SantaDriftSend(string json);
 [DllImport("__Internal")]static extern void SantaDriftDisconnect();
#else
 ClientWebSocket socket;CancellationTokenSource cancellation;
#endif
 public void Connect(string endpoint,string code,bool create,string name="Noel"){
  if(Active||Connecting)return;if(!Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)||(uri.Scheme!="ws"&&uri.Scheme!="wss")){Status="Indica un servidor ws:// o wss:// vàlid.";return;}
  if(U.Application.absoluteURL.StartsWith("https:")&&uri.Scheme!="wss"){Status="Des de la versió HTTPS cal un servidor wss://.";return;}
  requestedCode=create?Guid.NewGuid().ToString("N").Substring(0,6).ToUpperInvariant():code.Trim().ToUpperInvariant();
  endpoint=endpoint.TrimEnd('/')+"/room/"+requestedCode;uri=new Uri(endpoint);
  Endpoint=endpoint;LocalName=string.IsNullOrWhiteSpace(name)?"Noel":name.Trim().Substring(0,Math.Min(name.Trim().Length,20));connectOp=create?"create":"join";Connecting=true;connectingAt=clock;Status="Connectant amb el servidor…";
#if UNITY_WEBGL && !UNITY_EDITOR
  SantaDriftConnect(endpoint,"Santa Drift Network");
#else
  cancellation=new CancellationTokenSource();socket=new ClientWebSocket();_ = ConnectNative(uri,cancellation.Token);
#endif
 }
#if !UNITY_WEBGL || UNITY_EDITOR
 async Task ConnectNative(Uri uri,CancellationToken ct){try{await socket.ConnectAsync(uri,ct);Inbox.Enqueue("{\"op\":\"connected\"}");var buffer=new byte[131072];while(socket.State==WebSocketState.Open&&!ct.IsCancellationRequested){int count=0;WebSocketReceiveResult result;do{result=await socket.ReceiveAsync(new ArraySegment<byte>(buffer,count,buffer.Length-count),ct);count+=result.Count;if(count>=buffer.Length&&!result.EndOfMessage)throw new Exception("Network packet too large");}while(!result.EndOfMessage);if(result.MessageType==WebSocketMessageType.Close)break;Inbox.Enqueue(Encoding.UTF8.GetString(buffer,0,count));}Inbox.Enqueue("{\"op\":\"closed\"}");}catch(Exception){Inbox.Enqueue("{\"op\":\"closed\"}");}}
#endif
 void Send(NetPacket packet){string json=U.JsonUtility.ToJson(packet);
#if UNITY_WEBGL && !UNITY_EDITOR
  SantaDriftSend(json);
#else
  if(socket?.State==WebSocketState.Open){var bytes=Encoding.UTF8.GetBytes(json);_ = socket.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,cancellation.Token);}
#endif
 }
 public void Tick(float dt){clock+=dt;while(Inbox.TryDequeue(out var json)){try{Receive(U.JsonUtility.FromJson<NetPacket>(json));}catch(Exception e){U.Debug.LogWarning("Ignored invalid room packet: "+e.Message);}}
  if(Connecting&&clock-connectingAt>8){Leave();StayInRoom("El servidor no respon. Revisa la connexió i torna-ho a provar.");}
  if(Active&&clock-lastHeartbeat>3){lastHeartbeat=clock;Send(new NetPacket{op="ping"});}
  if(!InMatch)return;
  if(IsHost){foreach(var p in Players.Where(p=>p.Peer!=peer))if(lastControls.TryGetValue(p.Slot,out var last)&&clock-last>.6f)Race.Racers[p.Slot].RemoteInput=DriveInput.Stopped;
   if(clock-lastFrame>=.05f-.0001f){lastFrame=clock;Send(new NetPacket{op="frame",round=Round,seq=++sequence,data=Wire.Encode(Race.CaptureFrame(Round,sequence))});}}
  else if(clock-lastInput>=1f/30-.0001f){lastInput=clock;var c=Race.OnlineMenuOpen?DriveInput.Stopped:DriveInput.Keyboard();Send(new NetPacket{op="input",steer=c.Steer,throttle=c.Throttle,brake=c.Brake,drift=c.Drift,climb=c.Climb,manual=!c.AutoAltitude,level=c.Level});}
 }
 void Receive(NetPacket m){switch(m.op){
 case "connected":
  Send(new NetPacket{op=connectOp,code=requestedCode,name=LocalName,
   characters=Art.ConductorSlots.Length,style=Race.Appearance.OnlineStyle(GarageConfig.LegacyCharacterCount)});
  break;
 case "welcome":Connecting=false;Active=true;peer=m.peer;LocalSlot=m.slot;IsHost=peer==1;Code=m.code;Race.ModeScreen=false;Race.RoomOpen=true;Status="Sala "+Code+" · Comparteix el codi.";
  roomCharacterCount = Mathf.Clamp(m.characters, GarageConfig.LegacyCharacterCount, Art.ConductorSlots.Length);
  int selectedCharacter = Race.Appearance.Values[GarageConfig.CharacterField];
  if (selectedCharacter >= GarageConfig.LegacyCharacterCount && selectedCharacter < roomCharacterCount)
   UpdateLocalStyle();
  break;
 case "roster":Players.Clear();if(m.players!=null)Players.AddRange(m.players);if(Active&&!InMatch)ApplyRoster();break;
 case "prepare":Round=m.round;Circuit=m.circuit;lastSequence=-1;sequence=0;InMatch=false;Race.ChangeCircuit(Circuit);Race.Reset();ApplyRoster();Race.RoomOpen=true;Status="Preparant "+SnowTrack.CircuitName+"…";SantaDrift.UnityDemo.FullRaceBootstrap.Current?.BatchWorld();Send(new NetPacket{op="loaded"});break;
 case "start":InMatch=true;Race.RoomOpen=Race.ModeScreen=Race.OnlineMenuOpen=false;Race.Start();break;
 case "input":if(IsHost&&InMatch){var p=Players.FirstOrDefault(p=>p.Peer==m.peer);if(p!=null){Race.Racers[p.Slot].RemoteInput=new DriveInput(Mathf.Clamp(m.steer,-1,1),m.throttle,m.brake,m.drift,Mathf.Clamp(m.climb,-1,1),!m.manual,m.level<0?-1:Mathf.Clamp(m.level,0,1));lastControls[p.Slot]=clock;}}break;
 case "action":if(IsHost){var p=Players.FirstOrDefault(p=>p.Peer==m.peer);if(p!=null)Action(Race.Racers[p.Slot],m.action);}break;
 case "frame":if(IsClient&&InMatch&&m.round==Round&&m.seq>lastSequence){var frame=Wire.Decode<RaceFrame>(m.data,131072);if(frame!=null&&frame.Round==Round){lastSequence=m.seq;ReceivedFrames++;Race.ApplyFrame(frame);}}break;
 case "notice":Race.Toast(m.message,2);break;
 case "lobby":InMatch=false;Race.Reset();Race.RoomOpen=true;Race.ModeScreen=false;Status="Sala "+Code;ApplyRoster();break;
 case "left":var left=Race.Racers[m.slot];left.RemoteHuman=false;left.RemoteInput=DriveInput.Stopped;left.IsPlayer=m.slot==LocalSlot;break;
 case "error":Status=m.message;if(!Active)Connecting=false;break;
 case "closed":if(Active||Connecting){bool joining=Connecting&&!Active;Leave();if(joining)StayInRoom("No s'ha pogut connectar amb la sala. Revisa la connexió i torna-ho a provar.");else Status="S'ha tancat la connexió amb la sala.";}break;
 }}
 void ApplyRoster(){for(int i=0;i<Race.Racers.Count;i++){var s=Race.Racers[i];var p=Players.FirstOrDefault(p=>p.Slot==i);s.IsPlayer=i==LocalSlot;s.RemoteHuman=p!=null&&i!=LocalSlot;s.DriverName=p?.Name??Race.RacerNames[i];if(p!=null&&ValidStyle(p.Style)){var style=p.Style;s.CharacterIndex=s.IsPlayer?Race.Appearance.Values[GarageConfig.CharacterField]:style[GarageConfig.CharacterField];s.Paint=GarageConfig.Paints[style[1]];s.StyleIndex=style[2];s.TrimIndex=style[3];s.AnimalKind=RosterAnimal(s.IsPlayer,style);s.RebuildAppearance();}s.RefreshName();}Race.Player=Race.Racers[LocalSlot];}
 int RosterAnimal(bool isLocal, int[] style)
 {
  int localAnimal = Race.Appearance.Values[GarageConfig.AnimalField];
  return isLocal && GarageConfig.ExtraAnimal(localAnimal) != null ? localAnimal : style[GarageConfig.AnimalField];
 }
 // Si la connexió falla abans d'entrar, el jugador continua a la pantalla de la sala per tornar-ho a provar.
 void StayInRoom(string message){Race.ModeScreen=false;Race.RoomOpen=true;Status=message;}
 public static bool ValidStyle(int[] a)=>a!=null&&a.Length==6&&a.Select((v,i)=>v>=0&&v<GarageConfig.Options[i].Length).All(v=>v);
 public void Ready(bool ready)=>Send(new NetPacket{op="ready",ready=ready});public void StartRace(){if(CanStart)Send(new NetPacket{op="start"});}public void ReturnToRoom(){if(IsHost)Send(new NetPacket{op="lobby"});}
 public void UpdateLocalStyle()=>Send(new NetPacket{op="style",style=Race.Appearance.OnlineStyle(roomCharacterCount)});
 public void Notify(int slot,string text,float seconds)=>Send(new NetPacket{op="notice",slot=slot,message=text});
 public void SendAction(int action){if(IsHost)Action(Race.Player,action);else Send(new NetPacket{op="action",action=action});}
 void Action(Sleigh s,int action){if(!InMatch||!Race.Started||Race.Countdown>0||Race.Finished||s.FinishTime>=0||s.Stun>0)return;if(action==1)Race.ThrowGift(s);if(action==2)Race.UseAbility(s);if(action==3){float t=SnowTrack.Nearest(s.Position);s.Reposition(t,SnowTrack.DividerHalf(t)>.05f?SnowTrack.BranchCenter(s.LaneSide):0);}}
 public void Leave(){Active=Connecting=InMatch=IsHost=false;
#if UNITY_WEBGL && !UNITY_EDITOR
 SantaDriftDisconnect();
#else
 cancellation?.Cancel();socket?.Dispose();socket=null;
#endif
 Players.Clear();LocalSlot=0;Race.RestoreLocalPlayers();Race.RoomOpen=Race.OnlineMenuOpen=false;Race.ModeScreen=true;Race.Started=false;Race.Paused=false;}
 public override void _ExitTree(){
#if !UNITY_WEBGL || UNITY_EDITOR
 cancellation?.Cancel();socket?.Dispose();
#endif
 }
}
}
