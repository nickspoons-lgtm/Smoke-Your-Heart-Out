using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Parametric skins, continuous bent tubing and plaited wire.
    internal sealed class FarmCraft
    {
        readonly List<Vector3> points=new();
        readonly List<Vector2> uv=new();
        readonly List<int> triangles=new();
        const float Tau=2*PI;
        internal void Skin(int m,int n,System.Func<float,float,Vector3> point,bool reverse=false)
        {
            for(int j=0;j<=n;j++)for(int i=0;i<=m;i++)
            {
                float u=(float)i/m,v=(float)j/n;
                int a=points.Count;
                points.Add(point(u,v));uv.Add(new(u,v));
                if(i==0||j==0)continue;
                int b=a-1,c=a-m-1,d=c-1;
                if(reverse){triangles.Add(d);triangles.Add(b);triangles.Add(a);triangles.Add(d);triangles.Add(a);triangles.Add(c);}
                else {triangles.Add(d);triangles.Add(c);triangles.Add(a);triangles.Add(d);triangles.Add(a);triangles.Add(b);}
            }
        }

        internal void Tube(int steps,System.Func<float,Vector3> path,float radius,Vector3 guide,int sides=8)
        {
            Vector3 center=default,x=default,y=default;
            Skin(sides,steps,(u,v)=>{
                if(u==0)
                {
                    center=path(v);
                    var axis=(path(Min(1,v+.0002f))-path(Max(0,v-.0002f))).normalized;
                    x=Vector3.Cross(guide,axis).normalized;
                    y=Vector3.Cross(axis,x);
                }
                return center+radius*(x*Cos(u*Tau)+y*Sin(u*Tau));
            });
        }
        internal Mesh Bake(string name)
        {
            var mesh=new Mesh{name=name};
            if(points.Count>65000)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            return mesh;
        }
        internal static Transform Mount(Transform parent,Mesh mesh,Material mat,Vector3 position)
        {
            var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);go.transform.localPosition=position;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return go.transform;
        }

        internal static Mesh Basket()
        {
            var wire=new FarmCraft();
            Vector3 Wall(float a,float h,float tuck)
            {
                float w=.84f+.16f*h+tuck;
                return new(.52f*Cos(a)*w,h*.392f,.415f*Sin(a)*w);
            }
            for(int j=0;j<22;j++)
            {
                float angle=Tau*j/22;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int side=sign;
                    wire.Tube(12,v=>Wall(angle+side*.61f*v,v,0),.008f,Vector3.up,6);
                }
            }
            foreach(float h in new[]{0f,.51f,1f})
                wire.Tube(80,u=>Wall(Tau*u,h,0),h==.51f?.012f:.023f,Vector3.up);
            wire.Skin(64,1,(a,r)=>Wall(Tau*a,0,0)*r);
            return wire.Bake("Welded diamond mesh");
        }

        internal static Mesh Lid()
        {
            var lid=new FarmCraft();
            Vector3 Dome(float u,float v)
            {
                float phi=1.57f*v;
                float radius=Cos(phi);
                return new(.548f*Cos(Tau*u)*radius,.198f*Sin(phi),.44f*Sin(Tau*u)*radius);
            }
            lid.Skin(56,12,Dome,true);
            lid.Skin(56,12,(u,v)=>Dome(u,v)*.957f);
            lid.Tube(60,u=>Dome(u,0),.019f,Vector3.up);
            return lid.Bake("Pressed hopper lid");
        }

        internal static Mesh Crop(int layer)
        {
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();
            int count=layer>=4?6:12;
            for(int k=0;k<count;k++)
            {
                float theta=k*2.399963f+layer*1.72f;
                float r=Sqrt((k+.5f)/count)*(layer>=4?.56f:.93f);
                var p=new Vector3(.43f*r*Cos(theta),.067f+layer*.106f+.025f*Sin(3.4f*k),.315f*r*Sin(theta));
                var q=Quaternion.Euler(52*Sin(theta),80*k,36*Cos(theta));
                int start=v.Count;
                ProceduralArt.AddBudCluster(v,n,uv,t,p,.116f+.016f*Cos(k*3.15f+layer));
                for(int i=start;i<v.Count;i++){v[i]=p+q*(v[i]-p);n[i]=q*n[i];}
            }
            var m=new Mesh{name="Loose flower "+layer};
            m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(t,0);
            m.RecalculateTangents();
            return m;
        }

        internal static Mesh Auger(float half)
        {
            var flights=new FarmCraft();
            for(int s=-1;s<=1;s+=2)
            {
                int side=s;
                Vector3 Path(float v,float r)
                {
                    float x=v*(half-.36f);
                    float a=x*6.4f;
                    return new(side*(.22f+x),r*Cos(a),r*Sin(a));
                }
                flights.Skin(1,220,(u,v)=>Path(v,.14f+.203f*u),side==1);
                flights.Skin(1,220,(u,v)=>Path(v,.14f+.203f*u),side==-1);
                flights.Tube(220,v=>Path(v,.34f),.017f,Vector3.right);
            }
            flights.Skin(32,1,(u,v)=>new((v*2-1)*half,.147f*Cos(Tau*u),.147f*Sin(Tau*u)));
            return flights.Bake("Opposed auger flights");
        }
    }
}

