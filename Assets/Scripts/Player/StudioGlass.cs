using UnityEngine;

namespace SmokeYourHeartOut
{
    // Shared, reusable profiles for first-person glass. Dimensions are in prop space.
    internal static class StudioGlass
    {
        static Mesh rim, foot, cup, loop, inlet, water, core, beaker, rig, funnel, neck, pipe, side, bucket, stem, sleeve, reservoir;

        // Profiles traced by eye from the reference photographs. The return
        // contour inside each lip leaves an open bore and a rounded glass wall.
        static Mesh Spin(string name, params Vector2[] section) => ProceduralArt.BuildLatheMesh(name,section,64);
        public static Mesh Beaker => beaker ? beaker : beaker = Spin("Flame polished beaker",
            new(0,-.092f),new(.151f,-.092f),new(.18f,-.087f),new(.198f,-.077f),new(.202f,-.064f),
            new(.198f,-.042f),new(.16f,.085f),new(.117f,.203f),new(.088f,.278f),new(.08f,.32f),
            new(.078f,.365f),new(.078f,.923f),new(.082f,.932f),new(.094f,.946f),new(.096f,.964f),
            new(.091f,.978f),new(.076f,.987f),new(.062f,.986f),new(.054f,.977f),new(.054f,.957f),
            new(.063f,.923f),new(.063f,.35f),new(.071f,.309f));
        public static Mesh Stem => stem ? stem : stem = Spin("Ground joint",
            new(.019f,-.26f),new(.024f,-.255f),new(.024f,-.045f),new(.038f,-.031f),new(.045f,-.02f),
            new(.046f,.04f),new(.05f,.05f),new(.049f,.067f),new(.038f,.072f),new(.032f,.06f),new(.018f,-.26f));
        public static Mesh Sleeve => sleeve ? sleeve : sleeve = Spin("Frosted socket",
            new(.033f,-.056f),new(.041f,-.05f),new(.047f,.041f),new(.049f,.055f),new(.035f,.055f),new(.033f,-.056f));
        public static Mesh Rig => rig ? rig : rig = Spin("Twin globe",
            new(0,-.045f),new(.055f,-.04f),new(.062f,-.018f),new(.116f,.009f),new(.152f,.04f),
            new(.172f,.077f),new(.18f,.119f),new(.172f,.159f),new(.146f,.185f),new(.134f,.202f),
            new(.139f,.224f),new(.16f,.248f),new(.17f,.283f),new(.163f,.318f),new(.142f,.351f),
            new(.11f,.375f),new(.056f,.389f),new(.041f,.405f),new(.039f,.469f));
        public static Mesh Funnel => funnel ? funnel : funnel = Spin("Vortex chamber",
            new(.036f,.396f),new(.053f,.414f),new(.124f,.509f),new(.16f,.548f),new(.177f,.564f),
            new(.18f,.586f),new(.171f,.6f),new(.144f,.61f),new(.096f,.618f),new(.079f,.633f),
            new(.087f,.645f),new(.117f,.651f),new(.121f,.668f),new(.099f,.677f),new(.038f,.685f));
        public static Mesh Mouth => neck ? neck : neck = Curve("Bent neck",
            new(0,.667f,0),new(0,.784f,0),new(.021f,.815f,-.025f),new(.095f,.866f,-.068f),.037f);
        public static Mesh Bridge => pipe ? pipe : pipe = Curve("Quartz bridge",
            new(-.261f,.52f,0),new(-.26f,.699f,0),new(-.285f,.716f,0),new(-.431f,.716f,0),.029f,.43f,0);
        public static Mesh Bypass => side ? side : side = Curve("Side bypass",
            new(.148f,.078f,0),new(.331f,.088f,0),new(.324f,.21f,0),new(.144f,.222f,0),.023f);
        public static Mesh Bucket => bucket ? bucket : bucket = Spin("Clear quartz bucket",
            new(0,-.096f),new(.055f,-.096f),new(.067f,-.091f),new(.07f,-.078f),new(.073f,.077f),
            new(.077f,.084f),new(.063f,.084f),new(.058f,-.065f),new(.055f,-.076f),new(0,-.076f));
        public static Mesh Reservoir => reservoir ? reservoir : reservoir = Spin("Globe water",
            new(0,-.018f),new(.08f,.008f),new(.133f,.04f),new(.154f,.076f),new(.16f,.109f),
            new(.155f,.135f),new(.145f,.126f),new(.134f,.124f),new(.123f,.124f),
            new(.112f,.124f),new(.101f,.124f),new(.09f,.124f),new(.079f,.124f),
            new(.068f,.124f),new(.057f,.124f),new(.046f,.124f),new(.035f,.124f),
            new(.024f,.124f),new(.013f,.124f),new(0,.124f));

        public static Mesh Rim => rim ? rim : rim = ProceduralArt.BuildLatheMesh("Rolled edge", new Vector2[]
        {
            new(.79f,-.15f),new(.94f,-.12f),new(1,0),new(.94f,.13f),new(.83f,.17f),
            new(.69f,.13f),new(.63f,0),new(.68f,-.13f),new(.79f,-.15f)
        }, 40);

        public static Mesh Foot => foot ? foot : foot = ProceduralArt.BuildLatheMesh("Weighted foot", new Vector2[]
        {
            new(0,-.041f),new(.213f,-.041f),new(.234f,-.035f),new(.242f,-.021f),
            new(.237f,-.008f),new(.218f,0),new(.175f,.009f),new(0,.01f)
        }, 40);

