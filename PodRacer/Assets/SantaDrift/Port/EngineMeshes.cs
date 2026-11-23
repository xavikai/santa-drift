using System;
using System.Collections.Generic;
using System.Linq;
using U=UnityEngine;
namespace SantaDrift.Engine {
public class Mesh {public enum PrimitiveType{Triangles}public U.Mesh Native;public Vector3 NativeScale=Vector3.One;public StandardMaterial3D Material;public virtual void Prepare(){}}
public class PrimitiveMesh:Mesh {}
public class BoxMesh:PrimitiveMesh {public Vector3 Size=Vector3.One;static U.Mesh cube;public override void Prepare(){if(!cube){var go=U.GameObject.CreatePrimitive(U.PrimitiveType.Cube);cube=go.GetComponent<U.MeshFilter>().sharedMesh;if(U.Application.isPlaying)U.Object.Destroy(go);else U.Object.DestroyImmediate(go);}Native=cube;NativeScale=Size;}}
public class SphereMesh:PrimitiveMesh {public float Radius=.5f,Height=1;public int RadialSegments=12,Rings=6;static Dictionary<string,U.Mesh> cache=new();public override void Prepare(){string key=$"{RadialSegments}:{Rings}";if(!cache.TryGetValue(key,out Native)||!Native){
 var v=new List<U.Vector3>();var t=new List<int>();int sides=Math.Max(4,RadialSegments),rows=Math.Max(3,Rings);
 for(int y=0;y<=rows;y++)for(int x=0;x<=sides;x++){float a=x*Mathf.Tau/sides,b=y*Mathf.Pi/rows;v.Add(new U.Vector3(Mathf.Sin(b)*Mathf.Cos(a),Mathf.Cos(b),Mathf.Sin(b)*Mathf.Sin(a)));}
 for(int y=0;y<rows;y++)for(int x=0;x<sides;x++){int a=y*(sides+1)+x,b=a+sides+1;t.AddRange(new[]{a,a+1,b,a+1,b+1,b});}
 Native=new U.Mesh();Native.SetVertices(v);Native.SetTriangles(t,0);Native.RecalculateNormals();cache[key]=Native;}NativeScale=new(Radius,Height*.5f,Radius);}}
public class CylinderMesh:PrimitiveMesh {public float TopRadius=.5f,BottomRadius=.5f,Height=1;public int RadialSegments=10;static Dictionary<string,U.Mesh> cache=new();public override void Prepare(){float radius=Math.Max(BottomRadius,.0001f),ratio=TopRadius/radius;string key=$"{ratio}:{RadialSegments}";if(!cache.TryGetValue(key,out Native)||!Native){
 var v=new List<U.Vector3>();var t=new List<int>();for(int i=0;i<RadialSegments;i++){
 float a=i*Mathf.Tau/RadialSegments,b=(i+1)*Mathf.Tau/RadialSegments;int k=v.Count;
 v.AddRange(new[]{new U.Vector3(Mathf.Sin(a),-.5f,Mathf.Cos(a)),new U.Vector3(Mathf.Sin(a)*ratio,.5f,Mathf.Cos(a)*ratio),new U.Vector3(Mathf.Sin(b),-.5f,Mathf.Cos(b)),new U.Vector3(Mathf.Sin(b)*ratio,.5f,Mathf.Cos(b)*ratio),new U.Vector3(0,-.5f,0),new U.Vector3(0,.5f,0)});
 t.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3,k+4,k,k+2,k+5,k+3,k+1});}
 for(int j=0;j<t.Count;j+=3){int swap=t[j+1];t[j+1]=t[j+2];t[j+2]=swap;}Native=new U.Mesh();Native.SetVertices(v);Native.SetTriangles(t,0);Native.RecalculateNormals();cache[key]=Native;}NativeScale=new(radius,Height,radius);}}
