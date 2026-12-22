using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // One batch per yard cluster. Vertex alpha selects straw, cedar, rubber or enamel.
    public sealed class BaleWagon : MonoBehaviour
    {
        readonly List<Vector3> vertices=new();
        readonly List<Vector2> uv=new();
        readonly List<Color> colors=new();
        readonly List<int> indices=new();
        readonly List<Mesh> meshes=new();
        Material finish;
        GameObject root;
        readonly System.Random rng=new(801);
        float Rand(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static readonly Color Red=new(.57f,.057f,.016f),Steel=new(.068f,.081f,.094f),
            Ivory=new(.81f,.65f,.36f),Tire=new(.022f,.019f,.023f,.7f),
            Cord=new(.17f,.079f,.017f,.7f),Wood=new(.8f,.64f,.43f,.4f);

        internal void Build()
        {
            finish=new Material(Resources.Load<Shader>("WagonFinish"));
            finish.mainTexture=Resources.Load<Texture2D>("Textures/Generated/BaledStraw");
            finish.SetTexture("_Wood",Resources.Load<Texture2D>("Textures/Generated/CedarGrain"));
            StartBatch("Twine bound rolls",new(14,0,-20),0);
            for(int i=0;i<7;i++)
            {
                Vector3 c=new(i%4*2.25f,.692f,i/4*2.35f);
                var angle=Quaternion.Euler(0,Rand(-13,13),0);
                Roll(c,angle,.7f,.76f);
                var body=new GameObject("Roll "+i,typeof(BoxCollider));
                body.transform.SetParent(root.transform,false);
                body.transform.localPosition=c;
                body.transform.localRotation=angle;
                body.GetComponent<BoxCollider>().size=new(1.34f,1.39f,1.52f);
            }
            Flush();
            StartBatch("Tandem hay wagon",new(23.5f,0,-14.3f),86);
            var box=root.AddComponent<BoxCollider>();
            box.center=Y*1.19f;
            box.size=new(2.92f,2.38f,5.95f);
            box=root.AddComponent<BoxCollider>();
            box.center=Z*3.9f+Y*.66f;
            box.size=new(.84f,.32f,1.95f);
            Chassis();
            for(int i=-1;i<=1;i++)
                for(int s=-1;s<=1;s+=2)
                    Roll(new(.662f*s,1.77f,i*1.85f),Quaternion.Euler(0,90,0),.64f,.65f);
            Flush();
            vertices.TrimExcess(); colors.TrimExcess(); indices.TrimExcess(); uv.TrimExcess();
        }

        void StartBatch(string label,Vector3 center,float yaw)
        {
            root=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            root.transform.SetParent(transform,false);
            root.transform.localPosition=center;
            root.transform.localRotation=Quaternion.Euler(0,yaw,0);
            root.GetComponent<MeshRenderer>().sharedMaterial=finish;
        }
        void Flush()
        {
            var mesh=new Mesh{name=root.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            meshes.Add(mesh);
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
            root.GetComponent<MeshFilter>().sharedMesh=mesh;
            vertices.Clear(); colors.Clear(); indices.Clear(); uv.Clear();
        }
        void OnDestroy()
        {
            foreach(var mesh in meshes) Destroy(mesh);
            Destroy(finish);
        }
        void Point(Vector3 p,Color color,float u,float v)
        {
            vertices.Add(p); colors.Add(color); uv.Add(new(u,v));
        }
        void Quad(int a,int b,int c,int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }
        void Face(Vector3 c,Vector3 x,Vector3 y,Color tint)
        {
            int a=vertices.Count;
            Point(c-x-y,tint,0,0); Point(c+x-y,tint,1,0);
            Point(c+x+y,tint,1,1); Point(c-x+y,tint,0,1);
            Quad(a,a+1,a+2,a+3);
        }
        void Beam(Vector3 c,Vector3 size,Color tint,Quaternion? rotation=null)
        {
            var q=rotation??Quaternion.identity;
            var x=q*X*size.x*.5f; var y=q*Y*size.y*.5f; var z=q*Z*size.z*.5f;
            for(int s=-1;s<=1;s+=2)
            {
                Face(c+z*s,x*s,y,tint); Face(c+x*s,-z*s,y,tint); Face(c+y*s,x*s,-z,tint);
            }
        }
        static Color Shade(Color tint,float value)=>new(tint.r*value,tint.g*value,tint.b*value,tint.a);
        void Roll(Vector3 c,Quaternion q,float r,float half)
        {
            const int N=56;
            float phase=Rand(0,6);
            Color wheat=new(.86f,.74f,.49f,0);
            // Sweep from one rolled face, across the barrel, then down the opposite face.
            int row=0;
            void Ring(float radius,float z,int side,bool rope=false)
            {
                for(int i=0;i<=N;i++)
                {
                    float t=i/(float)N,a=t*PI*2,b=a+phase;
                    float ripple=Sin(7*b)+.6f*Sin(19*b+z)+.4f*Sin(23*b-z);
                    float spiral=radius*10*PI*2+a+phase+.55f*Sin(4*b);
                    float groove=Pow(.5f+.5f*Cos(spiral),4);
                    float rad=radius*r*(1+.009f*ripple);
                    Vector3 p=new(Cos(a)*rad,Sin(a)*rad,z+side*(.007f*ripple-.016f*groove)*radius);
                    float light=Clamp01(.72f+p.y*.62f);
                    float tone=side==0?.97f: (.96f-.39f*groove)*Lerp(.53f,1,radius*4);
                    Point(c+q*p,rope?Cord:Shade(wheat,light*tone*Rand(.91f,1.07f)),
                        t*3+phase,side==0?z+.5f:radius*1.2f+.016f*Sin(4*b));
                    int j=vertices.Count-1;
                    if(i>0 && row>0) Quad(j-N-2,j-1,j,j-N-1);
                }
                row++;
            }
            for(int i=0;i<=40;i++) Ring(.001f+i*.0235f,half,1);
            Ring(.988f,half-.037f,0);
            for(int i=0;i<=10;i++) Ring(1.01f-.01f*Abs(i-5)/5,(half-.075f)*(1-i*.2f),0);
            Ring(.988f,-half+.037f,0);
            for(int i=40;i>=0;i--) Ring(.001f+i*.0235f,-half,-1);
            for(int s=-1;s<=1;s+=2)
            {
                float z=half*.63f*s;
                row=0;
                Ring(.993f,z+.018f,0,true); Ring(1.021f,z+.011f,0,true);
                Ring(1.021f,z-.011f,0,true); Ring(.993f,z-.018f,0,true);
                for(int i=0;i<115;i++)
                {
                    float a=Rand(0,2*PI);
                    Vector3 v=new(Cos(a),Sin(a),0);
                    var p=v*Rand(.23f,r)+Z*(half+.013f)*s;
                    Face(c+q*p,q*(Vector3.Cross(Z,v)+v*Rand(-.42f,.42f))*Rand(.018f,.086f),
                        q*v*(-s*.0038f),Shade(new Color(.94f,.57f,.14f,.7f),Rand(.35f,1)));
                }
            }
        }

        // Revolve a wheel profile around the local axle.
        void Rim(Vector3 c,int sign,Color color,params Vector2[] profile)
        {
            const int n=32;
            for(int k=0;k<profile.Length;k++)
            for(int i=0;i<=n;i++)
            {
                float a=i*2*PI/n;
                var v=profile[k];
                Point(c+new Vector3(sign*v.y,Sin(a)*v.x,-sign*Cos(a)*v.x),color,0,0);
                int j=vertices.Count-1;
                if(i>0 && k>0) Quad(j-n-2,j-1,j,j-n-1);
            }
        }
        void Chassis()
        {
            for(int i=-5;i<=5;i++)
                Beam(new(i*.25f,1.066f,0),new(.246f,.12f,5.82f),Shade(Wood,Rand(.74f,1)));
            for(int s=-1;s<=1;s+=2)
            {
                Beam(new(0,1,s*2.94f),new(2.95f,.25f,.11f),Red);
                Beam(new(.87f*s,.73f,0),new(.17f,.36f,5.78f),Steel);
                Beam(new(.43f*s,.68f,3.73f),new(.15f,.17f,2.36f),Red,Quaternion.Euler(0,-s*22,0));
                Beam(new(1.405f*s,.996f,0),new(.12f,.234f,5.89f),Red);
                Beam(new(1.427f*s,1.115f,0),new(.09f,.035f,5.93f),Ivory);
                for(int i=-3;i<=3;i++)
                {
                    Beam(new(1.43f*s,.993f,i*.927f),new(.095f,.25f,.122f),Steel);
                    Beam(new(1.48f*s,1,i*.927f),new(.017f,.047f,.047f),Ivory);
                    if(i%2==0) continue;
                    Beam(new(1.386f*s,1.571f,i*.927f),new(.104f,1.07f,.094f),Red);
                    Beam(new(1.386f*s,2.114f,i*.927f),new(.115f,.047f,.112f),Steel);
                }
                for(int i=0;i<3;i++)
                    Beam(new(0,1.31f+i*.308f,s*2.82f),new(2.71f,.2f,.07f),Wood);
                Beam(new(0,.48f,.74f*s),new(2.51f,.2f,.21f),Steel);
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 c=new(1.235f*s,.485f,j*.74f);
                    Rim(c,s,Tire,new(.22f,.13f),new(.3f,.18f),new(.397f,.18f),new(.459f,.124f),new(.459f,-.124f),new(.39f,-.18f),new(.22f,-.14f));
                    Rim(c,s,Ivory,new(0,.12f),new(.176f,.12f),new(.221f,.18f),new(.25f,.176f),new(.254f,.11f),new(.23f,-.15f),new(0,-.15f));
                    Rim(c,s,Red,new(0,.224f),new(.085f,.224f),new(.116f,.144f),new(.16f,.112f));
                    for(int i=0;i<32;i++)
                    {
                        var q=Quaternion.Euler(i*11.25f,0,0);
                        Beam(c+q*Y*.465f,new(.29f,.047f,.057f),Shade(Tire,1.34f),q);
                        if(i%4==0) Beam(c+q*Y*.147f+X*.139f*s,Vector3.one*.035f,Steel,q);
                    }
                }
            }
            Beam(new(0,.67f,4.8f),new(.28f,.17f,.37f),Steel);
        }
    }
}
