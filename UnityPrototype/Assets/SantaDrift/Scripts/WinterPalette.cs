using UnityEngine;

namespace SantaDrift.UnityDemo
{
    public sealed class WinterPalette : ScriptableObject
    {
        public Material Snow,Road,Red,Gold,Pine,Wood,Dark,Skin,Ice,White,Teal,Purple,Orange,Mountain,Particle;
        public AudioClip Bell,Throw,Hit,Boost;
    }
    public static class WinterArt
    {
        public static GameObject Shape(Transform parent,string name,PrimitiveType type,Vector3 p,Vector3 scale,Material material)
        {
            GameObject go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;
            var collider=go.GetComponent<Collider>();if(collider)Kill(collider);
            return go;
        }
        public static GameObject Box(Transform p,string name,Vector3 at,Vector3 size,Material m)=>Shape(p,name,PrimitiveType.Cube,at,size,m);
        public static GameObject Ball(Transform p,string name,Vector3 at,Vector3 size,Material m)=>Shape(p,name,PrimitiveType.Sphere,at,size,m);
        public static void Kill(Object obj){if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);}
        public static void Rod(Transform parent,Vector3 a,Vector3 b,float width,Material material)
        {
            var rod=Box(parent,"Rein",(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),material);
            rod.transform.localRotation=Quaternion.LookRotation((b-a).normalized);
        }
        public static Transform Present(Transform parent,Vector3 at,float size,Material paint,WinterPalette palette)
        {
            var root=new GameObject("Present").transform;root.SetParent(parent,false);root.localPosition=at;
            Box(root,"Wrapping",Vector3.zero,Vector3.one*size,paint);
            Box(root,"Ribbon A",Vector3.zero,new Vector3(size*1.02f,size*1.02f,size*.15f),palette.Gold);
            Box(root,"Ribbon B",Vector3.zero,new Vector3(size*.15f,size*1.03f,size*1.03f),palette.Gold);
            Ball(root,"Bow",new Vector3(0,size*.59f,0),new Vector3(.42f,.12f,.25f)*size,palette.Gold);
            return root;
        }
        public static Mesh ConeMesh()
        {
            const int n=10;var v=new Vector3[n*3];var t=new int[v.Length];
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n,b=(i+1)*Mathf.PI*2/n;
                v[i*3]=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));v[i*3+1]=Vector3.up;v[i*3+2]=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                t[i*3]=i*3;t[i*3+1]=i*3+2;t[i*3+2]=i*3+1;
            }
            Mesh mesh=new Mesh {vertices=v,triangles=t};mesh.RecalculateNormals();return mesh;
        }
        public static GameObject MeshObject(Transform parent,string name,Mesh mesh,Vector3 at,Vector3 scale,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=at;go.transform.localScale=scale;
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
        }
    }
}
