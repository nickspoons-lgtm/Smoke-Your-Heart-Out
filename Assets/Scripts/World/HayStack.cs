using UnityEngine;
using System.Collections.Generic;

namespace SmokeYourHeartOut
{
    // All five bales share a mesh. Only the straw, cord and loose stalks need separate draws.
    public sealed class HayStack : MonoBehaviour
    {
        Mesh mesh;
        Material[] finishes;
        readonly List<Vector3> points=new();
        readonly List<Vector2> uv=new();
        readonly List<int>[] faces={new(),new(),new()};
        readonly System.Random random=new(743);
        static readonly Vector3 Half=new(.793f,.28f,.377f);
        Matrix4x4 pose;
        float seed;
        float Pick(float low,float high)=>Mathf.Lerp(low,high,(float)random.NextDouble());

        internal void Build(Vector3 origin)
        {
            var root=new GameObject("Bound wheat straw",typeof(MeshFilter),typeof(MeshRenderer));
            root.transform.SetParent(transform,false);
            root.transform.localPosition=origin;
            root.transform.localRotation=Quaternion.Euler(0,12,0);
            var texture=Resources.Load<Texture2D>("Textures/Generated/BaledStraw");
            finishes=new[]{
                FarmWorld.Mat(new Color(.66f,.61f,.42f),0,texture,null,Vector2.one),
                FarmWorld.Mat(new Color(.117f,.064f,.032f)),
                FarmWorld.Mat(new Color(.72f,.42f,.09f))
            };
            foreach(var mat in finishes) mat.SetFloat("_Glossiness",.08f);
            for(int i=0;i<5;i++)
            {
                int layer=i/2;
                float x=i==4?.071f:(i%2==0?-.805f:.805f);
                Vector3 center=new(x,.274f+layer*.55f,Pick(-.033f,.033f));
                pose=Matrix4x4.TRS(center,Quaternion.Euler(0,i==4?-7:Pick(-2,2),0),Vector3.one);
                seed=Pick(0,33);
                var collider=root.AddComponent<BoxCollider>();
                collider.center=center;
                collider.size=Half*2;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Face(Vector3.forward*sign,Vector3.right*sign,Vector3.up,32,12);
                    Face(Vector3.up*sign,Vector3.right*sign,Vector3.back,32,16);
                    Face(Vector3.right*sign,Vector3.back*sign,Vector3.up,16,12);
                    Cord(.445f*sign);
                }
                for(int j=0;j<165;j++)
                {
                    Vector3 normal=j%3==0?Vector3.up:Vector3.forward;
                    Vector3 start=Surface(Vector3.Scale(Half,new Vector3(Pick(-1,1),normal.y==1?1:Pick(-1,1),normal.z==1?1:Pick(-1,1))));
                    Vector3 dir=new(Pick(-.108f,.108f),Pick(-.029f,.036f),Pick(-.021f,.024f));
                    Blade(start,dir+normal*Pick(.009f,.041f));
                }
            }
            pose=Matrix4x4.identity;
            for(int j=0;j<125;j++)
            {
                var p=new Vector3(Pick(-1.68f,1.68f),.016f,.365f+Mathf.Pow(Pick(0,1),3)*.64f);
                Blade(p,new Vector3(Pick(-.14f,.14f),.001f,Pick(-.08f,.08f)),true);
            }
            mesh=new Mesh{name="Five tied bales",subMeshCount=3};
            mesh.SetVertices(points); mesh.SetUVs(0,uv);
            for(int i=0;i<3;i++)mesh.SetTriangles(faces[i],i);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            root.GetComponent<MeshFilter>().sharedMesh=mesh;
            root.GetComponent<MeshRenderer>().sharedMaterials=finishes;
            points.Clear(); points.TrimExcess(); uv.Clear(); uv.TrimExcess();
            foreach(var list in faces) { list.Clear(); list.TrimExcess(); }
        }

