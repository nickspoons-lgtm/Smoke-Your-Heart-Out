using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // Separate from the harvest grid. One wind-animated mesh per garden, no physics.
    public sealed class YardFlowers : MonoBehaviour
    {
        readonly System.Random random = new(817);
        readonly List<Vector3> points = new();
        readonly List<Color32> colors = new();
        readonly List<int> faces = new();
        readonly List<Mesh> gardens = new();
        readonly List<Vector3> roots = new();
        Material foliage;
        static readonly Vector3 Up = Vector3.up;
        float R(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        static Vector3 Radial(float a) => new(Mathf.Cos(a),0,Mathf.Sin(a));

        public void Plant()
        {
            foliage = new Material(Resources.Load<Shader>("Orchard")) { name="Porch garden",mainTexture=Texture2D.whiteTexture };
            Bed(-41.2f,-12.97f,4,.6f,.49f);
            Bed(-30.91f,-14.18f,1.62f,.88f,.63f);
            Bed(-28.6f,-15.7f,2,.8f,.87f);
            Flush("Barn marigolds");
            Bed(-48,-19.4f,2,1.8f,.75f);
            Bed(-49,-18.9f,3.9f,.89f,.54f);
            Bed(-54,-18.8f,3.5f,1.9f,.93f);
            Bed(-57.4f,-17.35f,4.2f,1.1f,.84f);
            Bed(-65.3f,-17.45f,4.7f,1.2f,.85f);
            Bed(-70,-15,1.4f,7,.69f);
            Bed(-71,-10,5,2,.55f);
            Bed(-67,-11,4,1,.32f);
            Flush("Porch cottage garden");
            Bed(-12,-10.9f,3.8f,.92f,.57f);
            Bed(-12.45f,-13,3.2f,1.15f,.65f);
            Bed(26.6f,-16,3.3f,1.38f,.77f);
            Bed(25.6f,-17.5f,2.2f,2.6f,.45f);
            Flush("Orchard gate");
            Bed(27,-24.3f,8,.95f,.55f);
            Bed(30,-19,7,2,.85f);
            Bed(48,-25,8,2,.73f);
            Flush("Hay meadow");
            foreach(int side in new[]{-1,1})
            {
                Bed(-36+side*5,-56.44f,2,.6f,.54f);
                Bed(-36+side*9,-57.88f,5,1.7f,.78f);
            }
            Flush("Market borders");
            points.TrimExcess(); colors.TrimExcess(); faces.TrimExcess();
        }

        void Bed(float x,float z,float width,float depth,float scale)
        {
            for(int i=0;i<width*depth*8;i++)
            {
                float u=R(-.5f,.5f),v=R(-.5f,.5f);
                Vector3 root=new(x+width*u,-.018f,z+depth*v);
                if(Mathf.Abs(root.x+53.12f)<2.45f && root.z>-21 && root.z<-16)continue;
                float h=scale*R(.69f,1.28f)*(1.04f-u*u-v*v);
                roots.Add(new(root.x,h*.65f,root.z));
                Grass(root,h);
                float patch=Mathf.PerlinNoise(root.x*.85f+91,root.z*.53f+42);
                if(R(0,1)>.41f || patch<.37f) continue;
                Color petal=patch>.64f ? new(1,.19f,.16f) : patch>.49f ? new(1,.69f,.036f) : new(1,.94f,.76f);
                for(int j=0;j<3;j++)
                    Daisy(root+Radial(R(0,6.28f))*R(0,.19f),h*R(.75f,1.49f),petal);
            }
        }

        void Grass(Vector3 basePoint,float h)
        {
            Color tip=Color.Lerp(new(.18f,.54f,.18f),new(.81f,.91f,.15f),R(0,.84f));
            for(int i=0;i<17;i++)
            {
                Vector3 d=Radial(i*2.4f), w=Vector3.Cross(Up,d)*R(.013f,.044f);
                Vector3 a=basePoint+d*R(0,.17f);
                float length=h*R(.29f,.79f);
                Vector3 b=a+length*(Up*.69f+d*.22f);
                Vector3 c=a+length*(Up*R(.52f,1)+d*R(.49f,1.1f));
                Color mid=Color.Lerp(new(.035f,.22f,.097f),tip,R(.22f,.74f));
                int n=points.Count;
                Add(a-w*.53f,mid*.26f); Add(a+w*.53f,mid*.26f);
                Add(b-w,mid); Add(b+w,mid); Add(c,tip);
                Tri(n,n+2,n+1); Tri(n+1,n+2,n+3); Tri(n+2,n+4,n+3);
            }
        }

        void Daisy(Vector3 root,float h,Color petal)
        {
            Vector3 lean=Radial(R(0,6.28f));
            Vector3 head=root+h*(Up+.23f*lean);
            Color green=new(.24f,.55f,.086f);
            for(int j=0;j<3;j++)
            {
                Vector3 a=Radial(j*2.0944f)*.009f,b=Radial((j+1)*2.0944f)*.009f;
                int n=points.Count;
                Add(root+a,green*.29f); Add(root+b,green*.29f); Add(head+a,green); Add(head+b,green);
                Tri(n,n+2,n+1); Tri(n+1,n+2,n+3);
                Vector3 start=Vector3.Lerp(root,head,.32f+j*.19f);
                Blade(start,a.normalized+Up*.43f,Up,h*.24f,green);
            }
            Vector3 normal=(Up*R(.27f,1.1f)+lean+Vector3.forward*.65f).normalized;
            Vector3 x=Vector3.Cross(Up,normal).normalized,y=Vector3.Cross(normal,x);
            float radius=Mathf.Clamp(h*.13f,.05f,.138f);
            int count=random.Next(9,14);
            for(int j=0;j<count;j++)
            {
                float step=Mathf.PI*2/count;
                Vector3 Dir(int k)=>x*Mathf.Cos(k*step)+y*Mathf.Sin(k*step);
                Petal(head,Dir(j),normal,radius*R(.88f,1.1f),petal,j);
                Vector3 pollen=head+(normal*.158f+Dir(j)*.255f)*radius;
                Vector3 offset=Vector3.Cross(normal,Dir(j))*radius*.047f;
                int bud=points.Count;
                Add(pollen-offset,new(.99f,.47f,.03f));
                Add(pollen+offset,new(.96f,.42f,.016f));
                Add(pollen+radius*(.06f*normal+.055f*Dir(j)),new(1,.86f,.23f));
                Tri(bud,bud+2,bud+1);
                int n=points.Count;
                Add(head+normal*.24f*radius,new(.91f,.49f,.027f));
                Add(head+Dir(j)*.38f*radius+normal*.085f*radius,new(.31f,.085f,.02f));
                Add(head+Dir(j+1)*.38f*radius+normal*.085f*radius,new(.48f,.13f,.02f));
                Tri(n,n+1,n+2);
            }
        }

        void Petal(Vector3 p,Vector3 d,Vector3 normal,float size,Color color,int index)
        {
            Vector3 side=Vector3.Cross(normal,d)*size;
            Vector3 mid=p+size*(d*.63f+normal*.16f);
            Vector3 end=p+size*(d*.935f+normal*(.065f+.10f*(index%2)));
            Color rim=Color.Lerp(color,Color.white,.18f);
            int n=points.Count;
            Add(p,color*.38f);
            Add(mid-side*.203f,color*.83f);
            Add(mid+side*.203f,color);
            Add(end-side*.127f,rim);
            Add(end+side*.127f,rim);
            Add(end+d*(size*.065f),rim);
            Tri(n,n+1,n+2);
            Tri(n+1,n+3,n+2);
            Tri(n+2,n+3,n+4);
            Tri(n+3,n+5,n+4);
        }

        void Blade(Vector3 p,Vector3 d,Vector3 normal,float size,Color color)
        {
            Vector3 w=Vector3.Cross(normal,d).normalized*size*.235f;
            Vector3 mid=p+size*(d*.68f+normal*.18f);
            int n=points.Count;
            Add(p,color*.47f); Add(mid-w,color); Add(mid+w,color);
            Add(p+size*(d+.11f*normal),Color.Lerp(color,Color.white,.18f));
            Tri(n,n+1,n+2); Tri(n+1,n+3,n+2);
        }

        void Add(Vector3 p,Color c)
        {
            points.Add(p);
            c.a=Mathf.Clamp01(p.y*.75f);
            colors.Add(c);
        }
        void Tri(int a,int b,int c) { faces.Add(a); faces.Add(b); faces.Add(c); }

        void Flush(string label)
        {
            Mesh mesh=new(){name=label};
            if(points.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals(); mesh.UploadMeshData(true);
            gardens.Add(mesh);
            var garden=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            garden.transform.SetParent(transform,false);
            garden.GetComponent<MeshFilter>().sharedMesh=mesh;
            garden.GetComponent<MeshRenderer>().sharedMaterial=foliage;
            points.Clear(); colors.Clear(); faces.Clear();
        }

        public void Shade(byte[] data,int width,int height,int density)
        {
            foreach(var root in roots)
            {
                int x=Mathf.FloorToInt((root.x+80)*density),z=Mathf.FloorToInt((root.z+39)*density);
                float r=Mathf.Max(3,root.y*density);
                int span=Mathf.CeilToInt(r*2.4f);
                for(int j=Mathf.Max(0,z-span);j<=Mathf.Min(height-1,z+span);j++)
                for(int i=Mathf.Max(0,x-span);i<=Mathf.Min(width-1,x+span);i++)
                {
                    float dist2=((i-x)*(i-x)+(j-z)*(j-z))/(r*r);
                    float f=Mathf.Clamp01(1-dist2);
                    int index=2*(j*width+i);
                    float lawn=Mathf.Clamp01(1-dist2/5.76f);
                    data[index+1]=(byte)Mathf.Max(data[index+1],Mathf.RoundToInt(lawn*255));
                    data[index]=(byte)Mathf.Max(data[index],Mathf.RoundToInt(f*f*235));
                }
            }
            roots.Clear();
            roots.TrimExcess();
        }

        void OnDestroy()
        {
            foreach(var mesh in gardens) Destroy(mesh);
            if(foliage) Destroy(foliage);
        }
    }
}
