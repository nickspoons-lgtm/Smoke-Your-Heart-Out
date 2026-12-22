using UnityEngine;

namespace SmokeYourHeartOut
{
    // A single length of spring wire between the two moving handle seats.
    internal sealed class ShearSpring
    {
        const int Coils=6, Steps=Coils*18, Sides=8;
        readonly Mesh wire;
        readonly Vector3[] vertices=new Vector3[(Steps+1)*Sides];
        readonly Vector3[] section=new Vector3[(Steps+1)*Sides];
        Vector3 from,to;

        public ShearSpring(Transform parent, Material finish)
        {
            var obj=new GameObject("Pruner return spring",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            wire=new Mesh {name="Steel coil"};
            wire.MarkDynamic();
            var indices=new int[Steps*Sides*6];
            var normals=new Vector3[vertices.Length];
            for(int i=0;i<=Steps;i++)
            {
                float phase=i*Mathf.PI*2*Coils/Steps;
                var radial=new Vector3(0,-Mathf.Sin(phase),Mathf.Cos(phase));
                for(int j=0;j<Sides;j++)
                {
                    int k=i*Sides+j;
                    float b=j*Mathf.PI*2/Sides;
                    normals[k]=radial*Mathf.Cos(b)+Vector3.right*Mathf.Sin(b);
                    section[k]=radial*.016f+normals[k]*.0041f;
                    if(i==Steps)continue;
                    int n=i*Sides+(j+1)%Sides;
                    int f=k*6;
                    indices[f]=k;indices[f+1]=k+Sides;indices[f+2]=n;
                    indices[f+3]=n;indices[f+4]=k+Sides;indices[f+5]=n+Sides;
                }
            }
            wire.vertices=section;
            wire.normals=normals;
            wire.triangles=indices;
            wire.bounds=new Bounds(Vector3.down*.15f,Vector3.one*.4f);
            obj.GetComponent<MeshFilter>().sharedMesh=wire;
            obj.GetComponent<MeshRenderer>().sharedMaterial=finish;
        }

        public void Stretch(Vector3 a,Vector3 b)
        {
            if(a==from && b==to)return;
            from=a;to=b;
            for(int i=0;i<=Steps;i++)
            {
                var center=Vector3.Lerp(a,b,i/(float)Steps);
                for(int j=0;j<Sides;j++)
                {
                    int k=i*Sides+j;
                    vertices[k]=center+section[k];
                }
            }
            wire.vertices=vertices;
        }

        public void Dispose()=>Object.Destroy(wire);
    }
}
