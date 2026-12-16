using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SantaDrift.UnityDemo;
using G=SantaDrift.Engine;
namespace SantaDrift.UnityDemo.EditorTools {
public static class MigrationBuild {
 const string Scene="Assets/SantaDrift/Scenes/PolarSprint.unity";
 [MenuItem("Santa Drift/Prepare full game")]
 public static void Prepare(){Directory.CreateDirectory("work");PlayerSettings.productName="Santa Drift Racer";EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var boot=new GameObject("Santa Drift Network").AddComponent<FullRaceBootstrap>();boot.Palette=AssetDatabase.LoadAssetAtPath<WinterPalette>("Assets/SantaDrift/Generated/WinterPalette.asset");if(File.Exists("../online/endpoint.txt"))boot.RoomServer=File.ReadAllText("../online/endpoint.txt").Trim();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Scene);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};AssetDatabase.SaveAssets();}
 [MenuItem("Santa Drift/Validate migrated game")]
 public static void Validate(){Directory.CreateDirectory("work");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var boot=new GameObject("Migration checks").AddComponent<FullRaceBootstrap>();boot.Palette=AssetDatabase.LoadAssetAtPath<WinterPalette>("Assets/SantaDrift/Generated/WinterPalette.asset");boot.Initialize(true);var r=boot.Race;var p=r.Player;
 Check(r.Racers.Count==8,"eight racers");Check(r.MysteryBoxes.Count==15,"fifteen surprise boxes");Check(r.Tions.Count==2,"two Tio stations");
 Check(GarageConfig.Options[0].Length==10 && Art.ConductorSlots.Length==10,"ten selectable drivers");
 Check(OnlineSession.ValidStyle(new[]{9,0,0,0,0,0})&&!OnlineSession.ValidStyle(new[]{10,0,0,0,0,0}),"ten drivers accepted online");
 r.ChooseLocal(0);
 r.Garage.Row=0;r.Garage.HandleKey(G.Key.Up);Check(r.Garage.Row==2,"garage keyboard wraps across three selectors");
 r.Garage.Change(1,1);Check(r.Appearance.Values[GarageConfig.SleighField]==1,"middle selector changes the sleigh");
 r.Garage.Change(1,-1);
 r.Garage.Change(2,1);r.Garage.Change(0,-1);
 Check(r.Player.CharacterIndex==9 && r.Appearance.Values[GarageConfig.AnimalField]==1,"tenth driver selectable without changing the animal");
 r.Start();
 Check(r.Racers.Count==8&&r.Racers.Select(s=>s.CharacterIndex).Distinct().Count()==8&&r.Player.CharacterIndex==9,"eight distinct drivers on the grid");
 r.Reset();
 r.Garage.Change(0,1);r.Garage.Change(2,-1);
 ValidateFlightEnergy(r);
 // Measure steering against the actual Unity chase-camera right vector, rather than a world axis.
 foreach(bool drift in new[]{false,true})foreach(bool right in new[]{false,true}){
  p.Reposition(.04f,0);p.Speed=20;p.Stun=0;p.RemoteHuman=true;
  var forward=(Vector3)p.Forward;var screenRight=Vector3.Cross(Vector3.up,forward).normalized;
  p.RemoteInput=DriveInput.FromButtons(!right,right,true,false,drift);
  for(int tick=0;tick<10;tick++)p.Tick(.01f,r);
  float turn=Vector3.Dot((Vector3)p.Forward-forward,screenRight);
  Check(right?turn>0:turn<0,(drift?"drift":"steering")+" follows screen "+(right?"right":"left"));
 }
 p.Speed=25;p.SetHeadingForTest(0);p.ObstacleHit(p.Position+p.Forward*1.5f);Check(p.PlanarVelocity.Dot(p.Forward)<0&&p.Stun>0,"obstacle bounces the sleigh back");
 p.RemoteHuman=false;r.Reset();
 r.ChooseLocal(0);r.Start();r.Countdown=0;Check(p.Cargo==20,"initial cargo");Check(r.ThrowGift(p)&&p.Cargo==19,"gift costs one delivery present");var target=r.Racers[1];Check(r.GiftImpact(target,p)&&target.Cargo==17,"hit drops three presents");Check(r.Pickups.Count(x=>x.Dropped)==3,"three shared drops");
 p.TakeGifts(100);foreach(var ability in new[]{HolidayAbility.Cookies,HolidayAbility.ReisGift,HolidayAbility.Shield,HolidayAbility.Snowball,HolidayAbility.Coal}){p.Stun=0;Check(p.StoreAbility(ability),"store "+ability);int before=p.Cargo;Check(r.UseAbility(p),"use "+ability);Check(p.Cargo==before+(ability==HolidayAbility.ReisGift?3:0),"ability independent from ammunition");}
 Check(r.CoalTraps.Count==1,"coal created");Check(p.CookieTime>0,"cookies accelerate animals");Check(p.BlockProjectile()&&!p.BlockProjectile(),"shield absorbs exactly one hit");
 p.Position=SnowTrack.CaganerSpot;int old=p.Cargo;Check(r.TryFindCaganer(p)&&p.Cargo==old+2&&!r.TryFindCaganer(p),"caganer reward once");r.TioPoops(r.Tions[0],p);Check(r.TioGiftsSpawned==3,"Tio releases three presents");
 for(int circuit=0;circuit<3;circuit++){r.ChooseLocal(circuit);boot.BatchWorld();r.Autodrive=true;r.Start();r.Countdown=0;for(int i=0;i<24000&&!r.Finished;i++)r._PhysicsProcess(1f/60);Check(r.Finished,"complete eight-racer race on circuit "+circuit);Check(r.Racers.All(s=>s.JumpCount>0&&s.LandingCount>0),"all racers jump and land on circuit "+circuit);Check(r.Standings.Zip(r.Standings.Skip(1),(a,b)=>a.AdjustedTime<=b.AdjustedTime).All(x=>x),"adjusted-time ranking");Check(SnowTrack.Forks.Length==2,"two forks on circuit "+circuit);Check(r.Racers.Aggregate(0,(m,s)=>m|s.BranchesTaken)==15,"racers take both paths of every fork on circuit "+circuit);}
 var frame=r.CaptureFrame(2,10);var restored=Wire.Decode<RaceFrame>(Wire.Encode(frame),131072);Check(restored!=null&&restored.Racers.Length==8&&restored.Boxes.Length==15,"network snapshot round trip");
 // Interfície UI Toolkit, fonts, cel i controls tàctils.
 Check(Resources.Load<UnityEngine.UIElements.StyleSheet>("UI/SantaDrift")!=null,"UI Toolkit style sheet");Check(Resources.Load<UnityEngine.UIElements.ThemeStyleSheet>("UI/SantaDriftTheme")!=null,"UI Toolkit runtime theme");
 Check(Resources.Load<Font>("UI/Fonts/LilitaOne-Regular")!=null&&Resources.Load<Font>("UI/Fonts/AtkinsonHyperlegible-Bold")!=null,"interface fonts");Check(Resources.Load<Shader>("Sky/WinterSky")!=null,"winter sky shader");
 G.Input.Virtual.Clear();G.Input.Virtual.Add(G.Key.D);G.Input.Virtual.Add(G.Key.K);var touch=DriveInput.Keyboard();Check(touch.Steer>0&&touch.Throttle&&!touch.Drift,"touch steering and throttle");
 G.Input.Virtual.Clear();G.Input.Virtual.Add(G.Key.A);G.Input.Virtual.Add(G.Key.J);G.Input.Virtual.Add(G.Key.L);touch=DriveInput.Keyboard();Check(touch.Steer<0&&touch.Brake&&touch.Drift,"touch brake and drift");G.Input.Virtual.Clear();G.Input.Virtual.Add(G.Key.W);touch=DriveInput.Keyboard();Check(touch.Climb>0&&!touch.Throttle,"W climbs without throttle");G.Input.Virtual.Clear();G.Input.Virtual.Add(G.Key.S);touch=DriveInput.Keyboard();Check(touch.Climb<0&&!touch.Brake,"S descends without braking");G.Input.Virtual.Clear();G.Input.VirtualSteer=.5f;touch=DriveInput.Keyboard();Check(Mathf.Abs(touch.Steer-.5f)<.001f,"tilt steering");G.Input.Virtual.Add(G.Key.A);touch=DriveInput.Keyboard();Check(touch.Steer<0,"keys override tilt");G.Input.Virtual.Clear();G.Input.VirtualSteer=0;
 File.WriteAllText("work/migration-validation.txt","PASS: UI Toolkit resources; touch controls; eight racers; three full circuits; forks with high and low paths; jumps and landings; gifts; five independent abilities; coal; shield; Tio; caganer; rankings; network snapshot round trip.");UnityEngine.Object.DestroyImmediate(boot.gameObject);EditorSceneManager.OpenScene(Scene);Debug.Log("SANTA_DRIFT_MIGRATION_VALIDATED");}
 static void ValidateFlightEnergy(Race race)
 {
  const float step = .02f, angle = .04f;
  var player = race.Player;
  race.Reset();
  player.Reposition(angle, 0);
  player.RemoteHuman = true;

  void Advance(float seconds, DriveInput input)
  {
   player.RemoteInput = input;
   for (int tick = 0; tick < Mathf.RoundToInt(seconds / step); tick++)
   {
    player.Position = SnowTrack.Surface(angle, 0);
    player.TrackAngle = angle;
    player.SetHeadingForTest(SnowTrack.Heading(angle));
    player.Speed = Sleigh.FlightFull;
    player.Tick(step, race);
   }
  }

  var climb = new DriveInput(0, true, false, false, climb: 1, autoAltitude: false);
  var slider = new DriveInput(0, true, false, false, autoAltitude: false, level: 1);
  Advance(2, climb);
  Check(player.Lift > 1 && player.FlightEnergy is > 0 and < 1, "holding climb spends flight energy");
  Advance(Sleigh.FlightDuration - 1, slider);
  Check(player.FlightExhausted && player.FlightEnergy == 0, "sustained flight exhausts the energy on touch input");
  var exhausted = Wire.Decode<RacerFrame>(Wire.Encode(player.Capture()));
  var replica = race.Racers[1];
  replica.RestoreReplica(exhausted);
  Check(replica.FlightExhausted && replica.FlightEnergy == 0, "flight energy and exhaustion reach online guests");
  replica.ResetReplica();
  Advance(2, slider);
  Check(player.Lift == 0 && player.FlightExhausted && player.FlightEnergy > 0, "empty energy forces a landing even with the altitude slider raised");
  Advance(Sleigh.FlightRechargeDuration, slider);
  Check(player.FlightEnergy is > 0 and <= 1 && !player.FlightExhausted && player.Lift > 0, "full ground recharge re-enables flight");
  player.RemoteHuman = false;
  race.Reset();
  Check(player.FlightEnergy == 1 && !player.FlightExhausted, "a new race refills flight energy");
 }
 static void Check(bool ok,string label){if(!ok)throw new Exception("Migration validation failed: "+label);Debug.Log("PASS: "+label);}
 public static void PrepareAndValidate(){Prepare();Validate();}
 public static void ValidateAndBuild(){Prepare();AlumnatChecks.Run();Validate();PrototypeBuild.BuildWeb();}
}
}