        public static Mesh Cup => cup ? cup : cup = ProceduralArt.BuildLatheMesh("Flared cup", new Vector2[]
        {
            new(0,-.075f),new(.029f,-.075f),new(.035f,-.04f),new(.063f,-.007f),
            new(.072f,.035f),new(.077f,.055f),new(.055f,.055f),new(.05f,.01f),new(0,0)
        }, 32);

        public static Mesh Liquid => water ? water : water = ProceduralArt.BuildLatheMesh("Water with meniscus", new Vector2[]
        {
            new(0,-.062f),new(.154f,-.062f),new(.178f,-.05f),new(.165f,-.002f),
            new(.131f,.111f),new(.122f,.131f),new(.113f,.124f),new(.102f,.124f),
            new(.091f,.124f),new(.08f,.124f),new(.069f,.124f),new(.058f,.124f),
            new(.047f,.124f),new(.036f,.124f),new(.025f,.124f),new(.014f,.124f),new(0,.124f)
        }, 48);

        public static Mesh Chamber => core ? core : core = ProceduralArt.BuildLatheMesh("Vapor bell", new Vector2[]
        {
            new(0,0),new(.091f,.008f),new(.109f,.035f),new(.096f,.074f),
            new(.048f,.098f),new(.037f,.207f),new(0,.218f)
        }, 28);

        static readonly Vector3 A = new(-.103f,.348f,-.08f), B = new(-.172f,.437f,-.213f);
        static readonly Vector3 C = new(.044f,.536f,-.202f), D = new(.035f,.578f,-.136f);
        public static Mesh Return => loop ? loop : loop = Curve("Violet return", A,B,C,D,.035f);
        public static Vector3 OnReturn(float t) => Bezier(A,B,C,D,t);
        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1-t;
            return a*(u*u*u)+b*(3*u*u*t)+c*(3*u*t*t)+d*(t*t*t);
        }
        static Mesh diffuser, bubbles;
        public static Mesh Diffuser => diffuser ? diffuser : diffuser = Curve("Inner return",
            new(-.125f,.288f,0),new(-.044f,.28f,0),new(-.049f,.21f,0),new(-.049f,.061f,0),.018f,.76f,1);

        // One shared mesh for both streams. The glass vertex shader moves each
        // sphere from its outlet to the same tilted waterline used by the tank.
        public static Mesh Bubbles
        {
            get
            {
                if(bubbles)return bubbles;
                const int count=23;
                var batch=new FarmCraft();
                for(int i=0;i<count;i++)
                    batch.Skin(12,8,(u,v)=>{
                        float longitude=2*Mathf.PI*u, latitude=Mathf.PI*(v-.5f);
                        float r=Mathf.Cos(latitude);
                        return new Vector3(Mathf.Sin(longitude)*r,Mathf.Sin(latitude),-Mathf.Cos(longitude)*r);
                    },true);
                bubbles=batch.Bake("Rising pearls");
                var seeds=new Vector2[bubbles.vertexCount];
                for(int i=0;i<seeds.Length;i++)
                {
                    int k=i*count/seeds.Length;
                    seeds[i]=new Vector2(k+.5f,Mathf.Repeat(.618034f*k+.31f,1));
                }
                bubbles.uv2=seeds;
                bubbles.bounds=new Bounds(Vector3.up*.068f,new Vector3(.36f,.27f,.36f));
                return bubbles;
            }
        }

        public static Mesh Inlet => inlet ? inlet : inlet = Curve("Swept inlet",
            new(-.125f,.288f,0),new(-.288f,.332f,0),new(-.26f,.224f,0),new(-.26f,.438f,0),.037f,.76f,.49f);

        static Mesh Curve(string name, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float radius,float startPath=0,float endPath=0)
        {
            const int spans=40, sides=24;
            Vector3[] points=new Vector3[(spans+1)*sides];
            Vector3[] normals=new Vector3[points.Length];
            int[] triangles=new int[spans*sides*6];
            var uv=new Vector2[points.Length];
            int k=0;
            for(int j=0;j<=spans;j++)
            {
                float t=j/(float)spans, u=1-t;
                Vector3 center = Bezier(a,b,c,d,t);
                Vector3 axis = ((b-a)*(u*u)+(c-b)*(2*t*u)+(d-c)*(t*t)).normalized;
                Vector3 cross = Vector3.Cross(axis,Vector3.forward).normalized;
                Vector3 radial = Vector3.Cross(cross,axis);
                for(int i=0;i<sides;i++)
                {
                    float angle=2*Mathf.PI*i/sides;
                    int start=j*sides+i;
                    uv[start]=new(Mathf.Lerp(startPath,endPath,t),Mathf.Sin(angle));
                    normals[start]=radial*Mathf.Cos(angle)+cross*Mathf.Sin(angle);
                    points[start]=center+normals[start]*radius;
                    if(j==spans) continue;
                    int next=j*sides+(i+1)%sides;
                    triangles[k++]=start; triangles[k++]=next; triangles[k++]=start+sides;
                    triangles[k++]=next; triangles[k++]=next+sides; triangles[k++]=start+sides;
                }
            }
            return new Mesh { name=name, vertices=points, uv=uv, normals=normals, triangles=triangles };
        }
    }
}
