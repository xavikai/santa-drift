using System;
using System.Collections.Generic;
using System.Linq;
using U=UnityEngine;
namespace SantaDrift.Engine {
public class Node {
 public readonly U.GameObject Go;protected readonly List<Node> children=new();public Node Parent;bool ready;static readonly HashSet<Node> processors=new();static readonly List<Node> processBuffer=new();
 public Node(){Go=new U.GameObject(GetType().Name);}public string Name{get=>Go.name;set=>Go.name=value;}
 public void AddChild(Node n){n.Parent=this;n.Go.transform.SetParent(Go.transform,false);children.Add(n);n.Enter();}
 public void Enter(){if(ready)return;ready=true;if(GetType().GetMethod(nameof(_Process)).DeclaringType!=typeof(Node))processors.Add(this);_Ready();}
 public void RemoveChild(Node n){children.Remove(n);n.Parent=null;if(n.Go)n.Go.transform.SetParent(null);}
 public Node[] GetChildren()=>children.Where(n=>n.Go).ToArray();public int GetChildCount()=>GetChildren().Length;public T GetChild<T>(int i) where T:Node=>(T)GetChildren()[i];
 public T GetParent<T>() where T:Node=>(T)Parent;
 public virtual void _Ready(){}public virtual void _ExitTree(){}public virtual void _Process(double dt){}public virtual void _PhysicsProcess(double dt){}public virtual void _UnhandledInput(InputEvent e){}
 public void Process(double dt){processBuffer.Clear();processBuffer.AddRange(processors);foreach(var n in processBuffer)if(n.Go&&n.Go.activeInHierarchy)n._Process(dt);}
 public void QueueFree(){processors.Remove(this);_ExitTree();foreach(var c in children.ToArray())c.QueueFree();children.Clear();Parent?.children.Remove(this);if(Go){Go.SetActive(false);if(U.Application.isPlaying)U.Object.Destroy(Go);else U.Object.DestroyImmediate(Go);}}
}
public class Node3D:Node {
 public Vector3 Position{get=>Go.transform.localPosition;set=>Go.transform.localPosition=value;}public Vector3 GlobalPosition{get=>Go.transform.position;set=>Go.transform.position=value;}
 public Vector3 Scale{get=>Go.transform.localScale;set=>Go.transform.localScale=value;}
 public Vector3 Rotation{get=>Go.transform.localEulerAngles*U.Mathf.Deg2Rad;set=>Go.transform.localRotation=U.Quaternion.Euler((U.Vector3)value*U.Mathf.Rad2Deg);}
 public Vector3 RotationDegrees{get=>Go.transform.localEulerAngles;set=>Go.transform.localEulerAngles=value;}
 public Basis Basis{get{var q=Go.transform.localRotation;return new(q*U.Vector3.right,q*U.Vector3.up,q*U.Vector3.forward);}set=>Go.transform.localRotation=value.Rotation;}
 public bool Visible{get=>Go.activeSelf;set=>Go.SetActive(value);}public Vector3 ToGlobal(Vector3 p)=>Go.transform.TransformPoint(p);public Vector3 ToLocal(Vector3 p)=>Go.transform.InverseTransformPoint(p);
 public virtual void LookAt(Vector3 target,Vector3? up=null){var d=(U.Vector3)target-Go.transform.position;if(d.sqrMagnitude>.000001f)Go.transform.rotation=U.Quaternion.LookRotation(-d,up??Vector3.Up);}
 public void RotateY(float a)=>Go.transform.Rotate(U.Vector3.up,a*U.Mathf.Rad2Deg,U.Space.Self);public void RotateX(float a)=>Go.transform.Rotate(U.Vector3.right,a*U.Mathf.Rad2Deg,U.Space.Self);
}
public class Camera3D:Node3D {
 public readonly U.Camera Camera;public Camera3D(){Camera=Go.AddComponent<U.Camera>();Go.AddComponent<U.AudioListener>();Camera.nearClipPlane=.15f;Camera.clearFlags=U.CameraClearFlags.SolidColor;Camera.backgroundColor=new U.Color(.3f,.42f,.62f);}
 public float Fov{get=>Camera.fieldOfView;set=>Camera.fieldOfView=value;}public float Far{get=>Camera.farClipPlane;set=>Camera.farClipPlane=value;}public bool Current{set=>Camera.enabled=value;}
 public override void LookAt(Vector3 target,Vector3? up=null){var d=(U.Vector3)target-Go.transform.position;if(d.sqrMagnitude>.000001f)Go.transform.rotation=U.Quaternion.LookRotation(d,up??Vector3.Up);}
}
public class CanvasLayer:Node {}public class GeometryInstance3D:Node3D {public enum ShadowCastingSetting{Off,On}public ShadowCastingSetting CastShadow{set{var r=Go.GetComponentInChildren<U.Renderer>();if(r)r.shadowCastingMode=value==ShadowCastingSetting.Off?U.Rendering.ShadowCastingMode.Off:U.Rendering.ShadowCastingMode.On;}}}
public class Label3D:Node3D {
 readonly U.TextMesh text;public Label3D(){var label=new U.GameObject("Text");label.transform.SetParent(Go.transform,false);label.transform.localRotation=U.Quaternion.Euler(0,180,0);text=label.AddComponent<U.TextMesh>();text.anchor=U.TextAnchor.MiddleCenter;text.alignment=U.TextAlignment.Center;text.font=U.Resources.GetBuiltinResource<U.Font>("LegacyRuntime.ttf");text.GetComponent<U.MeshRenderer>().sharedMaterial=text.font.material;}
 public string Text{get=>text.text;set=>text.text=value;}public int FontSize{set=>text.fontSize=value;}public float PixelSize{set=>text.characterSize=value*10;}public Color Modulate{set=>text.color=value;}// Rètols flotants d'ajuda sobre els elements del circuit: amagats si ShowHints és fals.
 public static bool ShowHints=false;public bool Hint{set{if(value&&!ShowHints)Go.SetActive(false);}}
 public int OutlineSize{set{}}public bool NoDepthTest{set{}}BaseMaterial3D.BillboardModeEnum billboard;public BaseMaterial3D.BillboardModeEnum Billboard{get=>billboard;set{billboard=value;text.transform.localRotation=value==BaseMaterial3D.BillboardModeEnum.Enabled?U.Quaternion.identity:U.Quaternion.Euler(0,180,0);}}
 public override void _Process(double dt){if(Billboard==BaseMaterial3D.BillboardModeEnum.Enabled&&U.Camera.main)Go.transform.rotation=U.Camera.main.transform.rotation;}
}
public class BaseMaterial3D {public enum CullModeEnum{Back,Disabled}public enum TransparencyEnum{Disabled,Alpha}public enum ShadingModeEnum{PerPixel,Unshaded}public enum BillboardModeEnum{Disabled,Enabled}}
public class StandardMaterial3D:BaseMaterial3D {
 static readonly Dictionary<string,U.Material> cache=new();U.Material native;Color color=Colors.White,emission;float energy;public bool Unique;
 public Color AlbedoColor{get=>color;set{color=value;if(native)native.SetColor("_BaseColor",value);}}public Color Emission{get=>emission;set{emission=value;UpdateEmission();}}public float EmissionEnergyMultiplier{get=>energy;set{energy=value;UpdateEmission();}}
 public bool EmissionEnabled;public float Roughness;public bool VertexColorUseAsAlbedo;public ShadingModeEnum ShadingMode;public TransparencyEnum Transparency;public CullModeEnum CullMode;
 void UpdateEmission(){if(native&&EmissionEnabled)native.SetColor("_EmissionColor",(U.Color)emission*energy);}
 public U.Material Native{get{if(native)return native;string key=$"{color.GetHashCode()}:{EmissionEnabled}:{Transparency}:{CullMode}";if(!Unique&&cache.TryGetValue(key,out native)&&native)return native;
 native=new U.Material(U.Shader.Find("Universal Render Pipeline/Simple Lit"));native.name=key;native.enableInstancing=true;native.SetColor("_BaseColor",color);native.SetFloat("_Smoothness",1-Roughness);native.SetInt("_Cull",CullMode==CullModeEnum.Disabled?0:2);
 if(EmissionEnabled){native.EnableKeyword("_EMISSION");UpdateEmission();}if(Transparency==TransparencyEnum.Alpha){native.SetFloat("_Surface",1);native.SetFloat("_Blend",0);native.SetInt("_SrcBlend",5);native.SetInt("_DstBlend",10);native.SetInt("_ZWrite",0);native.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");native.renderQueue=3000;}
 if(!Unique)cache[key]=native;return native;}}
}
public class AudioStreamWav:IDisposable {public enum FormatEnum{Format16Bits}public enum LoopModeEnum{Disabled,Forward}public FormatEnum Format;public int MixRate,LoopBegin,LoopEnd;public bool Stereo;public byte[] Data;public LoopModeEnum LoopMode;U.AudioClip clip;
 public U.AudioClip Clip{get{if(clip)return clip;var samples=new float[Data.Length/2];for(int i=0;i<samples.Length;i++)samples[i]=(short)(Data[2*i]|Data[2*i+1]<<8)/32768f;clip=U.AudioClip.Create("Santa Drift original audio",samples.Length,1,MixRate,false);clip.SetData(samples,0);return clip;}}public void Dispose(){if(clip){if(U.Application.isPlaying)U.Object.Destroy(clip);else U.Object.DestroyImmediate(clip);}}}
public class AudioStreamPlayer:Node {readonly U.AudioSource audio;AudioStreamWav stream;bool paused;public AudioStreamPlayer(){audio=Go.AddComponent<U.AudioSource>();audio.playOnAwake=false;}public AudioStreamWav Stream{get=>stream;set{stream=value;audio.clip=value?.Clip;audio.loop=value?.LoopMode==AudioStreamWav.LoopModeEnum.Forward;}}public bool Playing=>audio.isPlaying;public float VolumeDb{set=>audio.volume=U.Mathf.Pow(10,value/20);}public float PitchScale{set=>audio.pitch=value;}public bool StreamPaused{set{if(paused==value)return;paused=value;if(value)audio.Pause();else audio.UnPause();}}public void Play()=>audio.Play();public void Stop()=>audio.Stop();}
}

