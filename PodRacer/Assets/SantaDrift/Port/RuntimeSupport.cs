using SantaDrift.Engine;
using U=UnityEngine;
namespace SantaDrift {
// La interfície real és SantaDrift.UnityDemo.GameUI (UI Toolkit). Aquests nodes només mantenen l'API del codi migrat.
public sealed class Hud:Node {public Race Race;}
public sealed class SessionMenu:Node {public Race Race;}
public sealed class GarageMenu:Node {
 public Race Race;public int Row;public int Version;
 public void Refresh(){Version++;}
 public void Change(int row,int direction){Row=row;Race.Appearance.Cycle(GarageConfig.SelectorFields[row],direction);Race.Appearance.Apply(Race.Player);Race.Sound.Cue("pickup");Version++;}
 public void Back(){if(Race.Online.Active){Race.Online.UpdateLocalStyle();Race.RoomOpen=true;}else Race.ModeScreen=true;}
 public void HandleKey(Key k){
  if(k==Key.Escape){Back();return;}
  int count=GarageConfig.SelectorFields.Length;
  if(k==Key.Up||k==Key.W)Row=(Row+count-1)%count;
  if(k==Key.Down||k==Key.S)Row=(Row+1)%count;
  if(k==Key.Left||k==Key.A)Change(Row,-1);
  if(k==Key.Right||k==Key.D)Change(Row,1);
  if(k==Key.Enter)Race.BeginConfiguredRace();
 }
}
public partial class Race {
 public bool Testing,Autodrive;bool AnyTest=>Testing;bool _smoke=>Autodrive;bool _jumpsTest,_contactsTest,_visualTest,_jumpPreview,_teamPreview,_overviewPreview;int _nadalPreview=-1;
 void ReadTestArguments(){}void StartTestIfRequested(){}void RunChecks(float dt){}void PlaceNadalCamera(Camera3D c){}
 public static bool LowPower=>U.Application.isMobilePlatform;
 U.Material _sky;
 // Capvespre de Nadal: cel amb degradat, boira lila, llum càlida i neu.
 void BuildAtmosphere(){
  var fog=new U.Color(.70f,.74f,.85f);
  U.RenderSettings.fog=true;U.RenderSettings.fogMode=U.FogMode.Linear;U.RenderSettings.fogStartDistance=110;U.RenderSettings.fogEndDistance=LowPower?420:560;U.RenderSettings.fogColor=fog;
  U.RenderSettings.ambientMode=U.Rendering.AmbientMode.Trilight;U.RenderSettings.ambientSkyColor=new U.Color(.62f,.70f,.90f);U.RenderSettings.ambientEquatorColor=new U.Color(.78f,.70f,.76f);U.RenderSettings.ambientGroundColor=new U.Color(.50f,.56f,.66f);
  var sun=new U.GameObject("Winter sunset").AddComponent<U.Light>();sun.type=U.LightType.Directional;sun.transform.SetParent(Go.transform);sun.transform.rotation=U.Quaternion.Euler(30,-32,0);sun.intensity=1.1f;sun.color=new U.Color(1,.85f,.68f);sun.shadows=LowPower?U.LightShadows.Hard:U.LightShadows.Soft;
  var shader=U.Resources.Load<U.Shader>("Sky/WinterSky");
  if(shader&&shader.isSupported){_sky=new U.Material(shader){name="Winter sky"};_sky.SetColor("_Top",new Color("1f3566"));_sky.SetColor("_Horizon",new Color("d9a6a0"));_sky.SetColor("_Ground",new Color("c9d6e6"));_sky.SetVector("_SunDir",-sun.transform.forward);U.RenderSettings.skybox=_sky;}
 }
 void AddFallingSnow(Camera3D camera){
  camera.Go.tag="MainCamera";
  if(_sky){camera.Camera.clearFlags=U.CameraClearFlags.Skybox;}
  if(Testing)return;
  var go=new U.GameObject("Snowfall");go.transform.SetParent(camera.Go.transform,false);go.transform.localPosition=new U.Vector3(0,9,30);
  var ps=go.AddComponent<U.ParticleSystem>();ps.Stop();
  var m=ps.main;m.startLifetime=7;m.startSize=new U.ParticleSystem.MinMaxCurve(.04f,.1f);m.startSpeed=0;m.maxParticles=LowPower?500:1100;m.simulationSpace=U.ParticleSystemSimulationSpace.World;m.startColor=new U.Color(1,1,1,.9f);
  var s=ps.shape;s.shapeType=U.ParticleSystemShapeType.Box;s.scale=new U.Vector3(56,14,44);
  var e=ps.emission;e.rateOverTime=LowPower?70:160;
  var v=ps.velocityOverLifetime;v.enabled=true;v.space=U.ParticleSystemSimulationSpace.World;v.x=new U.ParticleSystem.MinMaxCurve(.2f,.6f);v.y=new U.ParticleSystem.MinMaxCurve(-2.6f,-1.4f);v.z=new U.ParticleSystem.MinMaxCurve(-.1f,.3f);
  var n=ps.noise;n.enabled=!LowPower;n.strength=.35f;n.frequency=.25f;
  var r=ps.GetComponent<U.ParticleSystemRenderer>();r.sharedMaterial=SantaDrift.UnityDemo.FullRaceBootstrap.PaletteForParticles;r.shadowCastingMode=U.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
  ps.Play();
  AddSpeedLines(camera);
 }
 // Línies de velocitat estil curses de naus: traços que passen a frec de la càmera.
 U.ParticleSystem _speedLines;float _lineAccumulator,_cameraRoll,_previousYaw,_lastFlightToast=-99;bool _yawReady,_flightAnnounced;
 void AddSpeedLines(Camera3D camera){
  var go=new U.GameObject("Speed lines");go.transform.SetParent(camera.Go.transform,false);
  var ps=go.AddComponent<U.ParticleSystem>();ps.Stop();
  var m=ps.main;m.simulationSpace=U.ParticleSystemSimulationSpace.Local;m.startLifetime=.55f;m.startSpeed=0;m.maxParticles=LowPower?160:320;m.loop=true;
  var em=ps.emission;em.enabled=false;var sh=ps.shape;sh.enabled=false;
  var r=go.GetComponent<U.ParticleSystemRenderer>();r.renderMode=U.ParticleSystemRenderMode.Stretch;r.velocityScale=.06f;r.lengthScale=1;
  r.sharedMaterial=SantaDrift.UnityDemo.FullRaceBootstrap.PaletteForParticles;r.shadowCastingMode=U.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
  ps.Play();_speedLines=ps;
 }
 void RacerCameraEffects(Camera3D camera,float dt,float speedK){
  // Inclinació als revolts segons la rapidesa del gir.
  var f=Player.Forward;float yaw=Mathf.Atan2(f.X,f.Z);
  float rate=_yawReady?Mathf.AngleDifference(_previousYaw,yaw)/Mathf.Max(dt,.0001f):0;_previousYaw=yaw;_yawReady=true;
  float targetRoll=Mathf.Clamp(rate*4,-5,5)*Mathf.Clamp(speedK,0,1);
  _cameraRoll=Mathf.Lerp(_cameraRoll,targetRoll,1-Mathf.Exp(-5*dt));
  // Vibració a tota velocitat: forta a terra, suau en vol.
  float rumble=speedK*speedK*(1-Player.Flight*.8f)*.045f*(Player.Boost>0?1.6f:1);float t=Elapsed;
  camera.Go.transform.position+=camera.Go.transform.right*(Mathf.Sin(t*53)*rumble)+camera.Go.transform.up*(Mathf.Sin(t*61+1)*rumble);
  camera.Go.transform.Rotate(0,0,_cameraRoll,U.Space.Self);
  if(!_speedLines||!Started||Countdown>0)return;
  float density=Mathf.Max(0,speedK-.4f)*(LowPower?90:180)*(Player.Boost>0?1.7f:1);
  _lineAccumulator+=density*dt;
  while(_lineAccumulator>=1){
   _lineAccumulator--;float a=U.Random.value*Mathf.Tau,radius=U.Random.Range(4.5f,8.5f);
   _speedLines.Emit(new U.ParticleSystem.EmitParams{position=new U.Vector3(Mathf.Cos(a)*radius*1.5f,Mathf.Sin(a)*radius*.9f+.6f,38),velocity=new U.Vector3(0,0,-85),startSize=U.Random.Range(.03f,.07f),startLifetime=.55f,startColor=new U.Color(.92f,.97f,1,1)},1);
  }
 }
 void AnnounceFlight(){
  if(!Started||Countdown>0||PlayerFinished)return;
  if(Player.Flight>.65f&&!_flightAnnounced){_flightAnnounced=true;if(Elapsed-_lastFlightToast>18){_lastFlightToast=Elapsed;Toast("ELS RENS S'ENLAIREN!",1.1f);Sound.Cue("tier2");}}
  if(Player.Flight<.2f)_flightAnnounced=false;
 }
}
}
