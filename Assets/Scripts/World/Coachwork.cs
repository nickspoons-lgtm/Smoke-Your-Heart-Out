using UnityEngine;

namespace SmokeYourHeartOut
{
    internal static class Coachwork
    {
        internal static Transform RoundedPart(Transform parent, string label, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = new(label, typeof(MeshFilter), typeof(MeshRenderer)); part.transform.SetParent(parent,false); part.transform.localPosition = position; part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = ProceduralArt.RoundedBoxMesh; part.GetComponent<MeshRenderer>().sharedMaterial = material; return part.transform;
        }

        internal static Transform PrimitivePart(Transform parent, PrimitiveType type, string label, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type); part.name = label; part.transform.SetParent(parent,false); part.transform.localPosition = position; part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material; Object.Destroy(part.GetComponent<Collider>()); return part.transform;
        }

        // Each ring stores height, rear, nose, half-width and corner radius.
        internal readonly struct Ring
        {
            public readonly float y, rear, nose, width, radius;
            public Ring(float y,float rear,float nose,float width,float radius)
            {
                this.y=y;this.rear=rear;this.nose=nose;this.width=width;this.radius=radius;
            }
        }

        internal static Mesh Shell(Transform parent,string name,Material mat,params Ring[] rings)
        {
            const int n=32;
            var vertices=new Vector3[n*rings.Length+1];
            var indices=new int[n*(6*(rings.Length-1)+3)];
            int t=0;
            for(int row=0;row<rings.Length;row++){
                Ring r=rings[row];
                for(int j=0;j<n;j++){
                    int corner=j/8;
                    float a=(corner+(j%8)/7f)*Mathf.PI/2;
                    int i=row*n+j,k=row*n+(j+1)%n;
                    vertices[i]=new Vector3((corner==0||corner==3?r.nose-r.radius:r.rear+r.radius)+Mathf.Cos(a)*r.radius,
                        r.y,(corner<2?1:-1)*(r.width-r.radius)+Mathf.Sin(a)*r.radius);
                    if(row==rings.Length-1){
                        indices[t++]=vertices.Length-1;indices[t++]=k;indices[t++]=i;
                    }else{
                        indices[t++]=i;indices[t++]=i+n;indices[t++]=k;
                        indices[t++]=k;indices[t++]=i+n;indices[t++]=k+n;
                    }
                }
            }
            Ring top=rings[rings.Length-1];
            vertices[vertices.Length-1]=new((top.rear+top.nose)/2,top.y,0);
            var part=Surface(parent,name,mat,vertices,indices);
            var mesh=part.GetComponent<MeshFilter>().sharedMesh;
            // The casting wraps around its shoulder. Blend the top into the sides.
            var uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i];
                uv[i]=new Vector2(p.x+.43f*p.z,p.y-.59f*p.z)*.38f;
            }
            mesh.uv=uv;
            mesh.RecalculateTangents();
            return mesh;
        }

        internal static Transform Surface(Transform root,string name,Material mat,Vector3[] points,int[] faces)
        {
            var mesh=new Mesh {name=name,vertices=points,triangles=faces};
            mesh.RecalculateNormals();
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            return go.transform;
        }

    }
}
