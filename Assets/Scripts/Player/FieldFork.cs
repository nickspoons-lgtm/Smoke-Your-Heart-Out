using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // Geometry is baked once per purchased tier. Paint alpha selects wood or metal.
    internal sealed class FieldFork
    {
        readonly MeshFilter filter;
        readonly Material finish;
        int current;
        public float Span { get; private set; }

        public FieldFork(Transform root)
        {
            filter=root.gameObject.AddComponent<MeshFilter>();
            finish=new Material(Resources.Load<Shader>("ForgedSteel")) {
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/CedarGrain")
            };
            finish.SetTexture("_ScaleMap",Resources.Load<Texture2D>("Textures/Generated/HammerScale"));
            finish.SetFloat("_Density",5.5f);
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
        }

        public void SetLevel(int level)
        {
            level=Mathf.Clamp(level,1,GameManager.ForkLimit);
            if(current==level)return;
            current=level;
            Span=.132f+.008f*(level-1);
            var previous=filter.sharedMesh;
            filter.sharedMesh=new Smith().Forge(Span,level);
            if(previous)Object.Destroy(previous);
        }

        public void Dispose()
        {
            if(filter && filter.sharedMesh)Object.Destroy(filter.sharedMesh);
            Object.Destroy(finish);
        }

        sealed class Smith
        {
            readonly List<Vector3> v=new();
            readonly List<Vector2> uv=new();
            readonly List<Color32> color=new();
            readonly List<int> faces=new();
            static readonly Color steel=new(.41f,.53f,.61f,1), edge=new(.86f,.93f,.96f,1),
                gunmetal=new(.09f,.15f,.20f,1), brass=new(.97f,.54f,.13f,1),
                enamel=new(.025f,.38f,.34f,.5f), wood=new(1,.83f,.64f,0);

            // Sweep oriented rings along the tang, arch or tine centreline.
            void Ring(Vector3 center,Vector3 across,Vector3 depth,Color pigment,int row,int sides=20,float bevel=0)
            {
                int first=v.Count;
                for(int i=0;i<=sides;i++)
                {
                    float a=(i%sides)*Mathf.PI*2/sides;
                    float x=Mathf.Cos(a),z=Mathf.Sin(a);
                    var p=center+across*x+depth*z;
                    v.Add(p);
                    uv.Add(new Vector2(p.y*2.5f,i/(float)sides));
                    color.Add(Color.Lerp(pigment,edge,bevel*Mathf.Pow(Mathf.Abs(x),6)));
                    if(row==0 || i==sides)continue;
                    int b=first+i,c=b-sides-1;
                    faces.Add(c);faces.Add(b);faces.Add(c+1);
                    faces.Add(b);faces.Add(b+1);faces.Add(c+1);
                }
            }

            void Turn(Color c,params Vector2[] profile)
            {
                for(int i=0;i<profile.Length;i++)
                {
                    var p=profile[i];
                    Ring(new(0,p.y,0),Vector3.right*p.x,Vector3.forward*p.x,c,i,36);
                }
            }

            void Stud(float x,float y,float z,float r,Color c,int sides=16)
            {
                // The visible face is on the camera side of the fork (-Z).
                for(int i=0;i<4;i++)
                {
                    float radius=i==3?0:i==2?.77f*r:r;
                    Color tint=Color.Lerp(c,gunmetal,i==0?.48f:i==1?.22f:0);
                    Ring(new(x,y,z-i*r*.16f),Vector3.right*radius,Vector3.up*radius,tint,i,sides);
                }
            }

            void Tooth(float u,float span,int tier)
            {
                float x=span*u;
                float length=.268f-.021f*u*u;
                float width=.017f-.00047f*tier;
                for(int i=0;i<=32;i++)
                {
                    float t=i/32f;
                    float h=.206f+.033f*u*u+length*t;
                    float z=.103f*t*t-.024f*t;
                    float r=width*(1-.54f*t-.45f*Mathf.Pow(t,7));
                    Vector3 depth=new Vector3(0,.024f-.206f*t,length).normalized;
                    Vector3 center=new(x*(1+.086f*t),h,z);
                    Color metal=Color.Lerp(gunmetal,steel,Mathf.SmoothStep(0,1,t*4));
                    metal=Color.Lerp(metal,edge,Mathf.SmoothStep(0,1,(t-.69f)*3.4f));
                    Ring(center,Vector3.right*r,depth*r*.78f,metal,i,24,.72f);
                }
            }

            public Mesh Forge(float span,int tier)
            {
                Turn(wood,new(0,-.326f),new(.025f,-.323f),new(.022f,.025f),new(.024f,.153f));
                Turn(gunmetal,new(.021f,-.132f),new(.028f,-.123f),new(.026f,.045f),new(.022f,.052f));
                for(int i=0;i<12;i++)
                {
                    float y=-.117f+i*.014f;
                    Turn(enamel,new(.025f,y),new(.029f,y+.003f),new(.029f,y+.01f),new(.025f,y+.013f));
                }
                Turn(gunmetal,new(.024f,.126f),new(.031f,.13f),new(.028f,.164f),
                     new(.039f,.198f),new(.032f,.214f),new(.016f,.23f),new(0,.234f));
                foreach(float y in new[]{.047f,.126f,.14f,.176f})
                    Turn(brass,new(.024f,y),new(.033f,y+.002f),new(.033f,y+.008f),new(.024f,y+.01f));
                int n=4+tier;
                for(int j=-1;j<=65;j++)
                {
                    float u=Mathf.Clamp(j/32f-1,-1,1);
                    float radius=.016f+.01f*Mathf.Pow(1-u*u,6);
                    bool cap=j<0 || j>64;
                    Ring(new((span+(cap?.006f:0))*u,.214f+.033f*u*u,0),
                         Vector3.down*(cap?0:radius),Vector3.forward*(cap?0:.018f),
                         tier==GameManager.ForkLimit?enamel:gunmetal,j+1,20,.39f);
                }
                for(int i=0;i<n;i++)
                {
                    float u=2f*i/(n-1)-1;
                    Tooth(u,span,tier);
                    if(Mathf.Abs(span*u)<.036f)continue; // The centre teeth share the badge boss.
                    float y=.214f+.033f*u*u;
                    Stud(span*u,y,-.016f,.012f,gunmetal);
                    Stud(span*u,y,-.021f,.009f,tier<3?steel:brass,8);
                    Stud(span*u,y,-.025f,.0038f,gunmetal,6);
                }
                Stud(0,.202f,-.031f,.035f,gunmetal,40);
                Stud(0,.202f,-.042f,.032f,brass,40);
                Stud(0,.202f,-.052f,.026f,enamel,40);
                // Stamped rising sun, with one ray for each level.
                Stud(0,.198f,-.064f,.009f,brass,24);
                for(int i=0;i<4;i++)
                {
                    float a=(i-1.5f)*.62f;
                    Vector3 ray=new(Mathf.Sin(a),Mathf.Cos(a),0);
                    Vector3 across=new(ray.y,-ray.x,0);
                    Vector3 origin=new(0,.198f,-.064f);
                    Color inlay=i<tier?brass:gunmetal;
                    for(int k=0;k<=6;k++)
                    {
                        float t=k/6f;
                        float r=.0036f*Mathf.Sin(t*Mathf.PI)*(1.28f-.8f*t);
                        Ring(origin+ray*(.011f+.013f*t),across*r,Vector3.forward*r*.75f,inlay,k,8);
                    }
                }
                Mesh mesh=new() {name="Field fork "+n+" tines"};
                mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(color);mesh.SetTriangles(faces,0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
