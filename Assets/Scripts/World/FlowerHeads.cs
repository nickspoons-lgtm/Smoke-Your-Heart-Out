using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Built once from the same flower nodes as the field mesh.
    internal sealed class FlowerHeads
    {
        readonly List<Vector3> positions=new(), normals=new();
        readonly List<Vector2> uv=new();
        readonly List<int> indices=new();

        void Point(Vector3 p,Vector3 n,float u,float v)
        {
            positions.Add(p);
            normals.Add(n.normalized);
            uv.Add(new(u,v));
        }

        void Stitch(int start,int rows,int segments)
        {
            for(int j=0;j<rows;j++)
            for(int i=0;i<segments;i++)
            {
                int a=start+j*(segments+1)+i,b=a+segments+1;
                indices.Add(a); indices.Add(b); indices.Add(a+1);
                indices.Add(a+1); indices.Add(b); indices.Add(b+1);
            }
        }

        void Bract(Vector3 foot,Vector3 axis,Vector3 side,float width,float seed,float band)
        {
            int start=positions.Count;
            Vector3 along=axis.normalized,face=Vector3.Cross(side,along).normalized;
            side=Vector3.Cross(along,face);
            float height=axis.magnitude;
            int rings=width<.015f?4:6,sides=width<.015f?5:8;
            for(int j=0;j<=rings;j++)
            {
                float v=j/(float)rings;
                float radius=Pow(Max(.0001f,Sin(PI*v)),.61f)*(1.21f-.48f*v);
                float slope=.61f*PI*Cos(PI*v)*(1.21f-.48f*v)-.48f*Sin(PI*v);
                Vector3 center=foot+v*axis+face*(width*.12f*Sin(PI*v));
                for(int i=0;i<=sides;i++)
                {
                    float u=i/(float)sides,a=2*PI*(u-.5f)+.27f*v;
                    float rib=1+.085f*Cos(5*a+seed)+.082f*Sin(3*a+v*7+seed);
                    Vector3 radial=side*Sin(a)+face*(.84f*Cos(a));
                    Vector3 n=radial-along*(slope*width/height);
                    Point(center+radial*(width*radius*rib),n,u,v+band);
                }
            }
            Stitch(start,rings,sides);
        }

        void Style(Vector3 tip,Vector3 side,Vector3 radial,float width,float phase,float band)
        {
            int start=positions.Count;
            Vector3 sweep=side*Sin(phase)+radial*.94f;
            for(int j=0;j<=6;j++)
            {
                float u=j/6f;
                Vector3 p=tip+width*(sweep*u+Vector3.up*(u*(2.14f-1.1f*u))+side*Sin(5*u+phase)*u*.53f);
                Vector3 cross=side*Cos(u*2)+radial*Sin(u*2)+Vector3.up*.33f;
                Vector3 edge=cross*(width*.042f*(1-.92f*u));
                Point(p-edge,radial,2,band+u);
                Point(p+edge,radial,3,band+u);
            }
            Stitch(start,6,1);
        }

        void Blade(Vector3 root,Vector3 side,Vector3 radial,float size,float phase,float band)
        {
            int start=positions.Count;
            for(int j=0;j<=10;j++)
            {
                float t=j*.1f;
                float w=size*.16f*Sin(PI*t)*((j&1)==0?.84f:1.06f);
                Vector3 mid=root+size*(radial*t*(1.17f-.16f*t)+Vector3.up*(.54f*t+.26f*t*t)+side*(.42f*t*Sin(phase)));
                Vector3 n=(Vector3.up-radial*(.72f+t)).normalized;
                for(int k=-1;k<=1;k++)
                    Point(mid+side*(k*w)-n*(Abs(k)*w*.29f),n+side*(k*.46f),4.5f+.5f*k,band+t);
            }
            Stitch(start,10,2);
        }

        public void Add(Vector3 center,float scale)
        {
            float size=scale*.625f;
            Bract(center-Vector3.up*size,Vector3.up*size*2.33f,Vector3.right,size*.64f,center.y,0);
            int count=scale>.10f?57:scale>.077f?35:27;
            for(int i=0;i<count;i++)
            {
                float h=i/(count-1f),angle=i*2.39996f+center.y*5;
                float seed=angle*3.73f+center.z*23;
                Vector3 radial=new(Cos(angle),0,Sin(angle));
                Vector3 side=Vector3.Cross(Vector3.up,radial);
                float width=size*((.322f-.137f*h+.041f*Cos(seed))*(scale>.10f?.86f:1.02f));
                Vector3 root=center+size*(Vector3.up*(1.96f*h-.97f+.066f*Cos(seed))+radial*(.195f+.25f*Sin(PI*h)+.05f*Sin(seed)));
                Vector3 axis=size*(Vector3.up*(.78f-.34f*h+.094f*Sin(seed))+
                    radial*(.34f-.32f*h+.083f*Cos(seed))+side*(.16f*Cos(seed)));
                float band=2*(i+1);
                Bract(root,axis,side,width,seed,band);
                if(i%3==1) Blade(root+axis*.26f,side,radial,size*(.92f-.30f*h+.31f*Sin(seed)),seed,band);
                Style(root+axis*.57f+radial*width*.42f,side,radial,width*1.68f,seed,band);
                if(i%3==0 || scale>.10f) Style(root+axis*.62f+radial*width*.37f,side,radial,width*1.41f,seed+PI,band);
            }
        }

        // Pack small heads at a fixed tessellation budget for the counter jars.
        public void Pack(Vector3 center,Quaternion rotation,float width)
        {
            int first=positions.Count;
            Add(center,.071f);
            for(int i=first;i<positions.Count;i++)
            {
                positions[i]=center+rotation*(positions[i]-center)*(width/.071f);
                normals[i]=rotation*normals[i];
            }
        }

        public Mesh BakeOnTray(float bed,List<Vector2> packing=null)
        {
            // Trim the low bracts against the tray before fitting the load to the tool.
            for(int i=0;i<positions.Count;i++)
            {
                var p=positions[i];
                if(p.y>=bed)continue;
                p.y=bed;
                positions[i]=p;
            }
            return Bake(packing);
        }

        internal int VertexCount=>positions.Count;

        public Mesh Bake(List<Vector2> packing=null)
        {
            var mesh=new Mesh{name="Flower heads"};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            if(packing!=null)mesh.SetUVs(1,packing);
            mesh.SetTriangles(indices,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
