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
        readonly Mesh[] distant=new Mesh[5];
        Material _material;
        Texture2D _sprig;
        Material _drift;
        Mesh _leaves;

        public void Plant()
        {
            _material = new Material(Resources.Load<Shader>("Orchard")) { enableInstancing=true };
            _material.mainTexture = _sprig = Sprig();
            _material.SetTexture("_Bark",Resources.Load<Texture2D>("Textures/Generated/CedarGrain"));
            for (int i=0;i<_trees.Length;i++) {_trees[i]=Grow(i+54);distant[i]=Grow(i+54,true);}
            _drift=new Material(Resources.Load<Shader>("MapleDrift")) { enableInstancing=true };
            _leaves=FallingLeaves();
            var rng = new System.Random(913);
            float Rand(float lo,float hi) => Mathf.Lerp(lo,hi,(float)rng.NextDouble());
            void Place(float x,float z,float size,bool outer=false,float ground=0)
            {
                if(ground==0 && z<-33 && z>-52 && Mathf.Abs(x)<98)z-=20;
                if(z<-46 && z>-70 && Mathf.Abs(x+36)<18)z-=25;
                var hut=TestWorkshop.Site;
                if(Mathf.Abs(x-hut.x)<4 && Mathf.Abs(z-hut.z)<5.5f)x=hut.x-6;
                var tree = new GameObject("Windbreak",typeof(MeshFilter),typeof(MeshRenderer));
                tree.transform.SetParent(transform,false);
                tree.transform.localPosition = new(x,ground-.17f,z);
                tree.transform.localScale = Vector3.one*size;
                tree.transform.localRotation = Quaternion.Euler(0,Rand(0,360),0);
                int variety=rng.Next(_trees.Length);
                tree.GetComponent<MeshFilter>().sharedMesh=_trees[variety];
                var renderer = tree.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = _material;
                renderer.shadowCastingMode = ShadowCastingMode.TwoSided;
                if(outer)
                {
                    tree.name="Boundary maple";
                    var far=new GameObject("Distant canopy",typeof(MeshFilter),typeof(MeshRenderer));
                    far.transform.SetParent(tree.transform,false);
                    far.GetComponent<MeshFilter>().sharedMesh=distant[variety];
                    var low=far.GetComponent<MeshRenderer>();
                    low.sharedMaterial=_material;
                    low.shadowCastingMode=ShadowCastingMode.Off;
                    var lod=tree.AddComponent<LODGroup>();
                    lod.SetLODs(new[]{new LOD(.129f,new Renderer[]{renderer}),new LOD(0,new Renderer[]{low})});
                    lod.RecalculateBounds();
                }
                var trunk = tree.AddComponent<CapsuleCollider>();
                trunk.center = new(0,1.65f,0);
                trunk.height = 3.3f;
                trunk.radius = .28f;
                if(!outer && Mathf.Abs(x)<85 && z>-58)
                {
                    var litter=new GameObject("Maple keys",typeof(MeshFilter),typeof(MeshRenderer));
                    litter.transform.SetParent(tree.transform,false);
                    litter.GetComponent<MeshFilter>().sharedMesh=_leaves;
                    var scatter=litter.GetComponent<MeshRenderer>();
                    scatter.sharedMaterial=_drift;
                    scatter.shadowCastingMode=ShadowCastingMode.Off;
                    scatter.receiveShadows=false;
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                Place(side<0?-12.25f:26.8f,-16.9f,Rand(.95f,1.2f));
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
            }
            // Both road mouths sit below a wooded ridge that bends into the
            // south windbreak. Leave the opening and approach lanes clear.
            for(int side=-1;side<=1;side+=2)
            {
                foreach(int flank in new[]{-1,1})
                    for(int j=0;j<4;j++)
                        Place(side*Rand(67.8f,69.1f),-42+flank*(9+j*3.7f),Rand(.57f,.89f),true,.01f);
                for(int row=0;row<3;row++)
                for(int i=0;i<13;i++)
                {
                    float across=-32+i*5.35f+Rand(-1,1);
                    float depth=5+row*6+Rand(-1,1);
                    Place(side*(73+depth),across-42,Rand(.94f,1.6f),true,Ridge(across,depth)-.28f);
                }
                for(int row=0;row<2;row++)
                for(int i=0;i<=12;i++)
                {
                    float angle=i*Mathf.PI/24;
                    float radius=31+row*7+Rand(-1,1);
                    Place(side*(51+radius*Mathf.Cos(angle)),-65-radius*Mathf.Sin(angle),Rand(1.38f,2.25f),true);
                }
            }
            // Stop at the inside edge of the first staggered row, even in flight.
            const float edge=FarmWorld.FieldWidth*.5f+9, back=-96, far=FarmWorld.FieldDepth+9;
            void Border(Vector3 centre,Vector3 size)
            {
                var wall=new GameObject("Tree line").AddComponent<BoxCollider>();
                wall.transform.SetParent(transform,false);
                wall.center=centre;wall.size=size;
            }
            foreach(int side in new[]{-1,1})
                Border(new(side*(edge+1),95,(back+far)*.5f),new(2,210,far-back+4));
            foreach(float end in new[]{back-1,far+1})
                Border(new(0,95,end),new(edge*2+4,210,2));
            // Two staggered rows behind the shop and beyond the last crop on all sides.
            // Leave the barn apron, road and tunnel portals clear.
            for(int band=0;band<2;band++)
            {
                float w=FarmWorld.FieldWidth*.5f+12+band*12;
                float south=-99-band*12,north=FarmWorld.FieldDepth+12+band*12;
                void Edge(Vector3 start,Vector3 end)
                {
                    int count=Mathf.CeilToInt(Vector3.Distance(start,end)/9.4f);
                    for(int i=0;i<count;i++)
                    {
                        var point=Vector3.Lerp(start,end,(i+band*.5f)/count);
                        float size=Rand(1.56f,2.45f)+band*.58f;
                        Place(point.x+Rand(-2,2),point.z+Rand(-2,2),size,true);
                    }
                }
                Vector3 a=new(-w,0,south),b=new(w,0,south),c=new(w,0,north),d=new(-w,0,north);
                Edge(a,b);Edge(b,c);Edge(c,d);Edge(d,a);
            }
        }

        internal static float Ridge(float across,float depth)
        {
            float shoulder=Mathf.SmoothStep(1,0,Mathf.InverseLerp(8,40,Mathf.Abs(across)));
            float crown=Mathf.Sin(Mathf.PI*Mathf.Clamp01(depth/38));
            float rise=7.9f+4.2f*crown+1.1f*Mathf.Sin(across*.33f+depth*.16f)*crown;
            return Mathf.Lerp(-.45f,rise,shoulder)*Mathf.SmoothStep(1,0,Mathf.InverseLerp(21,36,depth));
        }

        // The leaf outline is folded about the midrib. Each instance keeps its
        // own motion phase in UV1 and shares one mesh across the orchard.
        static Mesh FallingLeaves()
        {
            var outline=new Vector2[]{
                new(0,-.86f),new(.08f,-.34f),new(.61f,-.46f),new(.48f,-.18f),
                new(.93f,.18f),new(.56f,.22f),new(.53f,.55f),new(.26f,.31f),
                new(.29f,.73f),new(.15f,.69f),new(0,1.12f)
            };
            var v=new List<Vector3>();
            var path=new List<Vector2>();
            var color=new List<Color>();
            var triangles=new List<int>();
            for(int i=0;i<11;i++)
            {
                Color pigment=Color.Lerp(new Color(.92f,.28f,.039f),new Color(1,.77f,.12f),Mathf.Repeat(.39f*i,1));
                for(int side=-1;side<=1;side+=2)
                {
                    int first=v.Count;
                    v.Add(new(0,-.07f,0)); path.Add(new(i,0)); color.Add(pigment*1.2f);
                    for(int j=0;j<outline.Length;j++)
                    {
                        var p=outline[j];
                        v.Add(new(p.x*side,p.y,.38f*p.x+.09f*p.y*p.y));
                        path.Add(new(i,0));
                        color.Add(pigment*(side==1?.91f:.68f));
                        if(j==0)continue;
                        triangles.Add(first);triangles.Add(first+j);triangles.Add(first+j+1);
                    }
                }
            }
            var mesh=new Mesh {name="Falling maple leaves"};
            mesh.SetVertices(v);mesh.SetColors(color);mesh.SetUVs(0,path);
            mesh.SetTriangles(triangles,0);
            mesh.bounds=new Bounds(new(0,3,0),new(14,8,14));
            mesh.UploadMeshData(true);
            return mesh;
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
            for(int branch=0;branch<5;branch++)
            {
                var start=new Vector2(256,34+branch*76);
                float offset=149*Mathf.Sin((branch+1)*Mathf.PI/6);
                var end=start+new Vector2(side*offset,118+random.Next(-25,22));
                Blade(start,end,4,.66f);
                for(int j=0;j<5;j++)
                {
                    var root=Vector2.Lerp(start,end,j/5f);
                    float a=side*(j%2==0?.12f:1.43f)+random.Next(-22,23)*.01f;
                    var tip=root+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*random.Next(55,97);
                    Blade(root,tip,random.Next(14,26),random.Next(61,108)*.01f);
                }
            }
            Blade(new(256,376),new(256,510),26,.96f);
            var texture=new Texture2D(width,width,TextureFormat.RGBA32,true,true)
                {name="Orchard leaf sprays",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        static Mesh Grow(int seed,bool far=false)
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
            // Give the wood its own random stream so detail changes don't move branches.
            var barkNoise=new System.Random(seed*17);
            void Limb(Vector3 root, Vector3 end, float width,float taper)
            {
                var axis=(end-root).normalized;
                var right=Vector3.Cross(axis,Mathf.Abs(axis.z)>.94f?Vector3.right:Vector3.forward).normalized;
                var other=Vector3.Cross(right,axis);
                if(far && width<.08f)return;
                int sides=far?4:width>.15f ? 14 : 7;
                float length=(end-root).magnitude;
                int start=v.Count;
                for(int j=0;j<=sides;j++)
                {
                    float angle=j%sides*Mathf.PI*2/sides;
                    Vector3 n=right*Mathf.Cos(angle)+other*Mathf.Sin(angle);
                    float flute=.94f+.12f*Mathf.Cos(angle*5+seed);
                    Color bark=new Color(.34f,.218f,.156f)*(.8f+.32f*(float)barkNoise.NextDouble());
                    float around=j/(float)sides;
                    Point(root+n*(width*flute),n,bark,0,0,around);
                    Point(end+n*(taper*flute),n,bark*1.12f,0,length*.42f,around);
                    if(j==sides)continue;
                    int a=start+j*2;
                    Tri(a,a+1,a+2); Tri(a+2,a+1,a+3);
                }
            }
            Color baseHue=(seed%5) switch
            {
                0=>new Color(.89f,.325f,.043f),
                1=>new Color(.084f,.43f,.215f),
                2=>new Color(.42f,.62f,.064f),
                3=>new Color(.18f,.526f,.092f),
                _=>new Color(.116f,.48f,.187f)
            };
            void Spray(Vector3 center,float radius,int cards,float warmth)
            {
                float twist=R(0,6.28f);
                Vector3 stretch=new(R(.78f,1.22f),R(.51f,.73f),R(.82f,1.14f));
                for(int j=0;j<cards;j++)
                {
                    float y=1-(j+.5f)*2/cards;
                    Vector3 outDir=Rad(j*2.39996f+twist)*Mathf.Sqrt(1-y*y)+up*y;
                    var side=Vector3.Cross(outDir,up).normalized;
                    var rise=Vector3.Cross(side,outDir);
                    var roll=Quaternion.AngleAxis(74*Mathf.Sin(j*7.47f),outDir);
                    side=roll*side;
                    rise=roll*rise;
                    float lobe=Mathf.Sin(twist+outDir.x*4.7f+outDir.z*2.9f)*Mathf.Cos(y*6.7f);
                    float scale=radius*R(.305f,.60f);
                    float distance=R(.31f,1.12f)+.26f*lobe;
                    var p=center+Vector3.Scale(outDir,stretch)*distance*radius;
                    // Turn the outer twigs outward, keeping their bases inside the crown.
                    float reach=Mathf.SmoothStep(0,1,(distance-.62f)*2);
                    rise=Vector3.Slerp(rise,outDir,.67f*reach);
                    p-=outDir*(scale*reach*.35f);
                    var n=(outDir+up*.52f+side*R(-.19f,.19f)).normalized;
                    float light=Mathf.Clamp01((p.y-2)*.18f+.28f*y+warmth+.21f*lobe);
                    Color tint=Color.Lerp(baseHue*new Color(.54f,.77f,1.12f),
                        baseHue*new Color(1.28f,1.12f,.8f)+new Color(.14f,.081f,.008f),light);
                    tint*=R(.83f,1.09f);
                    if(far && j%10!=0)continue;
                    if(far)scale*=2.23f;
                    int k=v.Count;
                    // A loose folded twig. Map the entire spray to keep the outer leaves intact.
                    Point(p-rise*scale-side*scale,n-side*.28f,tint*.78f,.22f,0,0);
                    Point(p-rise*scale+side*scale,n+side*.28f,tint*.8f,.22f,1,0);
                    Point(p+rise*scale+side*scale,n+side*.28f,tint*1.08f,.92f,1,1);
                    Point(p+rise*scale-side*scale,n-side*.28f,tint*1.1f,.95f,0,1);
                    Point(p+outDir*scale*(.39f-.26f*reach),n,tint,.58f,.5f,.5f);
                    Tri(k,k+1,k+4); Tri(k+1,k+2,k+4);
                    Tri(k+2,k+3,k+4); Tri(k+3,k,k+4);
                }
            }
            Vector3 knee=new(R(-.22f,.22f),1.67f,R(-.21f,.21f));
            Vector3 fork=knee+new Vector3(R(-.47f,.47f),1.39f,R(-.4f,.4f));
            Limb(Vector3.zero,knee,.39f,.235f);
            Limb(knee-up*.115f,fork,.244f,.149f);
            for(int i=0;i<7;i++) Limb(up*.55f,Rad(i*.898f)*R(.52f,.97f),.18f,.044f);
            for(int i=0;i<12;i++)
            {
                Vector3 dir=Rad(i*2.39996f);
                Vector3 lateral=Vector3.Cross(dir,up);
                Vector3 start=Vector3.Lerp(knee,fork,Mathf.Min(1,i*.19f));
                Vector3 branch=start+dir*R(.63f,1.16f)+up*R(.57f,1.19f);
                Vector3 end=branch+dir*(1.23f-i*.071f)+up*(.51f+i*.139f);
                Limb(start-dir*.08f,branch,.144f,.079f);
                Limb(branch-dir*.06f,end,.087f,.031f);
                Spray(end,R(1.03f,1.46f),75,0);
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 node=Vector3.Lerp(branch,end,R(.12f,.72f));
                    Vector3 twig=node+lateral*(j*R(.58f,1.26f))+dir*R(.19f,.78f)+up*R(.08f,.92f);
                    Limb(node,twig,.053f,.012f);
                    Spray(twig,R(.64f,1.03f),35,R(-.18f,.29f));
                }
            }
            Spray(fork+up*2.84f,1.36f,88,.12f);
            Spray(new Vector3(1.2f,.32f,.7f),.91f,70,.11f);
            Spray(new Vector3(-.64f,.16f,.43f),.68f,56,.15f);
            var mesh = new Mesh {name="Orchard maple "+seed};
            mesh.SetVertices(v); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(0,uv); mesh.SetTriangles(tris,0);
            mesh.UploadMeshData(true);
            return mesh;
        }
        void OnDestroy()
        {
            foreach(var mesh in distant)Destroy(mesh);
            foreach(var mesh in _trees) Destroy(mesh);
            Destroy(_material);
            Destroy(_sprig);
            Destroy(_leaves);
            Destroy(_drift);
        }
    }
}
