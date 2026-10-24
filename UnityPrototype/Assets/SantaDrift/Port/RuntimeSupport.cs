using Godot;
using U=UnityEngine;
namespace SantaDrift {
public sealed class Hud:Node {public Race Race;}
public sealed class SessionMenu:Node {public Race Race;}
public sealed class GarageMenu:Node {public Race Race;int row;public void Refresh(){}public void HandleKey(Key k){if(k==Key.Enter)Race.BeginConfiguredRace();if(k==Key.Up)row=(row+5)%6;if(k==Key.Down)row=(row+1)%6;if(k==Key.Left||k==Key.Right){Race.Appearance.Cycle(row,k==Key.Left?-1:1);Race.Appearance.Apply(Race.Player);}}}
public partial class Race {
 public bool Testing,Autodrive;bool AnyTest=>Testing;bool _smoke=>Autodrive;bool _jumpsTest,_contactsTest,_visualTest,_jumpPreview,_teamPreview,_overviewPreview;int _nadalPreview=-1;
 void ReadTestArguments(){}void StartTestIfRequested(){}void RunChecks(float dt){}void PlaceNadalCamera(Camera3D c){}
 void BuildAtmosphere(){U.RenderSettings.fog=true;U.RenderSettings.fogMode=U.FogMode.Linear;U.RenderSettings.fogStartDistance=160;U.RenderSettings.fogEndDistance=540;U.RenderSettings.fogColor=new U.Color(.36f,.47f,.65f);U.RenderSettings.ambientMode=U.Rendering.AmbientMode.Flat;U.RenderSettings.ambientLight=new U.Color(.64f,.72f,.88f);var sun=new U.GameObject("Winter sunset").AddComponent<U.Light>();sun.type=U.LightType.Directional;sun.transform.SetParent(Go.transform);sun.transform.rotation=U.Quaternion.Euler(32,-30,0);sun.intensity=1.15f;sun.color=new U.Color(1,.87f,.72f);sun.shadows=U.LightShadows.Soft;}
 void AddFallingSnow(Camera3D camera){camera.Go.tag="MainCamera";if(Testing)return;var go=new U.GameObject("Snowfall");go.transform.SetParent(camera.Go.transform,false);go.transform.localPosition=new U.Vector3(0,8,15);var ps=go.AddComponent<U.ParticleSystem>();ps.Stop();var m=ps.main;m.startLifetime=6;m.startSize=.06f;m.startSpeed=0;m.maxParticles=350;m.simulationSpace=U.ParticleSystemSimulationSpace.World;var s=ps.shape;s.shapeType=U.ParticleSystemShapeType.Box;s.scale=new U.Vector3(35,12,35);var e=ps.emission;e.rateOverTime=40;var v=ps.velocityOverLifetime;v.enabled=true;v.y=-2;ps.GetComponent<U.ParticleSystemRenderer>().sharedMaterial=SantaDrift.UnityDemo.FullRaceBootstrap.PaletteForParticles;ps.Play();}
}
}
