using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using System.Linq;

namespace SantaDrift.UnityDemo
{
    public static class WinterWorld
    {
        public static void Build(Transform parent,PolarTrack track,WinterPalette p)
        {
            var raw=new GameObject("Scenery sources").transform;raw.SetParent(parent,false);
            Mesh cone=WinterArt.ConeMesh();
            WinterArt.Box(raw,"Snowfield",new Vector3(0,-.55f,0),new Vector3(650,1,650),p.Snow);
            WinterArt.MeshObject(raw,"Frozen road",track.RoadMesh(),Vector3.up*.035f,Vector3.one,p.Road);
            for(int i=0;i<150;i++)
            {
                float t=(float)i/150;
                foreach(float side in new[]{-1f,1f})
                {
                    Vector3 pos=track.Surface(t,side*(PolarTrack.HalfWidth+1.1f));
                    var bank=WinterArt.Ball(raw,"Soft snowbank",pos,new Vector3(2.8f,.85f,3.6f),p.Snow);bank.transform.rotation=track.Rotation(t);
                    if(i%3==0)
                    {
                        WinterArt.Box(raw,"Candy marker",pos+Vector3.up*.85f,new Vector3(.14f,1.7f,.14f),i%2==0?p.Red:p.White);
                        WinterArt.Ball(raw,"Golden lamp",pos+Vector3.up*1.75f,Vector3.one*.3f,p.Gold);
                    }
                }
                if(i%5==0)
                {
                    var dash=WinterArt.Box(raw,"Center dash",track.Surface(t)+Vector3.up*.08f,new Vector3(.16f,.025f,2.2f),p.White);dash.transform.rotation=track.Rotation(t);
                }
            }
            Random.InitState(1225);
            for(int i=0;i<140;i++)
            {
                Vector3 pos=new Vector3(Random.Range(-130,130),0,Random.Range(-130,130));
                Vector3 delta=pos-track.Point(track.Nearest(pos));delta.y=0;if(delta.magnitude<PolarTrack.HalfWidth+7)continue;
                Tree(raw,pos,Random.Range(.85f,1.65f),p,cone);
            }
            for(int i=0;i<9;i++)
            {
                float t=.36f+i*.034f;Vector3 pos=track.Surface(t,-PolarTrack.HalfWidth-10);
                var house=new GameObject("Warm chalet").transform;house.SetParent(raw,false);house.position=pos;house.rotation=track.Rotation(t);
                WinterArt.Box(house,"Walls",new Vector3(0,1.6f,0),new Vector3(4.5f,3.2f,4),i%2==0?p.Red:p.Teal);
                WinterArt.MeshObject(house,"Snow roof",cone,new Vector3(0,3.1f,0),new Vector3(3.5f,2.4f,3.5f),p.White);
                WinterArt.Box(house,"Door",new Vector3(0,.9f,-2.03f),new Vector3(.9f,1.8f,.06f),p.Wood);
                foreach(float x in new[]{-1.25f,1.25f})WinterArt.Box(house,"Warm window",new Vector3(x,1.8f,-2.04f),new Vector3(.75f,.85f,.07f),p.Gold);
            }
            Tree(raw,new Vector3(-5,0,5),3.6f,p,cone);
            for(int ring=0;ring<3;ring++)for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;float r=4.7f-ring*1.2f;
                WinterArt.Ball(raw,"Tree ornament",new Vector3(-5+Mathf.Sin(a)*r,4.8f+ring*2.7f,5+Mathf.Cos(a)*r),Vector3.one*.48f,i%2==0?p.Red:p.Gold);
            }
            WinterArt.Ball(raw,"Christmas star",new Vector3(-5,15.5f,5),new Vector3(1,1.4f,1),p.Gold);
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI*2/14;Vector3 pos=new Vector3(Mathf.Sin(a)*255,0,Mathf.Cos(a)*255);
                WinterArt.MeshObject(raw,"Distant mountain",cone,pos,new Vector3(34,48+i%3*10,34),p.Mountain);
                WinterArt.MeshObject(raw,"Mountain snowcap",cone,pos+Vector3.up*(33+i%3*7),new Vector3(12,17+i%3*3,12),p.Snow);
            }
            var arch=new GameObject("Finish arch").transform;arch.SetParent(raw,false);arch.position=track.Point(0);arch.rotation=track.Rotation(0);
            foreach(float x in new[]{-PolarTrack.HalfWidth-.25f,PolarTrack.HalfWidth+.25f})
            {
                WinterArt.Box(arch,"Candy pillar",new Vector3(x,3,0),new Vector3(.55f,6,.55f),p.Red);
                for(int i=0;i<6;i++)WinterArt.Box(arch,"Pillar stripe",new Vector3(x,.5f+i,0),new Vector3(.57f,.32f,.57f),p.White);
            }
            WinterArt.Box(arch,"Start banner",new Vector3(0,5.7f,0),new Vector3(22,1.05f,.5f),p.Dark);
            for(int i=0;i<17;i++)WinterArt.Ball(arch,"Banner light",new Vector3(-9.6f+i*1.2f,5.7f,-.33f),Vector3.one*.28f,i%2==0?p.Gold:p.Ice);
            for(int x=0;x<21;x++)for(int z=0;z<2;z++)WinterArt.Box(arch,"Finish checker",new Vector3(-10+x,.08f,z-.5f),new Vector3(1,.03f,1),(x+z)%2==0?p.Dark:p.White);
            foreach(float t in new[]{.21f,.58f,.83f})
            {
                Vector3 at=track.Surface(t,-5);var pad=WinterArt.Box(raw,"Ice boost pad",at+Vector3.up*.09f,new Vector3(3.5f,.1f,5),p.Teal);pad.transform.rotation=track.Rotation(t);
                for(int n=0;n<3;n++)
                {
                    var mark=WinterArt.Box(raw,"Boost arrow",at+track.Forward(t)*(n-1)*1.4f+Vector3.up*.16f,new Vector3(2,.035f,.2f),p.Ice);mark.transform.rotation=track.Rotation(t);
                }
            }
            Combine(raw,parent);
        }
        private static void Tree(Transform parent,Vector3 at,float scale,WinterPalette p,Mesh cone)
        {
            WinterArt.Box(parent,"Tree trunk",at+Vector3.up*scale,new Vector3(.45f,2,.45f)*scale,p.Wood);
            for(int n=0;n<3;n++)
            {
                Vector3 pos=at+Vector3.up*(1+n*1.05f)*scale;float r=(1.6f-n*.3f)*scale;
                WinterArt.MeshObject(parent,"Pine",cone,pos,new Vector3(r,2.6f*scale,r),p.Pine);
                WinterArt.MeshObject(parent,"Fresh snow",cone,pos+Vector3.up*.7f*scale,new Vector3(r*.75f,1.9f*scale,r*.75f),p.Snow);
            }
        }
        private static void Combine(Transform raw,Transform parent)
        {
            var meshes=raw.GetComponentsInChildren<MeshFilter>();
            foreach(var group in meshes.GroupBy(m=>m.GetComponent<Renderer>().sharedMaterial))
            {
                var instances=new List<CombineInstance>();foreach(var source in group)instances.Add(new CombineInstance {mesh=source.sharedMesh,transform=source.transform.localToWorldMatrix});
                Mesh mesh=new Mesh {name="Combined winter scenery",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(instances.ToArray(),true,true);
                WinterArt.MeshObject(parent,"Scenery · "+group.Key.name,mesh,Vector3.zero,Vector3.one,group.Key);
            }
            raw.gameObject.SetActive(false);WinterArt.Kill(raw.gameObject);
        }
    }
}
