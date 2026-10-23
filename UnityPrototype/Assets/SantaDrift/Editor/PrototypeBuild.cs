using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SantaDrift.UnityDemo.EditorTools
{
    public static class PrototypeBuild
    {
        const string Root="Assets/SantaDrift/Generated";
        const string Scene="Assets/SantaDrift/Scenes/PolarSprint.unity";
        [MenuItem("Santa Drift/Prepare prototype")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Root);Directory.CreateDirectory("Assets/SantaDrift/Scenes");
            var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root+"/WinterRenderer.asset");
            if(!renderer){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,Root+"/WinterRenderer.asset");}
            ResourceReloader.ReloadAllNullIn(renderer,"Packages/com.unity.render-pipelines.universal");
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"/WinterURP.asset");
            if(!pipeline){pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,Root+"/WinterURP.asset");}
            pipeline.msaaSampleCount=2;pipeline.supportsHDR=false;pipeline.shadowDistance=55;pipeline.shadowCascadeCount=2;
            pipeline.supportsCameraDepthTexture=false;pipeline.supportsCameraOpaqueTexture=false;
            GraphicsSettings.defaultRenderPipeline=pipeline;
            int quality=QualitySettings.GetQualityLevel();
            for(int i=0;i<QualitySettings.names.Length;i++){QualitySettings.SetQualityLevel(i);QualitySettings.renderPipeline=pipeline;}
            QualitySettings.SetQualityLevel(quality);
            typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings")?.GetMethod("Ensure",BindingFlags.Static|BindingFlags.NonPublic)?.Invoke(null,new object[]{true});
            var p=AssetDatabase.LoadAssetAtPath<WinterPalette>(Root+"/WinterPalette.asset");
            if(!p){p=ScriptableObject.CreateInstance<WinterPalette>();AssetDatabase.CreateAsset(p,Root+"/WinterPalette.asset");}
            p.Snow=Mat("Snow","e5f4fa");p.Road=Mat("Road","b4d9e8");p.Red=Mat("Red","d9364e");p.Gold=Mat("Gold","ffca55");
            p.Pine=Mat("Pine","146450");p.Wood=Mat("Wood","8e5746");p.Dark=Mat("Dark","192b41");p.Skin=Mat("Skin","ffc5a4");
            p.Ice=Mat("Ice","51e4ee");p.White=Mat("White","ffffff");p.Teal=Mat("Teal","18b7ac");p.Purple=Mat("Purple","9564df");p.Orange=Mat("Orange","f48d39");p.Mountain=Mat("Mountain","91afc5");
            p.Particle=Mat("Snow particles","ffffff",true);
            p.Bell=Tone("Bells",880,.3f);p.Throw=Tone("Present throw",440,.13f);p.Hit=Tone("Present hit",155,.2f);p.Boost=Tone("Drift boost",660,.45f);
            EditorUtility.SetDirty(p);EditorUtility.SetDirty(renderer);EditorUtility.SetDirty(pipeline);
            PlayerSettings.companyName="Santa Drift";PlayerSettings.productName="Santa Drift";PlayerSettings.bundleVersion="0.1.0";
            PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.runInBackground=false;
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.template="PROJECT:SantaDrift";
            PlayerSettings.defaultWebScreenWidth=1280;PlayerSettings.defaultWebScreenHeight=720;
            Time.fixedDeltaTime=1f/60;QualitySettings.vSyncCount=0;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Santa Drift · Polar Sprint").AddComponent<DemoRace>().Palette=p;
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("SANTA_DRIFT_PREPARED: Unity URP scene ready.");
        }
        static Material Mat(string name,string hex,bool particle=false)
        {
            string path=Root+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find(particle?"Universal Render Pipeline/Particles/Unlit":"Universal Render Pipeline/Simple Lit"));AssetDatabase.CreateAsset(m,path);}
            ColorUtility.TryParseHtmlString("#"+hex,out var color);m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.15f);return m;
        }
        static AudioClip Tone(string name,float frequency,float duration)
        {
            string path=Root+"/"+name+".wav";
            if(!File.Exists(path))
            {
                const int rate=22050;int count=(int)(duration*rate);
                using(var w=new BinaryWriter(File.Create(path)))
                {
                    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
                    for(int i=0;i<count;i++){double t=i/(double)rate;double wave=Math.Sin(t*frequency*2*Math.PI)+.3*Math.Sin(t*frequency*3*2*Math.PI);w.Write((short)(wave*Math.Exp(-t/duration*5)*8000));}
                }
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        [MenuItem("Santa Drift/Validate mechanics")]
        public static void Validate()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var race=new GameObject("Validation").AddComponent<DemoRace>();race.Palette=AssetDatabase.LoadAssetAtPath<WinterPalette>(Root+"/WinterPalette.asset");race.Initialize(true);
            Check(race.Player.Cargo==20,"20 initial presents");race.Begin();race.Countdown=0;
            var player=race.Player;Vector3 start=player.Position;
            for(int i=0;i<120;i++)player.Tick(1f/60,new DriveControl(0,true,false,false),race);
            Check(Vector3.Distance(start,player.Position)>10,"acceleration moves sleigh");
            player.Speed=20;
            // Isolate charge timing from the bank slowdown; steering and course completion are exercised below.
            for(int i=0;i<155;i++)
            {
                player.Position=race.Track.Surface(.2f);player.Heading=race.Track.Rotation(.2f).eulerAngles.y;player.Speed=20;
                player.Tick(1f/60,new DriveControl(.22f,true,false,true),race);
                if(i==59)Check(player.DriftLevel==1,"first drift level");
                if(i==119)Check(player.DriftLevel==2,"second drift level");
            }
            Check(player.DriftLevel==3,"three drift charge levels");
            player.Tick(1f/60,new DriveControl(0,true,false,false),race);Check(player.Boost>0&&player.BoostLevel==3,"drift release boost");
            race.ResetRace();race.Begin();race.Countdown=0;player=race.Player;
            var rival=race.Racers[1];rival.Position=player.Position+player.Forward*10;rival.T=race.Track.Nearest(rival.Position);
            Check(race.ThrowGift(player)&&player.Cargo==19,"shot costs one present");
            Check(!race.Projectiles[0].Tick(.15f,race)&&rival.Cargo==17&&rival.Stun>0,"swept projectile hits and drops three presents");
            Check(race.Pickups.Count(p=>p.Dropped)==3,"three collectible drops");
            var drop=race.Pickups.First(p=>p.Dropped);drop.Age=1;player.Position=drop.Ground;Check(drop.TryCollect(player,race)&&player.Cargo==20,"recover a dropped present");
            Check(!race.Impact(rival,player)&&rival.Cargo==17,"hit immunity prevents repeated losses");
            race.ResetRace();race.Begin();race.Countdown=0;player=race.Player;player.NextGate=4;player.Laps=2;
            player.Position=race.Track.Surface(.99f);player.T=.99f;player.Heading=race.Track.Rotation(.99f).eulerAngles.y;player.Speed=20;player.Velocity=player.Forward*20;
            player.Tick(.001f,new DriveControl(0,true,false,false),race);
            Check(player.FinishTime<0,"finish requires crossing the line");
            race.ResetRace();race.Autoplay=true;race.Begin();race.Countdown=0;
            for(int i=0;i<12000&&!race.Finished;i++)race.Step(1f/60,new DriveControl());
            Check(race.Finished,"all four AI sleighs complete three laps");
            Check(race.Standings.Zip(race.Standings.Skip(1),(a,b)=>a.Score<=b.Score).All(x=>x),"ranking uses time minus delivered presents");
            File.WriteAllText("work/validation.txt","PASS: initial cargo, acceleration, level 3 drift, boost, projectile cost and collision, three drops, pickup, immunity, full four-racer race, adjusted-time ranking.\n"+string.Join("\n",race.Standings.Select(r=>r.Name+": "+r.FinishTime+"s, "+r.Delivered+" presents, score "+r.Score)));
            UnityEngine.Object.DestroyImmediate(race.gameObject);EditorSceneManager.OpenScene(Scene);
            Debug.Log("SANTA_DRIFT_VALIDATION_PASSED");
        }
        static void Check(bool condition,string label){if(!condition)throw new Exception("Santa Drift validation failed: "+label);Debug.Log("PASS: "+label);}
        public static void PrepareAndValidate(){Prepare();Validate();}
        [MenuItem("Santa Drift/Build Web")]
        public static void BuildWeb()
        {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName="Builds/Web",target=BuildTarget.WebGL,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Web build failed: "+report.summary.result);
            Debug.Log("SANTA_DRIFT_WEB_BUILD_SUCCEEDED: "+report.summary.totalSize+" bytes");
        }
        public static void ValidateAndBuild(){Validate();BuildWeb();}
    }
}
