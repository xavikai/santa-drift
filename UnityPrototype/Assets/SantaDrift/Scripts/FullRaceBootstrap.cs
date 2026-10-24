using System;
using System.Linq;
using UnityEngine;
using Game=SantaDrift;
namespace SantaDrift.UnityDemo {
public sealed class FullRaceBootstrap:MonoBehaviour {
 public WinterPalette Palette;public string RoomServer="";public Game.Race Race;public static FullRaceBootstrap Current;public static Material PaletteForParticles;GUIStyle title,text,button,small;bool styles;float qaClock;Texture2D map;string roomCode="",playerName="Noel";
 public void Initialize(bool testing=false){if(Race!=null)return;Current=this;gameObject.name="Santa Drift Network";PaletteForParticles=Palette?.Particle;Race=new Game.Race{Testing=testing};Race.Go.transform.SetParent(transform,false);Race.Enter();BatchWorld();}
 public void ReceiveNetwork(string json){Race?.Online.Inbox.Enqueue(json);}
 void Start(){Initialize();if(Application.absoluteURL.Contains("autoplay=1")){int circuit=0;foreach(var part in Application.absoluteURL.Split('&','?'))if(part.StartsWith("circuit="))int.TryParse(part.Substring(8),out circuit);Race.Autodrive=true;Race.ChooseLocal(Mathf.Clamp(circuit,0,2));BatchWorld();Race.BeginConfiguredRace();}}
 public void BatchWorld(){foreach(var node in Race.GetChildren())if(node is Game.SnowTrack&&!node.Go.name.EndsWith("· batched")){Godot.StaticWorldBatch.Combine(node);node.Go.name+=" · batched";}BuildMap();}
 void Update(){if(Race==null)return;if(!Race.RoomOpen)foreach(Godot.Key key in Enum.GetValues(typeof(Godot.Key)))if(Input.GetKeyDown(Godot.Input.Code(key)))Race._UnhandledInput(new Godot.InputEventKey{PhysicalKeycode=key});qaClock+=Time.unscaledDeltaTime;if(qaClock>.2f){qaClock=0;Publish();}}
 void FixedUpdate(){if(Race!=null)Race._PhysicsProcess(Time.fixedDeltaTime);}
 void LateUpdate(){if(Race!=null)Race.Process(Race.Paused?0:Time.deltaTime);}
 void OnDestroy(){Race?.QueueFree();}
 void BuildMap(){if(map)WinterArt.Kill(map);map=new Texture2D(180,180);var clear=new Color[180*180];for(int i=0;i<clear.Length;i++)clear[i]=new Color(.025f,.06f,.1f,.8f);map.SetPixels(clear);for(int i=0;i<720;i++){var p=Game.SnowTrack.Point(i*Godot.Mathf.Tau/720);int x=Mathf.Clamp((int)(90+p.X*.5f),2,177),y=Mathf.Clamp((int)(90+p.Z*.5f),2,177);for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)map.SetPixel(x+a,y+b,new Color(.7f,.87f,1));}map.Apply();}
 void InitStyles(){if(styles)return;styles=true;title=new GUIStyle(GUI.skin.label){fontSize=42,fontStyle=FontStyle.Bold,wordWrap=true};title.normal.textColor=new Color(1,.83f,.47f);text=new GUIStyle(GUI.skin.label){fontSize=20,wordWrap=true};small=new GUIStyle(text){fontSize=15};button=new GUIStyle(GUI.skin.button){fontSize=19,wordWrap=true,padding=new RectOffset(12,12,8,8)};}
 void Box(float x,float y,float w,float h){var old=GUI.color;GUI.color=new Color(.025f,.075f,.13f,.94f);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;}
 void Label(string s,float x,float y,float w,float h,GUIStyle style=null)=>GUI.Label(new Rect(x,y,w,h),s,style??text);
 bool Button(string s,float x,float y,float w,float h)=>GUI.Button(new Rect(x,y,w,h),s,button);
 void OnGUI(){if(Race==null)return;InitStyles();float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
 var r=Race;var p=r.Player;
 if(r.ModeScreen){Box(70,110,590,425);Label("SANTA\nDRIFT",100,135,510,130,title);Label("Tot el Nadal a la pista.\n8 trineus · 3 circuits · regals i habilitats",104,290,510,90);if(Button("CURSA LOCAL",104,410,235,66)){r.ChooseLocal(Game.SnowTrack.Circuit);BatchWorld();}if(Button("SALA ONLINE",355,410,235,66)){r.ModeScreen=false;r.RoomOpen=true;}Label("Curses locals i sales online · Unity / URP",104,491,515,26,small);return;}
 if(r.RoomOpen){DrawRoom();return;}
 if(r.GarageOpen){Box(40,40,600,650);Label("EL TEU EQUIP",65,60,550,60,title);if(r.Online.Active)Label("El circuit serà aleatori a la sala.",65,145,550,45);else for(int i=0;i<3;i++)if(Button(Game.SnowTrack.CircuitNames[i],65+i*180,135,172,50)){r.ChooseLocal(i);BatchWorld();}
 string[] labels={"PERSONATGE","COLOR","TRINEU","ACABAT","ADORN","ANIMALS"};for(int i=0;i<6;i++){int y=208+i*59;Label(labels[i],65,y+10,148,30,small);if(Button("<",220,y,40,45)){r.Appearance.Cycle(i,-1);r.Appearance.Apply(p);}Label(Game.GarageConfig.Options[i][r.Appearance.Values[i]],271,y+7,290,45);if(Button(">",575,y,40,45)){r.Appearance.Cycle(i,1);r.Appearance.Apply(p);}}
 if(Button(r.Online.Active?"CONFIRMA L'EQUIP · ENTER":"COMENÇA · ENTER",65,592,550,57))r.BeginConfiguredRace();if(Button("MENÚ",65,655,550,30)){if(r.Online.Active)r.RoomOpen=true;else r.ModeScreen=true;}return;}
 Box(20,18,1240,76);Label(Game.SnowTrack.CircuitName,38,32,320,44);Label($"VOLTA {Mathf.Min(p.CompletedLaps+1,3)}/3",376,32,205,44);Label($"{r.Elapsed:0.00} s",600,32,190,44);Label($"{p.Cargo} REGALS",807,32,250,44);Label($"{r.Place}/8",1110,32,130,44);
 if(r.MessageTime>0||r.Countdown>0){Box(330,110,620,48);Label(r.Countdown>0?$"PREPARA'T… {Mathf.CeilToInt(r.Countdown)}":r.Message,350,119,580,35);}
 Box(20,574,230,124);Label($"{p.Speed*3.6f:0} km/h",37,587,215,55,title);Label(p.Airborne?p.AirTrick?"TRUC EN VOL!":"ESPAI · TRUC EN VOL":p.SurfaceName,37,653,215,40,small);
 Box(355,611,530,87);Label(p.Drifting?$"DERRAPATGE · NIVELL {p.DriftTier}":p.Boost>0?"IMPULS!":"ESPAI + GIR · DERRAPA",373,622,500,34);for(int i=0;i<3;i++){GUI.color=i==0?Color.cyan:i==1?Color.yellow:Color.red;GUI.DrawTexture(new Rect(375+i*160,671,145*Mathf.Clamp01((p.DriftCharge-(i==0?0:i==1?.85f:1.65f))/(i==0?.85f:i==1?.8f:.95f)),7),Texture2D.whiteTexture);}GUI.color=Color.white;
 Box(935,570,325,128);Label("F · "+Game.Sleigh.AbilityName(p.Ability),951,583,300,45);Label($"E · Regal (-1)   R · Recol·loca\nEscut: {p.ShieldTime:0.0}s · Galetes: {p.CookieTime:0.0}s",951,634,300,54,small);
 GUI.DrawTexture(new Rect(1070,112,180,180),map);foreach(var box in r.MysteryBoxes)if(box.Available)MapMarker(box.Position,new Color(.75f,.4f,1),5);foreach(var tio in r.Tions)MapMarker(tio.Position,new Color(.7f,.35f,.1f),6);foreach(var s in r.Racers)MapMarker(s.Position,s==p?Color.yellow:(Color)s.Paint,s==p?8:6);GUI.color=Color.white;
 Label("WASD / fletxes · Espai derrapa / truc · E regals · F habilitat · M so · N música · +/- volum · Esc pausa",267,700,800,20,small);
 if(p.FinishTime>=0){Box(215,150,850,500);Label(r.Finished?"REPARTIMENT COMPLETAT":"RESULTATS PROVISIONALS",240,170,800,60,title);Label("Temps ajustat = temps - regals entregats",245,234,790,35);int i=0;foreach(var s in r.Standings){Label($"{++i}. {s.DriverName}  "+(s.FinishTime>=0?$"{s.FinishTime:0.00}s - {s.DeliveredGifts} = {s.AdjustedTime:0.00}s":"En cursa…")+(s.FoundCaganer?"  ★":""),245,282+(i-1)*34,795,33,small);}GUI.enabled=r.Finished&&(!r.Online.Active||r.Online.IsHost);if(Button(r.Online.Active?"TORNA A LA SALA":"TORNA AL GARATGE",280,577,720,50)){if(r.Online.Active)r.Online.ReturnToRoom();else{r.Reset();r.Garage.Refresh();}}GUI.enabled=true;}
 if(r.Paused||r.OnlineMenuOpen){Box(365,235,550,250);Label("PAUSA",400,257,470,70,title);if(Button("CONTINUA",400,343,470,50)){r.Paused=false;r.OnlineMenuOpen=false;}if(Button("MENÚ",400,408,470,50)){r.Online.Leave();r.Reset();r.ModeScreen=true;}}
 }
 void MapMarker(Godot.Vector3 at,Color color,int size){GUI.color=color;GUI.DrawTexture(new Rect(1070+90+at.X*.5f-size*.5f,112+90-at.Z*.5f-size*.5f,size,size),Texture2D.whiteTexture);}
 void DrawRoom(){var net=Race.Online;Box(190,70,900,590);Label(net.Active?"SALA "+net.Code:"SANTA DRIFT · ONLINE",225,90,840,65,title);Label(net.Status,225,160,830,60);
 if(!net.Active){Label("El teu nom",225,230,830,30);playerName=GUI.TextField(new Rect(225,268,830,38),playerName,20);if(Button("CREA UNA SALA",225,328,830,48))net.Connect(RoomServer,"",true,playerName);Label("O entra amb un codi compartit",225,391,830,30);roomCode=GUI.TextField(new Rect(225,427,400,40),roomCode,6);if(Button("ENTRA",650,427,405,40))net.Connect(RoomServer,roomCode,false,playerName);}
 else{for(int i=0;i<8;i++){var p=net.Players.FirstOrDefault(x=>x.Slot==i);Label($"{i+1}. "+(p==null?"IA / PLAÇA LLIURE":p.Name+" · "+(p.Ready?"LLEST":"Preparant…")),230+(i%2)*420,235+(i/2)*43,410,40);}if(Button("JA ESTIC A PUNT",225,425,400,52))net.Ready(true);GUI.enabled=net.CanStart;if(Button("COMENÇA LA CURSA",650,425,405,52))net.StartRace();GUI.enabled=true;if(Button("CANVIA L'EQUIP",225,493,830,45)){net.Ready(false);Race.RoomOpen=false;}}
 if(Button("TORNA",225,580,830,47)){net.Leave();Race.RoomOpen=false;Race.ModeScreen=true;}}
 void Publish(){if(!Application.absoluteURL.Contains("qa=1"))return;WebBridge.PublishFull(this);}
}
}