public class TorusMesh:PrimitiveMesh {public float InnerRadius=.4f,OuterRadius=.5f;public int Rings=24,RingSegments=6;public override void Prepare(){if(Native)return;var v=new List<U.Vector3>();var t=new List<int>();float r=(InnerRadius+OuterRadius)*.5f,w=(OuterRadius-InnerRadius)*.5f;for(int i=0;i<=Rings;i++)for(int j=0;j<=RingSegments;j++){float a=i*Mathf.Tau/Rings,b=j*Mathf.Tau/RingSegments;v.Add(new U.Vector3(Mathf.Sin(a)*(r+w*Mathf.Cos(b)),w*Mathf.Sin(b),Mathf.Cos(a)*(r+w*Mathf.Cos(b))));}for(int i=0;i<Rings;i++)for(int j=0;j<RingSegments;j++){int a=i*(RingSegments+1)+j,b=a+RingSegments+1;t.AddRange(new[]{a,b,a+1,a+1,b,b+1});}Native=new U.Mesh();Native.SetVertices(v);Native.SetTriangles(t,0);Native.RecalculateNormals();}}
public class SurfaceTool {readonly List<U.Vector3> v=new(),normals=new();Vector3 normal=Vector3.Up;public void Begin(Mesh.PrimitiveType type){}public void SetNormal(Vector3 n){normal=n;}public void AddVertex(Vector3 p){v.Add(p);normals.Add(normal);}public Mesh Commit(){var m=new U.Mesh {indexFormat=U.Rendering.IndexFormat.UInt32};m.SetVertices(v);var triangles=Enumerable.Range(0,v.Count).ToArray();for(int i=0;i<triangles.Length;i+=3){triangles[i+1]=i+2;triangles[i+2]=i+1;}m.SetTriangles(triangles,0);m.SetNormals(normals);m.RecalculateBounds();return new Mesh {Native=m};}}
public class MeshInstance3D:GeometryInstance3D {
 readonly U.Transform visual;readonly U.MeshFilter filter;readonly U.MeshRenderer renderer;Mesh mesh;StandardMaterial3D mat;
 public MeshInstance3D(){var go=new U.GameObject("Mesh");visual=go.transform;visual.SetParent(Go.transform,false);filter=go.AddComponent<U.MeshFilter>();renderer=go.AddComponent<U.MeshRenderer>();}
 public Mesh Mesh{get=>mesh;set{mesh=value;if(value==null)return;value.Prepare();filter.sharedMesh=value.Native;visual.localScale=value.NativeScale;if(value.Material!=null)MaterialOverride=value.Material;}}
 public StandardMaterial3D MaterialOverride{get=>mat;set{mat=value;renderer.sharedMaterial=value?.Native;}}
}
public class MultiMesh {public enum TransformFormatEnum{Transform3D}public TransformFormatEnum TransformFormat;public bool UseColors;public Mesh Mesh;public int InstanceCount;public readonly Dictionary<int,Transform3D> Instances=new();public void SetInstanceTransform(int i,Transform3D t){if(t.Basis.X.LengthSquared()<.00001f)Instances.Remove(i);else Instances[i]=t;}public void SetInstanceColor(int i,Color c){} }
public class MultiMeshInstance3D:GeometryInstance3D {
 public MultiMesh Multimesh;static readonly U.Matrix4x4[] matrices=new U.Matrix4x4[1023];
 public override void _Process(double dt){if(Multimesh?.Mesh==null||Multimesh.Instances.Count==0)return;var mesh=Multimesh.Mesh;mesh.Prepare();int count=0;foreach(var pair in Multimesh.Instances){var t=pair.Value;U.Vector3 size=new(t.Basis.X.Length()*mesh.NativeScale.X,t.Basis.Y.Length()*mesh.NativeScale.Y,t.Basis.Z.Length()*mesh.NativeScale.Z);matrices[count++]=U.Matrix4x4.TRS(t.Origin,t.Basis.Rotation,size);if(count==1023){Draw(count);count=0;}}if(count>0)Draw(count);}
 void Draw(int count)=>U.Graphics.DrawMeshInstanced(Multimesh.Mesh.Native,0,Multimesh.Mesh.Material.Native,matrices,count,null,U.Rendering.ShadowCastingMode.Off,false);
}
public static class StaticWorldBatch
{
    public static void Combine(Node root, U.Transform animated)
    {
        var inverse = root.Go.transform.worldToLocalMatrix;
        var sources = (from filter in root.Go.GetComponentsInChildren<U.MeshFilter>()
                       let renderer = filter.GetComponent<U.MeshRenderer>()
                       let mesh = filter.sharedMesh
                       let transform = inverse * filter.transform.localToWorldMatrix
                       where renderer && renderer.enabled && mesh && mesh.isReadable && transform.determinant > 0
                          && (!animated || !filter.transform.IsChildOf(animated))
                       let materials = renderer.sharedMaterials
                       where mesh.subMeshCount == materials.Length && materials.All(material => material && material.renderQueue < (int)U.Rendering.RenderQueue.Transparent)
                       select (renderer, mesh, transform, materials)).ToArray();

        var groups = from source in sources
                     from index in Enumerable.Range(0, source.materials.Length)
                     let shadows = SantaDrift.Race.LowPower ? U.Rendering.ShadowCastingMode.Off : source.renderer.shadowCastingMode
                     group new U.CombineInstance { mesh = source.mesh, subMeshIndex = index, transform = source.transform }
                     by (material: source.materials[index], shadows);

        var batch = new WorldBatch { Name = "Decorat agrupat" };
        root.AddChild(batch);
        foreach (var group in groups)
        {
            var mesh = new U.Mesh { indexFormat = U.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(group.ToArray(), true, true);
            var go = new U.GameObject(group.Key.material.name);
            go.transform.SetParent(batch.Go.transform, false);
            go.AddComponent<U.MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<U.MeshRenderer>();
            renderer.sharedMaterial = group.Key.material;
            renderer.shadowCastingMode = group.Key.shadows;
        }
        foreach (var source in sources) source.renderer.enabled = false;
    }

    sealed class WorldBatch : Node3D
    {
        public override void _ExitTree()
        {
            foreach (var filter in Go.GetComponentsInChildren<U.MeshFilter>())
                if (filter.sharedMesh)
                {
                    if (U.Application.isPlaying) U.Object.Destroy(filter.sharedMesh);
                    else U.Object.DestroyImmediate(filter.sharedMesh);
                }
        }
    }
}
}
