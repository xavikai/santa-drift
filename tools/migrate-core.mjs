// One-time engine-independent migration of the existing C# rules and procedural art.
import {readFile,writeFile,mkdir} from 'node:fs/promises';
import {fileURLToPath} from 'node:url';
import {join} from 'node:path';
const root=fileURLToPath(new URL('../',import.meta.url));
const out=join(root,'Unity/Assets/SantaDrift/Port/Core');await mkdir(out,{recursive:true});
const files=['Art','NadalArt','DraftTeam','DriveInput','Gift','HolidayAbility','LooseGift','NadalFeatures','Race','RaceNadal','Sleigh','SleighContacts','SleighEdge','SnowTrack','GarageConfig','TrackFeature','FestiveAudio','WinterSounds','NetworkState','SnowEffects'];
for(const name of files){
 let s=await readFile(join(root,'Godot','Scripts',name+'.cs'),'utf8');
 s=s.replace('namespace SantaDrift;','namespace SantaDrift {')+'\n}\n';
 s=s.replaceAll('Math.Tau','(Math.PI*2)').replace('System.Array.Clear(_flakes);','System.Array.Clear(_flakes,0,_flakes.Length);');
 if(name==='SnowTrack')s=s.replace('public readonly record struct JumpSection(float Start, float Lip, float Rise, float Impulse);','public readonly struct JumpSection { public readonly float Start,Lip,Rise,Impulse;public JumpSection(float start,float lip,float rise,float impulse){Start=start;Lip=lip;Rise=rise;Impulse=impulse;} }');
 if(name==='DriveInput')s=s.replace(/public readonly record struct DriveInput\(float Steer,bool Throttle,bool Brake,bool Drift\)\s*\{/,'public readonly struct DriveInput { public readonly float Steer; public readonly bool Throttle,Brake,Drift; public DriveInput(float steer,bool throttle,bool brake,bool drift){Steer=steer;Throttle=throttle;Brake=brake;Drift=drift;}');
 if(name==='DriveInput')s=s.replace('public static DriveInput Keyboard()=>new(',`public static DriveInput FromButtons(bool left,bool right,bool throttle,bool brake,bool drift)=>new((right?1:0)-(left?1:0),throttle,brake,drift);
    public static DriveInput Keyboard()=>FromButtons(`).replace('(Input.IsPhysicalKeyPressed(Key.A)||Input.IsPhysicalKeyPressed(Key.Left)?1:0)-(Input.IsPhysicalKeyPressed(Key.D)||Input.IsPhysicalKeyPressed(Key.Right)?1:0),','Input.IsPhysicalKeyPressed(Key.A)||Input.IsPhysicalKeyPressed(Key.Left),Input.IsPhysicalKeyPressed(Key.D)||Input.IsPhysicalKeyPressed(Key.Right),');
 if(name==='Sleigh')s=s.replace('_sparkMaterial=Art.Material(TierColor(1),true);','_sparkMaterial=Art.Material(TierColor(1),true);_sparkMaterial.Unique=true;');
 if(name==='GarageConfig'){
  s=s.slice(0,s.indexOf('    public Error Save'))+`    public Error Save(string path="") {for(int i=0;i<Values.Length;i++)UnityEngine.PlayerPrefs.SetInt("SantaDrift.style."+i,Values[i]);UnityEngine.PlayerPrefs.Save();return Error.Ok;}
    public void Load(string path="") {for(int i=0;i<Values.Length;i++)Values[i]=Mathf.Clamp(UnityEngine.PlayerPrefs.GetInt("SantaDrift.style."+i,0),0,Options[i].Length-1);}
}\n}\n`;
 }
 if(name==='NetworkState'){
  s=s.replace('using System.Text.Json;','using UnityEngine;');
  s=s.replaceAll('public sealed class','[Serializable] public sealed class');
  const start=s.indexOf('public static class Wire'),end=s.indexOf('public partial class Sleigh',start);
  s=s.slice(0,start)+`public static class Wire {
  public static string Encode<T>(T value)=>JsonUtility.ToJson(value);
  public static T Decode<T>(string json,int limit=65536) where T:class {if(string.IsNullOrEmpty(json)||json.Length>limit)return null;try{return JsonUtility.FromJson<T>(json);}catch(ArgumentException){return null;}}
  public static float[] Pack(Vector3 p)=>new[]{p.X,p.Y,p.Z};public static Vector3 Unpack(float[] p)=>p is {Length:3}?new(p[0],p[1],p[2]):Vector3.Zero;
}\n\n`+s.slice(end);
  s=s.replace('using UnityEngine;','using JsonUtility = UnityEngine.JsonUtility;');
 }
 await writeFile(join(out,name+'.cs'),'// Migrated from Godot/Scripts/'+name+'.cs; Unity bridge in Port/.\n'+s);
}
console.log('Migrated '+files.length+' gameplay/art sources.');
