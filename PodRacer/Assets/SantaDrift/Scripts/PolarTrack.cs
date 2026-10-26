using UnityEngine;

namespace SantaDrift.UnityDemo
{
    public sealed class PolarTrack
    {
        public const float HalfWidth=10.5f;
        public const int Samples=360;
        private readonly Vector3[] knots={
            new Vector3(0,0,-70),new Vector3(42,0,-67),new Vector3(70,1,-42),new Vector3(76,3,0),
            new Vector3(61,4,35),new Vector3(32,2,67),new Vector3(-8,0,73),new Vector3(-48,1,62),
            new Vector3(-73,3,30),new Vector3(-77,4,-9),new Vector3(-61,2,-40),new Vector3(-32,0,-65)
        };
        public readonly Vector3[] Centers=new Vector3[Samples];
        public readonly float[] Distances=new float[Samples+1];
        public float Length=>Distances[Samples];
        public PolarTrack()
        {
            for(int i=0;i<Samples;i++)Centers[i]=Point((float)i/Samples);
            for(int i=1;i<=Samples;i++)Distances[i]=Distances[i-1]+Vector3.Distance(Centers[i-1],Centers[i%Samples]);
        }
        public Vector3 Point(float t)
        {
            float f=Mathf.Repeat(t,1)*knots.Length;int i=Mathf.FloorToInt(f);float u=f-i;int n=knots.Length;
            Vector3 a=knots[(i+n-1)%n],b=knots[i%n],c=knots[(i+1)%n],d=knots[(i+2)%n];
            return .5f*(2*b+(-a+c)*u+(2*a-5*b+4*c-d)*u*u+(-a+3*b-3*c+d)*u*u*u);
        }
        public Vector3 Forward(float t)=>(Point(t+.0005f)-Point(t-.0005f)).normalized;
        public Vector3 Right(float t)=>Vector3.Cross(Vector3.up,Forward(t)).normalized;
        public Quaternion Rotation(float t)=>Quaternion.LookRotation(Forward(t),Vector3.up);
        public Vector3 Surface(float t,float lane=0)=>Point(t)+Right(t)*lane;
        public float Nearest(Vector3 p)
        {
            float best=float.MaxValue;int index=0;
            for(int i=0;i<Samples;i++)
            {
                Vector3 d=Centers[i]-p;d.y=0;
                if(d.sqrMagnitude<best){best=d.sqrMagnitude;index=i;}
            }
            Vector3 from=Centers[(index+Samples-1)%Samples],to=Centers[(index+1)%Samples];
            Vector3 line=to-from,offset=p-from;line.y=offset.y=0;
            float u=Mathf.Clamp01(Vector3.Dot(offset,line)/Mathf.Max(.0001f,line.sqrMagnitude));
            return Mathf.Repeat((index-1+2*u)/Samples,1);
        }
        public float Lane(Vector3 p,float t)=>Vector3.Dot(p-Point(t),Right(t));
        public Vector3 Ground(Vector3 p){p.y=Point(Nearest(p)).y;return p;}
        public float Advance(float t,float metres)
        {
            float derivative=(Point(t+.0001f)-Point(t)).magnitude/.0001f;
            return Mathf.Repeat(t+metres/Mathf.Max(derivative,1),1);
        }
        public Mesh RoadMesh()
        {
            Vector3[] v=new Vector3[(Samples+1)*2];Vector2[] uv=new Vector2[v.Length];int[] tris=new int[Samples*6];
            for(int i=0;i<=Samples;i++)
            {
                float t=(float)i/Samples;v[i*2]=Surface(t,-HalfWidth);v[i*2+1]=Surface(t,HalfWidth);
                uv[i*2]=new Vector2(0,i*.1f);uv[i*2+1]=new Vector2(1,i*.1f);
                if(i==Samples)continue;int k=i*2,j=i*6;
                tris[j]=k;tris[j+1]=k+2;tris[j+2]=k+1;tris[j+3]=k+1;tris[j+4]=k+2;tris[j+5]=k+3;
            }
            Mesh mesh=new Mesh {name="Polar Sprint snow road",vertices=v,uv=uv,triangles=tris};mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
    public readonly struct DriveControl
    {
        public readonly float Steer;public readonly bool Accelerate,Brake,Drift;
        public DriveControl(float steer,bool accelerate,bool brake,bool drift){Steer=steer;Accelerate=accelerate;Brake=brake;Drift=drift;}
        public static DriveControl Keyboard()=>new DriveControl((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow),Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow),Input.GetKey(KeyCode.Space));
    }
}
