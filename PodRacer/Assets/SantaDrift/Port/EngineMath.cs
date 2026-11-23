// Compatibility vocabulary for the migrated gameplay. All rendering and input run in Unity.
using U = UnityEngine;
using System;
namespace SantaDrift.Engine {
public struct Vector3 {
 public float X,Y,Z; public Vector3(float x,float y,float z){X=x;Y=y;Z=z;}
 public static Vector3 Zero=>new(0,0,0);public static Vector3 One=>new(1,1,1);public static Vector3 Up=>new(0,1,0);public static Vector3 Down=>new(0,-1,0);public static Vector3 Right=>new(1,0,0);public static Vector3 Forward=>new(0,0,-1);
 public float Length()=>((U.Vector3)this).magnitude;public float LengthSquared()=>((U.Vector3)this).sqrMagnitude;
 public Vector3 Normalized()=>((U.Vector3)this).normalized;public float Dot(Vector3 b)=>U.Vector3.Dot(this,b);public Vector3 Cross(Vector3 b)=>U.Vector3.Cross(this,b);
 public float DistanceTo(Vector3 b)=>(this-b).Length();public Vector3 Lerp(Vector3 b,float t)=>U.Vector3.LerpUnclamped(this,b,t);
 public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);public static Vector3 operator -(Vector3 a)=>a*-1;
 public static Vector3 operator *(Vector3 a,float b)=>new(a.X*b,a.Y*b,a.Z*b);public static Vector3 operator *(float b,Vector3 a)=>a*b;public static Vector3 operator /(Vector3 a,float b)=>a*(1/b);
 public static implicit operator U.Vector3(Vector3 p)=>new(p.X,p.Y,p.Z);public static implicit operator Vector3(U.Vector3 p)=>new(p.x,p.y,p.z);
}
public struct Vector2 {public float X,Y;public Vector2(float x,float y){X=x;Y=y;}public float Length()=>U.Mathf.Sqrt(X*X+Y*Y);public float Dot(Vector2 b)=>X*b.X+Y*b.Y;public static Vector2 operator -(Vector2 a,Vector2 b)=>new(a.X-b.X,a.Y-b.Y);public static Vector2 operator +(Vector2 a,Vector2 b)=>new(a.X+b.X,a.Y+b.Y);public static Vector2 operator *(Vector2 a,float b)=>new(a.X*b,a.Y*b);}
public struct Color {
 public float R,G,B,A;public Color(float r,float g,float b,float a=1){R=r;G=g;B=b;A=a;}public Color(string hex){U.ColorUtility.TryParseHtmlString("#"+hex.TrimStart('#'),out var c);R=c.r;G=c.g;B=c.b;A=c.a;}
 public static implicit operator U.Color(Color c)=>new(c.R,c.G,c.B,c.A);public static implicit operator Color(U.Color c)=>new(c.r,c.g,c.b,c.a);
 public static bool operator ==(Color a,Color b)=>a.R==b.R&&a.G==b.G&&a.B==b.B&&a.A==b.A;public static bool operator !=(Color a,Color b)=>!(a==b);public override bool Equals(object o)=>o is Color c&&this==c;public override int GetHashCode()=>HashCode.Combine(R,G,B,A);
}
public static class Colors {public static Color White=>new(1,1,1);}
public struct Basis {
 public Vector3 X,Y,Z;public Basis(Vector3 x,Vector3 y,Vector3 z){X=x;Y=y;Z=z;}public static Basis Identity=>new(Vector3.Right,Vector3.Up,new(0,0,1));
 public Basis Scaled(Vector3 s)=>new(X*s.X,Y*s.Y,Z*s.Z);public U.Quaternion Rotation=>Z.LengthSquared()<.00001f?U.Quaternion.identity:U.Quaternion.LookRotation(Z,Y);
}
public struct Transform3D {public Basis Basis;public Vector3 Origin;public Transform3D(Basis basis,Vector3 origin){Basis=basis;Origin=origin;}}
public static class Mathf {
 public const float Pi=U.Mathf.PI,Tau=Pi*2;public static float Sin(float f)=>U.Mathf.Sin(f);public static float Cos(float f)=>U.Mathf.Cos(f);public static float Tan(float f)=>U.Mathf.Tan(f);public static float Atan(float f)=>U.Mathf.Atan(f);public static float Atan2(float y,float x)=>U.Mathf.Atan2(y,x);public static float Exp(float f)=>U.Mathf.Exp(f);public static float Pow(float a,float b)=>U.Mathf.Pow(a,b);
 public static float Abs(float f)=>U.Mathf.Abs(f);public static float Sign(float f)=>U.Mathf.Sign(f);public static float Max(float a,float b)=>U.Mathf.Max(a,b);public static int Max(int a,int b)=>Math.Max(a,b);public static float Min(float a,float b)=>U.Mathf.Min(a,b);public static int Min(int a,int b)=>Math.Min(a,b);
 public static float Clamp(float f,float a,float b)=>U.Mathf.Clamp(f,a,b);public static int Clamp(int f,int a,int b)=>U.Mathf.Clamp(f,a,b);
 public static float Lerp(float a,float b,float t)=>U.Mathf.LerpUnclamped(a,b,t);public static float LerpAngle(float a,float b,float t)=>a+AngleDifference(a,b)*t;public static float AngleDifference(float a,float b)=>U.Mathf.DeltaAngle(a*U.Mathf.Rad2Deg,b*U.Mathf.Rad2Deg)*U.Mathf.Deg2Rad;
 public static float MoveToward(float a,float b,float t)=>U.Mathf.MoveTowards(a,b,t);public static float SmoothStep(float a,float b,float t)=>U.Mathf.SmoothStep(0,1,U.Mathf.InverseLerp(a,b,t));public static float DegToRad(float f)=>f*U.Mathf.Deg2Rad;
 public static float PosMod(float a,float b)=>U.Mathf.Repeat(a,b);public static int PosMod(int a,int b)=>(a%b+b)%b;public static int FloorToInt(float f)=>U.Mathf.FloorToInt(f);public static int CeilToInt(float f)=>U.Mathf.CeilToInt(f);public static int RoundToInt(float f)=>U.Mathf.RoundToInt(f);public static float LinearToDb(float f)=>20*U.Mathf.Log10(f);
}
public class RandomNumberGenerator {System.Random rng=new(241225);public ulong Seed{set{rng=new System.Random((int)value);}}public float Randf()=>(float)rng.NextDouble();public float RandfRange(float a,float b)=>a+(b-a)*Randf();}
public static class GD {public static float Randf()=>U.Random.value;public static int RandRange(int a,int b)=>U.Random.Range(a,b+1);public static void Print(object s)=>U.Debug.Log(s);public static void PushWarning(object s)=>U.Debug.LogWarning(s);}
public static class Time {public static ulong GetTicksMsec()=>(ulong)(U.Time.realtimeSinceStartupAsDouble*1000);}
public enum Key {A,D,W,S,Left,Right,Up,Down,Space,Enter,Escape,E,F,R,C,V,M,N,Equal,Plus,Minus,Q,J,K,L,Shift}
public static class Input {
 // Keys held by the on-screen touch controls; read exactly like physical keys.
 public static readonly System.Collections.Generic.HashSet<Key> Virtual=new();
 // Analog steering from the phone's tilt (-1 left, +1 right); keys take priority.
 public static float VirtualSteer;
 // Controls tàctils: barra d'alçada del vol (0..1), o -1 si no es fa servir.
 public static bool Touch; public static float VirtualAltitude=-1;
 public static bool IsPhysicalKeyPressed(Key k)=>Virtual.Contains(k)||U.Input.GetKey(Code(k))||(k==Key.Shift&&U.Input.GetKey(U.KeyCode.RightShift));public static U.KeyCode Code(Key k)=>k switch{Key.Left=>U.KeyCode.LeftArrow,Key.Right=>U.KeyCode.RightArrow,Key.Up=>U.KeyCode.UpArrow,Key.Down=>U.KeyCode.DownArrow,Key.Enter=>U.KeyCode.Return,Key.Equal=>U.KeyCode.Equals,Key.Plus=>U.KeyCode.KeypadPlus,Key.Minus=>U.KeyCode.Minus,Key.Shift=>U.KeyCode.LeftShift,_=>Enum.TryParse<U.KeyCode>(k.ToString(),out var c)?c:U.KeyCode.None};}
public class InputEvent {}public class InputEventKey:InputEvent {public Key PhysicalKeycode;public bool Pressed=true,Echo;}
public enum Error {Ok,Failed,InvalidParameter}
public static class EngineObject {public static bool IsInstanceValid(Node n)=>n!=null&&n.Go;}
}
