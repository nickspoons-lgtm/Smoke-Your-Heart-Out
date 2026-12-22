using UnityEngine;
using System.Collections.Generic;

namespace SmokeYourHeartOut
{
    public abstract class YardMesh : MonoBehaviour
    {
        protected readonly List<Vector3> vertices=new();
        protected readonly List<Vector2> uv=new();
        protected readonly List<Color> colors=new();
        protected readonly List<int> indices=new();
        protected readonly List<Mesh> meshes=new();
        protected Material finish;
        protected GameObject root;
        protected static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        protected void ReleaseBuffers()
        {
            vertices.TrimExcess(); colors.TrimExcess(); indices.TrimExcess(); uv.TrimExcess();
        }
        protected void StartBatch(string label,Vector3 center,float yaw)
        {
            root=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            root.transform.SetParent(transform,false);
            root.transform.localPosition=center;
            root.transform.localRotation=Quaternion.Euler(0,yaw,0);
            root.GetComponent<MeshRenderer>().sharedMaterial=finish;
        }
        protected void Flush()
        {
            var mesh=new Mesh{name=root.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            meshes.Add(mesh);
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            root.GetComponent<MeshFilter>().sharedMesh=mesh;
            vertices.Clear(); colors.Clear(); indices.Clear(); uv.Clear();
        }
        protected virtual void OnDestroy()
        {
            foreach(var mesh in meshes) Destroy(mesh);
            Destroy(finish);
        }
        protected void Point(Vector3 p,Color color,float u,float v)
        {
            vertices.Add(p); colors.Add(color); uv.Add(new(u,v));
        }
        protected void Quad(int a,int b,int c,int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }
        protected void Face(Vector3 c,Vector3 x,Vector3 y,Color tint)
        {
            int a=vertices.Count;
            Point(c-x-y,tint,0,0); Point(c+x-y,tint,1,0);
            Point(c+x+y,tint,1,1); Point(c-x+y,tint,0,1);
            Quad(a,a+1,a+2,a+3);
        }
        protected void Beam(Vector3 c,Vector3 size,Color tint,Quaternion? rotation=null)
        {
            var q=rotation??Quaternion.identity;
            var x=q*X*size.x*.5f; var y=q*Y*size.y*.5f; var z=q*Z*size.z*.5f;
            for(int s=-1;s<=1;s+=2)
            {
                Face(c+z*s,x*s,y,tint); Face(c+x*s,-z*s,y,tint); Face(c+y*s,x*s,-z,tint);
            }
        }
        protected static Color Shade(Color tint,float value)=>new(tint.r*value,tint.g*value,tint.b*value,tint.a);
    }
}
