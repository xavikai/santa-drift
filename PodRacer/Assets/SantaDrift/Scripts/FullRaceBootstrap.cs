using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Game=SantaDrift;
namespace SantaDrift.UnityDemo {
// Punt d'entrada del joc: crea la cursa migrada, la interfície (UI Toolkit) i el pont amb el navegador.
public sealed class FullRaceBootstrap:MonoBehaviour {
 public WinterPalette Palette;public string RoomServer="";public Game.Race Race;public static FullRaceBootstrap Current;public static Material PaletteForParticles;
 GaragePreview garagePreview;GameUI ui;float qaClock;
 public Texture GaragePreviewTexture=>garagePreview?.Texture;
 public void TurnPreview(float degrees)=>garagePreview?.Turn(degrees);
 public void Initialize(bool testing=false){if(Race!=null)return;Current=this;gameObject.name="Santa Drift Network";PaletteForParticles=Palette?.Particle;Race=new Game.Race{Testing=testing};Race.Go.transform.SetParent(transform,false);Race.Enter();BatchWorld();}
 public void ReceiveNetwork(string json){Race?.Online.Inbox.Enqueue(json);}
 public void Press(SantaDrift.Engine.Key key){Race?._UnhandledInput(new SantaDrift.Engine.InputEventKey{PhysicalKeycode=key});}
 void Start(){
  ConfigureDevice();
  Initialize();
  ui=gameObject.AddComponent<GameUI>();ui.Bind(this);
  if(WebPlatform.UrlFlag("autoplay")){int.TryParse(WebPlatform.UrlValue("circuit"),out int circuit);Race.Autodrive=true;Race.ChooseLocal(Mathf.Clamp(circuit,0,Game.SnowTrack.CircuitCount-1));BatchWorld();Race.BeginConfiguredRace();}
 }
 // Mòbils: menys resolució interna i ombres més curtes per mantenir 60 fps.
 static void ConfigureDevice(){
  Application.targetFrameRate=60;
  if(!Game.Race.LowPower||Application.isEditor)return;
  if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp){urp.renderScale=.8f;urp.shadowDistance=38;urp.msaaSampleCount=1;}
  QualitySettings.lodBias=.7f;
 }
 public void BatchWorld(){foreach(var node in Race.GetChildren())if(node is Game.SnowTrack track&&!node.Go.name.EndsWith("· batched")){SantaDrift.Engine.StaticWorldBatch.Combine(track,track.AnimatedScenery);node.Go.name+=" · batched";}}
 void Update(){if(Race==null)return;Race.Online.Tick(Time.unscaledDeltaTime);if(!Race.RoomOpen)foreach(SantaDrift.Engine.Key key in Enum.GetValues(typeof(SantaDrift.Engine.Key)))if(Input.GetKeyDown(SantaDrift.Engine.Input.Code(key)))Race._UnhandledInput(new SantaDrift.Engine.InputEventKey{PhysicalKeycode=key});qaClock+=Time.unscaledDeltaTime;if(qaClock>.2f){qaClock=0;Publish();}}
 void FixedUpdate(){if(Race!=null)Race._PhysicsProcess(Time.fixedDeltaTime);}
 void LateUpdate(){if(Race==null)return;Race.RenderReplicas(Time.deltaTime);Race.Process(Race.Paused?0:Time.deltaTime);if(Race.GarageOpen){garagePreview??=new GaragePreview();garagePreview.Show(Race.Player,Race.Appearance.Values);}else garagePreview?.Hide();}
 void OnDestroy(){garagePreview?.Dispose();Race?.QueueFree();}
 void Publish(){if(!WebPlatform.UrlFlag("qa"))return;WebBridge.PublishFull(this);}
}
}
