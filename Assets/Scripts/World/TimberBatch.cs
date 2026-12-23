using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    internal sealed class TimberBatch
    {
        readonly List<Vector3> points = new();
        readonly List<Vector2> uv = new();
        readonly List<int> faces = new();

        public bool PaneUV;
        public void Panel(Vector3 origin, Vector3 across, Vector3 up)
        {
            int a = points.Count;
            points.Add(origin); points.Add(origin+across);
            points.Add(origin+across+up); points.Add(origin+up);
            float u=across.magnitude*.38f,v=up.magnitude*.38f;
            float shift = Mathf.Repeat(origin.x*.173f+origin.z*.271f,1);
            if (PaneUV) {u=1;v=1;shift=0;}
            uv.Add(new(shift,0)); uv.Add(new(shift+u,0)); uv.Add(new(shift+u,v)); uv.Add(new(shift,v));
            faces.Add(a);faces.Add(a+1);faces.Add(a+2);
            faces.Add(a);faces.Add(a+2);faces.Add(a+3);
        }

        public Vector3 offset;
        public void Timber(Vector3 center,Vector3 size,float roll=0, float pitch=0, float yaw=0)
        {
            Quaternion rot=Quaternion.Euler(pitch,yaw,roll);
            Vector3 x=rot*Vector3.right*size.x, y=rot*Vector3.up*size.y, z=rot*Vector3.forward*size.z;
            Vector3 a=center+offset-(x+y+z)*.5f;
            Panel(a+z,x,y); Panel(a,y,x);
            Panel(a+x,y,z); Panel(a,z,y);
            Panel(a+y,z,x); Panel(a,x,z);
        }

        public void Beam(Vector3 a,Vector3 b,float width,float thickness)
        {
            var span=b-a;
            Timber((a+b)*.5f,new(span.magnitude+.045f,width,thickness),Mathf.Atan2(span.y,span.x)*Mathf.Rad2Deg);
        }

        public Mesh Bake(string label, bool forCollision=false)
        {
            Mesh m=new(){name=label};
            m.SetVertices(points);m.SetUVs(0,uv);m.SetTriangles(faces,0);
            m.RecalculateNormals();m.RecalculateTangents();
            // Runtime MeshColliders still need vertices when PhysX cooks the shape.
            m.UploadMeshData(!forCollision);
            return m;
        }
    }

}
