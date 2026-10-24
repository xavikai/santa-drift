using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SantaDrift.UnityDemo;
using G=Godot;
namespace SantaDrift.UnityDemo.EditorTools {
public static class MigrationBuild {
 const string Scene="Assets/SantaDrift/Scenes/PolarSprint.unity";
 [MenuItem("Santa Drift/Prepare full game")]
 public static void Prepare(){Directory.CreateDirectory("work");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var boot=new GameObject("Santa Drift Network").AddComponent<FullRaceBootstrap>();boot.Palette=AssetDatabase.LoadAssetAtPath<WinterPalette>("Assets/SantaDrift/Generated/WinterPalette.asset");if(File.Exists("../online/endpoint.txt"))boot.RoomServer=File.ReadAllText("../online/endpoint.txt").Trim();EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Scene);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};AssetDatabase.SaveAssets();}
 [MenuItem("Santa Drift/Validate migrated game")]
 public static void Validate(){Directory.CreateDirectory("work");EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var boot=new GameObject("Migration checks").AddComponent<FullRaceBootstrap>();boot.Palette=AssetDatabase.LoadAssetAtPath<WinterPalette>("Assets/SantaDrift/Generated/WinterPalette.asset");boot.Initialize(true);var r=boot.Race;var p=r.Player;
 Check(r.Racers.Count==8,"eight racers");Check(r.MysteryBoxes.Count==15,"fifteen surprise boxes");Check(r.Tions.Count==2,"two Tio stations");Check(GarageConfig.Options[0].Length==7,"seven characters");
 r.ChooseLocal(0);r.Start();r.Countdown=0;Check(p.Cargo==20,"initial cargo");Check(r.ThrowGift(p)&&p.Cargo==19,"gift costs one delivery present");var target=r.Racers[1];Check(r.GiftImpact(target,p)&&target.Cargo==17,"hit drops three presents");Check(r.Pickups.Count(x=>x.Dropped)==3,"three shared drops");
 p.TakeGifts(100);foreach(var ability in new[]{HolidayAbility.Cookies,HolidayAbility.ReisGift,HolidayAbility.Shield,HolidayAbility.Snowball,HolidayAbility.Coal}){p.Stun=0;Check(p.StoreAbility(ability),"store "+ability);int before=p.Cargo;Check(r.UseAbility(p),"use "+ability);Check(p.Cargo==before+(ability==HolidayAbility.ReisGift?3:0),"ability independent from ammunition");}
 Check(r.CoalTraps.Count==1,"coal created");Check(p.CookieTime>0,"cookies accelerate animals");Check(p.BlockProjectile()&&!p.BlockProjectile(),"shield absorbs exactly one hit");
 p.Position=SnowTrack.CaganerSpot;int old=p.Cargo;Check(r.TryFindCaganer(p)&&p.Cargo==old+2&&!r.TryFindCaganer(p),"caganer reward once");r.TioPoops(r.Tions[0],p);Check(r.TioGiftsSpawned==3,"Tio releases three presents");
 for(int circuit=0;circuit<3;circuit++){r.ChooseLocal(circuit);boot.BatchWorld();r.Autodrive=true;r.Start();r.Countdown=0;for(int i=0;i<15000&&!r.Finished;i++)r._PhysicsProcess(1f/60);Check(r.Finished,"complete eight-racer race on circuit "+circuit);Check(r.Racers.All(s=>s.JumpCount>0&&s.LandingCount>0),"all racers jump and land on circuit "+circuit);Check(r.Standings.Zip(r.Standings.Skip(1),(a,b)=>a.AdjustedTime<=b.AdjustedTime).All(x=>x),"adjusted-time ranking");}
 var frame=r.CaptureFrame(2,10);var restored=Wire.Decode<RaceFrame>(Wire.Encode(frame),131072);Check(restored!=null&&restored.Racers.Length==8&&restored.Boxes.Length==15,"network snapshot round trip");
 File.WriteAllText("work/migration-validation.txt","PASS: eight racers; three full circuits; jumps and landings; gifts; five independent abilities; coal; shield; Tio; caganer; rankings; network snapshot round trip.");UnityEngine.Object.DestroyImmediate(boot.gameObject);EditorSceneManager.OpenScene(Scene);Debug.Log("SANTA_DRIFT_MIGRATION_VALIDATED");}
 static void Check(bool ok,string label){if(!ok)throw new Exception("Migration validation failed: "+label);Debug.Log("PASS: "+label);}
 public static void PrepareAndValidate(){Prepare();Validate();}
 public static void ValidateAndBuild(){Prepare();Validate();PrototypeBuild.BuildWeb();}
}
}
