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
    // Compilació web del joc complet. El prototip antic (Polar Sprint) s'ha eliminat.
    public static class PrototypeBuild
    {
        const string Root="Assets/SantaDrift/Generated";
        const string Scene="Assets/SantaDrift/Scenes/PolarSprint.unity";
        // Refà els materials, la paleta i el pipeline URP de la carpeta Generated. No toca l'escena.
        public static void RegenerateAssets()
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
            PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.runInBackground=true;
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.template="PROJECT:SantaDrift";
            PlayerSettings.defaultWebScreenWidth=1280;PlayerSettings.defaultWebScreenHeight=720;
            Time.fixedDeltaTime=1f/60;QualitySettings.vSyncCount=0;
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("SANTA_DRIFT_ASSETS_REGENERATED");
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
        [MenuItem("Santa Drift/Build Web")]
        public static void BuildWeb()
        {
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName="Builds/Web",target=BuildTarget.WebGL,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Web build failed: "+report.summary.result);
            Debug.Log("SANTA_DRIFT_WEB_BUILD_SUCCEEDED: "+report.summary.totalSize+" bytes");
        }
    }
}

