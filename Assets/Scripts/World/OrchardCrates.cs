using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // A single static draw for both stacks, including the produce and fasteners.
    public sealed class OrchardCrates : MonoBehaviour
    {
        Mesh goods;
        Material finish;

        internal static void Place(Transform parent)
        {
            var root=new GameObject("Orchard crates",typeof(MeshFilter),typeof(MeshRenderer));
            root.transform.SetParent(parent,false);
            root.transform.localPosition=new(-31.18f,0,-13);
            var crates=root.AddComponent<OrchardCrates>();
            crates.goods=new Builder(root.transform).Assemble();
            crates.finish=new Material(Resources.Load<Shader>("OrchardGoods")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/CedarGrain")
            };
            root.GetComponent<MeshFilter>().sharedMesh=crates.goods;
            root.GetComponent<MeshRenderer>().sharedMaterial=crates.finish;
        }

        void OnDestroy()
        {
            Destroy(goods);
            Destroy(finish);
        }

        sealed class Builder
        {
            readonly List<Vector3> vertices=new();
            readonly List<Vector2> uv=new();
            readonly List<Color32> colors=new();
            readonly List<int> triangles=new();
            readonly Vector3[] board=ProceduralArt.RoundedBoxMesh.vertices;
            readonly int[] indices=ProceduralArt.RoundedBoxMesh.triangles;
            readonly Transform root;
            readonly System.Random random=new(91023);
            Matrix4x4 pose;
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            public Builder(Transform parent) { root=parent; }

            void Add(Vector3 point,Color tint,Vector2 tex=default)
            {
                vertices.Add(pose.MultiplyPoint3x4(point));
                colors.Add(tint);
                uv.Add(tex);
            }

            void Tri(int a,int b,int c)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }

            // Long axis follows the grain. Both narrow edges wrap into the face.
            void Slat(Vector3 center,Vector3 size,Color tint,float turn=0)
            {
                int start=vertices.Count;
                Quaternion rotation=Quaternion.Euler(0,turn,0);
                float offset=Range(.15f,.85f);
                float shade=Range(.81f,1);
                tint=new Color(tint.r*shade,tint.g*shade,tint.b*shade,tint.a);
                foreach(var v in board)
                {
                    var p=Vector3.Scale(size,v);
                    float along=size.y>size.x?p.y:p.x;
                    float across=size.y>size.x?p.x:p.y;
                    Add(center+rotation*p,tint,new(offset+across+p.z*.31f,.5f+along));
                }
                foreach(int index in indices)triangles.Add(start+index);
            }

            void Pin(Vector3 center,int side)
            {
                Color brass=new(.88f,.51f,.13f,.75f);
                int start=vertices.Count;
                Add(center+Vector3.forward*(side*.007f),brass);
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI/4;
                    Add(center+.011f*new Vector3(Mathf.Cos(a),side*Mathf.Sin(a),0),brass);
                    Tri(start,start+1+j,start+1+(j+1)%8);
                }
            }

            // Two-colour orchard stamp, printed on the front of the middle plank.
            void Stamp()
            {
                Color ink=new(.028f,.119f,.105f,0), sun=new(.74f,.108f,.032f,0);
                void Print(float x,float y,Color c)=>Add(new(x,.23f+y,.316f),c);
                void Band(float x,float y,float end,float top,Color tint)
                {
                    int k=vertices.Count;
                    Print(x,y,tint); Print(end,y,tint); Print(end,top,tint); Print(x,top,tint);
                    Tri(k,k+1,k+2); Tri(k,k+2,k+3);
                }
                int center=vertices.Count;
                Print(0,-.005f,sun);
                for(int j=0;j<=16;j++)
                {
                    float a=j*Mathf.PI/16;
                    Print(.046f*Mathf.Cos(a),-.005f+.046f*Mathf.Sin(a),sun);
                    if(j>0)Tri(center,center+j,center+j+1);
                }
                Band(-.125f,-.02f,.125f,-.011f,ink);
                Band(-.071f,-.035f,.071f,-.027f,ink);
                Band(-.03f,-.048f,.03f,-.042f,ink);
                foreach(int sign in new[]{-1,1})
                {
                    Band(sign*.091f-.032f,.003f,sign*.091f+.032f,.01f,ink);
                    Band(sign*.22f-.053f,-.007f,sign*.22f+.053f,.004f,ink);
                }
            }

            static readonly Vector2[] Profile={
                new(0,-.69f),new(.45f,-.79f),new(.66f,-.69f),new(.92f,-.26f),
                new(1,.18f),new(.91f,.59f),new(.68f,.81f),new(.38f,.87f),new(.17f,.69f),new(0,.63f)
            };
            void Apple(Vector3 center,float radius,bool green,bool visible)
            {
                const int sides=14;
                var saved=pose;
                pose*=Matrix4x4.TRS(center,Quaternion.Euler(Range(-21,21),Range(0,360),Range(-21,21)),Vector3.one*radius);
                Color skin=green?new(.25f,.58f,.028f,.42f):new(.81f,.034f,.012f,.42f);
                Color blush=green?new(.91f,.77f,.087f,.42f):new(1,.32f,.024f,.42f);
                float warmth=Range(.19f,.68f);
                for(int ring=0;ring<Profile.Length;ring++)
                for(int j=0;j<sides;j++)
                {
                    float a=j*2*Mathf.PI/sides;
                    float wave=Mathf.Cos(a*5);
                    float r=Profile[ring].x*(1+.033f*wave);
                    float y=Profile[ring].y+.043f*r*wave;
                    Color tint=Color.Lerp(skin,blush,warmth*Mathf.Max(0,Mathf.Sin(a)+.17f*y));
                    float value=visible?Mathf.Clamp01(.72f+y*.55f):.4f;
                    int k=vertices.Count;
                    Add(new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a)),new(tint.r*value,tint.g*value,tint.b*value,tint.a));
                    if(ring==0)continue;
                    int next=j==sides-1?k+1-sides:k+1;
                    Tri(k-sides,k,next-sides); Tri(next-sides,k,next);
                }
                if(visible)
                {
                    int first=vertices.Count;
                    for(int j=0;j<5;j++)
                    {
                        float a=j*2*Mathf.PI/5;
                        Vector3 p=new(.055f*Mathf.Cos(a),.61f,.055f*Mathf.Sin(a));
                        Color bark=new(.18f,.063f,.019f,0);
                        Add(p,bark); Add(p+new Vector3(.105f,.67f,0),bark);
                        int k=first+j*2,n=first+((j+1)%5)*2;
                        Tri(k,k+1,n); Tri(n,k+1,n+1);
                    }
                    if(Range(0,1)>.44f)
                    {
                        int k=vertices.Count;
                        Color dark=new(.073f,.29f,.034f,0),light=new(.36f,.61f,.043f,0);
                        Add(new(.08f,1.1f,0),dark); Add(new(.47f,1.15f,-.34f),dark);
                        Add(new(.54f,1.3f,0),light); Add(new(.47f,1.11f,.34f),dark);
                        Add(new(1.23f,1.19f,.068f),light);
                        Tri(k,k+2,k+1); Tri(k,k+3,k+2);
                        Tri(k+2,k+4,k+1); Tri(k+3,k+4,k+2);
                    }
                }
                pose=saved;
            }

            void Crate(Vector3 origin,float turn,int contents,bool painted)
            {
                pose=Matrix4x4.TRS(origin,Quaternion.Euler(0,turn,0),Vector3.one);
                var box=new GameObject("Packing crate").AddComponent<BoxCollider>();
                box.transform.SetParent(root,false);
                box.transform.localPosition=origin;
                box.transform.localRotation=Quaternion.Euler(0,turn,0);
                box.center=new(0,.228f,0);
                box.size=new(.86f,.456f,.625f);
                Color cedar=new(.72f,.585f,.48f);
                Color rail=painted?new(.062f,.64f,.66f):new(.58f,.44f,.31f);
                Color post=new(.56f,.38f,.22f);
                Slat(new(0,.036f,0),new(.816f,.052f,.545f),post);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int j=-1;j<=1;j+=2)
                        Slat(new(.36f*j,.23f,.236f*side),new(.069f,.46f,.065f),post);
                    for(int row=0;row<3;row++)
                    {
                        float y=.076f+row*.154f;
                        Color tint=row==2?rail:cedar;
                        Slat(new(0,y,side*.293f),new(.87f,.133f,.042f),tint);
                        for(int j=-1;j<=1;j+=2)
                            Pin(new(.36f*j,y,side*.315f),side);
                        if(row<2)Slat(new(.416f*side,y,0),new(.549f,.133f,.043f),tint,90);
                    }
                    // The grip passes all the way through the end boards.
                    for(int j=-1;j<=1;j+=2)
                    {
                        Slat(new(.416f*side,.342f,.177f*j),new(.19f,.096f,.043f),rail,90);
                        Slat(new(.416f*side,.448f,.182f*j),new(.15f,.012f,.048f),rail,90);
                    }
                    Slat(new(.416f*side,.419f,0),new(.549f,.059f,.043f),rail,90);
                }
                Stamp();
                if(contents==0)return;
                // Stack from the floor to the lip, with the lower layers shaded.
                for(int layer=0;layer<3;layer++)
                for(int col=0;col<5;col++)
                for(int row=0;row<3;row++)
                {
                    float x=(col-2)*.153f+Range(-.014f,.014f);
                    float z=(row-1)*.171f+Range(-.017f,.017f);
                    float y=.135f+layer*.146f+Range(-.012f,.012f);
                    if(layer==2)y+=.043f*(1-Mathf.Abs(col-2)*.5f)+Range(-.016f,.018f);
                    Apple(new(x,y,z),Range(.071f,.082f),contents==2 || (contents==3 && col>2),layer==2);
                }
            }

            public Mesh Assemble()
            {
                Crate(new(-.451f,0,0),0,0,true);
                Crate(new(.451f,0,0),0,2,false);
                Crate(new(-.454f,.46f,0),-7,1,false);
                Crate(new(.146f,0,-1.58f),6,0,false);
                Crate(new(.146f,.46f,-1.58f),14,3,true);
                var mesh=new Mesh{name="Cedar crates and orchard apples"};
                mesh.SetVertices(vertices);
                mesh.SetUVs(0,uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
