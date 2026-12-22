using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    // The orchard stays outside the crop grid. Trunks and leaves share a draw
    // per tree, with the vertex alpha controlling the amount of wind response.
    public sealed class FarmWindbreak : MonoBehaviour
    {
        readonly Mesh[] _trees = new Mesh[5];
        Material _material;
        Texture2D _sprig;

        public void Plant()
        {
            _material = new Material(Resources.Load<Shader>("Orchard")) { enableInstancing=true };
            _material.mainTexture = _sprig = Sprig();
            for (int i=0;i<_trees.Length;i++) _trees[i] = Grow(i+54);
            var rng = new System.Random(913);
            float Rand(float lo,float hi) => Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            void Place(float x,float z,float size)
            {
                var tree = new GameObject("Windbreak",typeof(MeshFilter),typeof(MeshRenderer));
                tree.transform.SetParent(transform,false);
                tree.transform.localPosition = new(x,-.17f,z);
                tree.transform.localScale = Vector3.one*size;
                tree.transform.localRotation = Quaternion.Euler(0,Rand(0,360),0);
                tree.GetComponent<MeshFilter>().sharedMesh = _trees[rng.Next(_trees.Length)];
                var renderer = tree.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                var trunk = tree.AddComponent<CapsuleCollider>();
                trunk.center = new(0,1.65f,0);
                trunk.height = 3.3f;
                trunk.radius = .28f;
            }
            for(int side=-1;side<=1;side+=2)
            {
                Place(side*5.8f,-16.3f,Rand(.95f,1.2f));
                for(int i=0;i<17;i++)
                {
                    float x = side*(9+i*5.2f+Rand(-1,1));
                    Place(x,Rand(-42,-36),Rand(.68f,1.42f));
                    Place(x+2,Rand(-58,-45),Rand(1.1f,2.1f));
                }
                for(int j=0;j<6;j++)
                    Place(side*Rand(74f,79f),-9-j*5.8f,Rand(1.24f,1.84f));
                for(int i=0;i<8;i++)
                    Place(side*Rand(2.6f,38f),Rand(-92,-61),Rand(1.15f,2.25f));
                for(int i=0;i<45;i++)
                    Place(side*(FarmWorld.FieldWidth*.5f+Rand(14,40)),Rand(-5,FarmWorld.FieldDepth+5),Rand(1.3f,2.4f));
            }
        }

        static Texture2D Sprig()
        {
            const int width=512;
            var pixels=new Color32[width*width];
            var random=new System.Random(210);
            // Draw tapered blades directly in UV space, with a pale fold down each blade.
            void Blade(Vector2 from,Vector2 to,float radius,float light)
            {
                var axis=(to-from).normalized;
                var across=new Vector2(-axis.y,axis.x);
                float length=Vector2.Distance(from,to);
                int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(from.x,to.x)-radius));
                int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(from.y,to.y)-radius));
                int x1=Mathf.Min(width,Mathf.CeilToInt(Mathf.Max(from.x,to.x)+radius));
                int y1=Mathf.Min(width,Mathf.CeilToInt(Mathf.Max(from.y,to.y)+radius));
                for(int y=y0;y<y1;y++)
                for(int x=x0;x<x1;x++)
                {
                    var d=new Vector2(x,y)-from;
                    float t=Vector2.Dot(d,axis)/length;
                    if(t<=0 || t>=1) continue;
                    float s=Vector2.Dot(d,across)/radius;
                    if(Mathf.Abs(s)>Mathf.Sin(t*Mathf.PI)*(.94f+.06f*Mathf.Sin(t*33))) continue;
                    float c=light*(.73f+.25f*t+(s>0?.11f:0)+(Mathf.Abs(s)<.045f?.14f:0));
                    pixels[x+y*width]=new Color(c,c,c,1);
                }
            }
            Blade(new(256,1),new(256,493),6,.54f);
            for(int side=-1;side<=1;side+=2)
            for(int branch=0;branch<7;branch++)
            {
                var start=new Vector2(256,22+branch*52);
                float offset=188*Mathf.Sin((branch+1)*Mathf.PI/8);
                var end=start+new Vector2(side*offset,118+random.Next(-25,22));
                Blade(start,end,4,.66f);
                for(int j=0;j<9;j++)
                {
                    var root=Vector2.Lerp(start,end,j/9f);
                    float a=side*(j%2==0?.12f:1.43f)+random.Next(-22,23)*.01f;
                    var tip=root+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*random.Next(42,84);
                    Blade(root,tip,random.Next(13,25),random.Next(61,108)*.01f);
                }
            }
            Blade(new(256,376),new(256,510),26,.96f);
            var texture=new Texture2D(width,width,TextureFormat.RGBA32,true,true)
                {name="Orchard leaf sprays",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        static Mesh Grow(int seed)
        {
            var rng = new System.Random(seed);
            float R(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            var v = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color32>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            Vector3 up = Vector3.up;
            Vector3 Rad(float angle)=>new(Mathf.Cos(angle),0,Mathf.Sin(angle));
            void Point(Vector3 p, Vector3 normal, Color c, float flex, float u=0, float t=0)
            {
                v.Add(p); normals.Add(normal.normalized); c.a=flex; colors.Add(c);
                uv.Add(new Vector2(u,t));
            }
            void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
            void Limb(Vector3 root, Vector3 end, float width,float taper)
            {
                var axis=(end-root).normalized;
                var right=Vector3.Cross(axis,Vector3.forward).normalized;
                var other=Vector3.Cross(right,axis);
                int start=v.Count;
                for(int j=0;j<9;j++)
                {
                    float angle=j*Mathf.PI*2/9;
                    Vector3 n=right*Mathf.Cos(angle)+other*Mathf.Sin(angle);
                    Color bark=new Color(.245f,.184f,.162f)*R(.75f,1.26f);
                    Point(root+n*width,n,bark,0);
                    Point(end+n*taper,n,bark*1.2f,0);
                    int a=start+j*2,b=start+((j+1)%9)*2;
                    Tri(a,a+1,b); Tri(b,a+1,b+1);
                }
            }
            Color baseHue = seed%5==0 ? new Color(.82f,.39f,.074f) :
                Color.Lerp(new Color(.066f,.47f,.24f),new Color(.32f,.65f,.081f),R(0,1));
            void Spray(Vector3 center,float radius)
            {
                // A dense core with a loose shell of overlapping, folded leaves.
                float twist=R(0,6.28f);
                for(int j=0;j<155;j++)
                {
                    float y=1-(j+.5f)*2/155;
                    Vector3 outDir=Rad(j*2.39996f+twist)*Mathf.Sqrt(1-y*y)+up*y;
                    var side=Vector3.Cross(outDir,up).normalized;
                    var rise=Vector3.Cross(side,outDir);
                    var roll=Quaternion.AngleAxis(64*Mathf.Sin(j*7.47f),outDir);
                    side=roll*side;
                    rise=roll*rise;
                    float scale=radius*R(.25f,.49f);
                    var p = center + Vector3.Scale(outDir,new Vector3(1,.62f,1))*R(.52f,1.11f)*radius;
                    var n = (outDir+up*.37f+side*R(-.21f,.21f)).normalized;
                    Color tint = baseHue*R(.81f,1.18f)*Mathf.Lerp(.53f,1.25f,(y+1)*.5f);
                    int k=v.Count;
                    Point(p-rise*scale,n,tint*.8f,.25f,.5f,0);
                    Point(p-side*scale*.93f,n-side*.28f,tint,.68f,0,.5f);
                    Point(p+outDir*scale*.4f,n,tint,.63f,.5f,.5f);
                    Point(p+side*scale*.93f,n+side*.28f,tint*1.09f,.7f,1,.5f);
                    Point(p+rise*scale+outDir*scale*.32f,n,tint*1.14f,1,.5f,1);
                    Tri(k,k+1,k+2); Tri(k,k+2,k+3);
                    Tri(k+1,k+4,k+2); Tri(k+2,k+4,k+3);
                }
            }
            var knee = new Vector3(R(-.25f,.25f),1.8f,R(-.22f,.22f));
            var fork = knee+new Vector3(R(-.4f,.4f),1.3f,R(-.42f,.42f));
            Limb(Vector3.zero,knee,.4f,.24f);
            Limb(knee,fork,.26f,.18f);
            for(int i=0;i<6;i++) Limb(up*.56f,Rad(i*1.047f)*R(.6f,1.04f),.2f,.058f);
            for(int i=0;i<11;i++)
            {
                Vector3 dir=Rad(i*2.39996f);
                Vector3 start=Vector3.Lerp(knee,fork,Mathf.Min(1,i*.22f));
                Vector3 branch=start+dir*R(.67f,1.31f)+up*R(.54f,1.22f);
                Vector3 end=branch+dir*(1.15f-i*.08f)+up*(.5f+i*.17f);
                Limb(start,branch,.155f,.09f);
                Limb(branch,end,.1f,.032f);
                Spray(end,R(1.16f,1.82f));
            }
            Spray(fork+up*2.94f,1.88f);
            Spray(new Vector3(1.2f,.32f,.7f),.91f);
            Spray(new Vector3(-.64f,.16f,.43f),.68f);
            var mesh = new Mesh {name="Orchard maple "+seed};
            mesh.SetVertices(v); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0,uv); mesh.SetTriangles(tris,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
        void OnDestroy()
        {
            foreach(var mesh in _trees) Destroy(mesh);
            Destroy(_material);
            Destroy(_sprig);
        }
    }
}