        Vector3 Surface(Vector3 p)
        {
            Vector3 inner=Half-Vector3.one*.078f;
            Vector3 q=Vector3.Max(-inner,Vector3.Min(inner,p));
            float knot=Mathf.Abs(Mathf.Abs(p.x)-.445f);
            float fleck=.009f*Mathf.Sin(p.x*45+p.z*22+p.y*36+seed)+.008f*Mathf.Cos(p.x*22+p.y*14-seed);
            return q+(p-q).normalized*(.078f+fleck-.018f*Mathf.Exp(-knot*knot*260));
        }

        void Add(Vector3 p,Vector2 tex=default)
        {
            points.Add(pose.MultiplyPoint3x4(p)); uv.Add(tex);
        }

        void Quad(int part,int a,int b,int c,int d)
        {
            var t=faces[part];
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(a); t.Add(c); t.Add(d);
        }

        void Face(Vector3 normal,Vector3 u,Vector3 v,int nx,int ny)
        {
            float height=ny*.027f;
            float width=nx*.029f;
            Vector2 offset=new(Pick(0,1-height),Pick(0,1-width));
            for(int j=0;j<=ny;j++)
            for(int i=0;i<=nx;i++)
            {
                float s=i/(float)nx,t=j/(float)ny;
                Vector3 p=Vector3.Scale(Half,normal+u*(2*s-1)+v*(2*t-1));
                int k=points.Count;
                Add(Surface(p),offset+new Vector2(t*height,s*width));
                if(i*j>0)Quad(0,k-nx-2,k-nx-1,k,k-1);
            }
        }

        void Blade(Vector3 p,Vector3 dir,bool ground=false)
        {
            int k=points.Count;
            Vector3 side=(ground?Vector3.Cross(Vector3.up,dir):Vector3.Cross(Vector3.forward+Vector3.up,dir)).normalized*Pick(.002f,.006f);
            var a=p-side; var b=p+side; var c=p+dir+side*.23f; var d=p+dir-side*.23f;
            Add(a); Add(b); Add(c); Add(d);
            Quad(2,k,k+1,k+2,k+3);
            Add(d); Add(c); Add(b); Add(a);
            Quad(2,k+4,k+5,k+6,k+7);
        }

        void Cord(float x)
        {
            // Trace the same rounded surface as the compressed straw.
            for(int strand=0;strand<2;strand++)
            {
                const int count=100;
                Vector3 At(int i)
                {
                    float angle=(i%count)*2*Mathf.PI/count;
                    Vector3 axis=new(0,Mathf.Cos(angle),Mathf.Sin(angle));
                    float radius=1/Mathf.Max(Mathf.Abs(axis.y)/Half.y,Mathf.Abs(axis.z)/Half.z);
                    Vector3 surface=Surface(new Vector3(x,0,0)+axis*radius);
                    return surface+axis*.015f+Vector3.right*((strand-.5f)*.018f+.004f*Mathf.Sin(angle*6+seed));
                }
                for(int i=0;i<=count;i++)
                {
                    Vector3 n=Vector3.Cross(At(i+1)-At(i-1),Vector3.right).normalized;
                    int start=points.Count;
                    for(int j=0;j<6;j++)
                    {
                        float a=j*Mathf.PI/3;
                        Add(At(i)+.011f*(Vector3.right*Mathf.Cos(a)+n*Mathf.Sin(a)));
                        if(i>0)
                        {
                            int k=start+j,l=start+(j+1)%6;
                            Quad(1,k-6,l-6,l,k);
                        }
                    }
                }
            }
            Vector3 knot=Surface(new Vector3(x,Half.y,.208f))+Vector3.up*.021f;
            for(int i=0;i<9;i++) Blade(knot,new Vector3(Pick(-.11f,.11f),Pick(.012f,.055f),Pick(-.075f,.06f)));
        }

        void OnDestroy()
        {
            if(mesh) Destroy(mesh);
            if(finishes!=null) foreach(var mat in finishes) Destroy(mat);
        }
    }
}
