using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket : MonoBehaviour
    {
        const int Price=84000;
        static readonly Vector3 Window=new(-36,0,-61.5f);
        public static bool Near(Vector3 p)=>p.z>=-62.6f && (p-Window).sqrMagnitude<10;
        readonly System.Collections.Generic.List<Object> owned=new();
        Transform open,closed,driver;
        readonly Transform[] fills=new Transform[8];
        OrchardTruck car;
        TextMesh board;
        Material ink;
        int previous=-1;
        Transform Group(Transform parent,string title)
        {
            var t=new GameObject(title).transform;
            t.SetParent(parent,false);
            return t;
        }
        Material Keep(Material m){owned.Add(m);return m;}
        TextMesh Letter(Transform parent,string words,Vector3 at,float width,Color color)
        {
            var t=Group(parent,"Painted lettering");
            t.localPosition=at;
            var label=t.gameObject.AddComponent<TextMesh>();
            label.font=Resources.Load<Font>("Fonts/Rye-Regular");
            label.anchor=TextAnchor.MiddleCenter;
            label.fontSize=96;label.color=color;label.text=words;
            var r=t.GetComponent<MeshRenderer>();
            if(!ink)ink=Keep(new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture});
            r.sharedMaterial=ink;
            label.characterSize=width/Mathf.Max(.01f,r.localBounds.size.x);
            return label;
        }
        void Start()
        {
            var shop=Group(transform,"Cheefas Spot counter");
            shop.localPosition=new(-36,0,-64);
            shop.localRotation=Quaternion.Euler(0,180,0);
            var wood=Keep(FarmWorld.PbrMat(new Color(.91f,.69f,.44f),"farm_wood",0,.01f,new(2,1)));
            var dust=Keep(FarmWorld.PbrMat(new Color(.68f,.54f,.41f),"farm_soil",0,.012f,new(3,1)));
            var teal=Keep(FarmWorld.Mat(new Color(.025f,.235f,.21f)));
            var cream=Keep(FarmWorld.Mat(new Color(1,.84f,.56f)));
            var red=Keep(FarmWorld.Mat(new Color(.86f,.176f,.074f)));
            var black=Keep(FarmWorld.Mat(new Color(.056f,.038f,.055f)));
            var brass=Keep(FarmWorld.Mat(new Color(.99f,.54f,.096f),.42f));
            var glow=Keep(FarmWorld.Mat(new Color(1,.72f,.28f)));
            glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1,.59f,.18f)*2);
            var box=shop.gameObject.AddComponent<BoxCollider>();
            box.size=new(6,2.8f,1.51f);box.center=new(0,1.4f,-.75f);
            open=Group(shop,"Trading");closed=Group(shop,"Shuttered");
            RoundedPart(shop,"Interior",new(0,1.58f,-.06f),new(5.8f,3,.1f),black);
            RoundedPart(shop,"Kickboard",new(0,.5f,-1.16f),new(5.86f,1,.2f),teal);
            for(int i=-14;i<=14;i++)
                RoundedPart(shop,"Panel",new(i*.197f,.5f,-1.27f),new(.182f,.86f,.05f),wood);
            RoundedPart(shop,"Oak sill",new(0,1.04f,-1.03f),new(6.26f,.15f,1.12f),wood);
            RoundedPart(shop,"Apron",new(0,1.01f,-1.597f),new(6.28f,.104f,.034f),brass);
            for(int side=-1;side<=1;side+=2)
            {
                RoundedPart(shop,"Post",new(side*2.91f,1.57f,-1),new(.23f,3.2f,.29f),teal);
                for(int j=0;j<3;j++)RoundedPart(shop,"Post trim",new(side*2.91f,.24f+j*1.19f,-1),new(.27f,.116f,.33f),brass);
                RoundedPart(shop,"Shelf",new(0,1.63f+.51f*side,-.34f),new(5.66f,.1f,.51f),wood);
            }
            for(int i=-8;i<=8;i++)
            {
                float x=.389f*i;
                var cloth=i%2==0?cream:red;
                RoundedPart(shop,"Canvas",new(x,3.03f,-1.06f),new(.395f,.108f,2.18f),cloth).localRotation=Quaternion.Euler(-13,0,0);
                RoundedPart(shop,"Valance",new(x,2.69f,-2.10f),new(.39f,.29f,.076f),cloth);
                PrimitivePart(shop,PrimitiveType.Sphere,"Scallop",new(x,2.57f,-2.10f),new(.39f,.25f,.077f),cloth);
                PrimitivePart(open,PrimitiveType.Sphere,"Festival bulb",new(x,2.418f,-2.08f),Vector3.one*.083f,glow);
            }
            RoundedPart(shop,"Gilt frame",new(0,3.96f,-.42f),new(6.05f,.98f,.19f),brass);
            RoundedPart(shop,"Sign",new(0,3.96f,-.53f),new(5.91f,.84f,.08f),teal);
            Letter(shop,"CHEEFAS SPOT",new(0,3.97f,-.59f),5.28f,Palette.Cream);
            for(int i=0;i<12;i++)
                RoundedPart(closed,"Weathered shutter",new(0,1.176f+i*.126f,-1.15f),new(5.64f,.123f,.1f),dust);
            RoundedPart(closed,"Dust",new(0,1.122f,-1.03f),new(6.18f,.03f,1.1f),dust);
            for(int i=-1;i<=1;i+=2)
                RoundedPart(closed,"Batten",new(i*1.56f,1.86f,-1.276f),new(2.72f,.21f,.09f),wood).localRotation=Quaternion.Euler(0,0,22*i);
            RoundedPart(closed,"Sale board",new(0,1.84f,-1.36f),new(2.53f,.67f,.12f),cream);
            Letter(closed,"FOR SALE",new(0,1.83f,-1.44f),2.12f,Palette.BarnDark);
            RoundedPart(open,"Sales board",new(0,.561f,-1.35f),new(4.28f,.578f,.09f),teal);
            board=Letter(open,"Stock   000,000   /   420,000",new(0,.56f,-1.418f),3.33f,Palette.Cream);
            RoundedPart(open,"Till",new(1.96f,1.32f,-1.08f),new(1,.405f,.64f),teal);
            RoundedPart(open,"Register",new(1.96f,1.56f,-1.08f),new(.83f,.26f,.37f),black);
            Letter(open,"OPEN",new(1.96f,1.56f,-1.29f),.66f,Palette.Sun);
            for(int i=0;i<6;i++)RoundedPart(open,"Key",new(1.61f+i*.14f,1.46f,-1.377f),new(.104f,.063f,.12f),cream);
            var glass=Keep(new Material(Resources.Load<Shader>("PickupGlass")));
            glass.SetTexture("_Valley",Resources.Load<Texture2D>("Textures/ApricotValley"));
            glass.SetTexture("_Billows",Resources.Load<Texture2D>("Textures/SunsetBillows"));
            var green=Keep(FarmWorld.Mat(new Color(.36f,.59f,.078f)));
            var wax=Keep(FarmWorld.Mat(new Color(1,.42f,.025f),.21f));
            for(int i=0;i<fills.Length;i++)
            {
                bool dab=i>=4;
                float x=-2.44f+(i%4)*.58f+(dab?2.37f:0);
                var jar=Group(open,dab?"Dab jar":"Bud jar");
                jar.localPosition=new(x,1.13f,-.98f);
                PrimitivePart(jar,PrimitiveType.Cylinder,"Glass",new(0,.342f,0),new(.51f,.34f,.51f),glass);
                PrimitivePart(jar,PrimitiveType.Cylinder,"Neck",new(0,.69f,0),new(.45f,.04f,.45f),glass);
                for(int j=0;j<3;j++)
                    PrimitivePart(jar,PrimitiveType.Cylinder,"Ribbed lid",new(0,.723f+j*.021f,0),new(.487f,.0096f,.487f),j==1?cream:brass);
                var fill=fills[i]=Group(jar,"Contents");
                PrimitivePart(fill,PrimitiveType.Cylinder,"Fill",new(0,.27f,0),new(.425f,.263f,.425f),dab?wax:green);
                for(int j=0;j<15;j++)
                {
                    float angle=2.4f*j;
                    PrimitivePart(fill,PrimitiveType.Sphere,dab?"Amber":"Flower",new(.149f*Mathf.Cos(angle),.096f+j*.034f,.149f*Mathf.Sin(angle)),
                        dab?new(.154f,.083f,.154f):new(.17f,.193f,.17f),dab?wax:green);
                }
                RoundedPart(jar,"Tag",new(0,.26f,-.258f),new(.385f,.184f,.036f),dab?red:teal);
                Letter(jar,dab?"DABS":"BUD",new(0,.26f,-.281f),.31f,Palette.Cream);
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?-1.57f:.8f;
                RoundedPart(open,"Price card",new(x,2.09f,-.57f),new(2.15f,.43f,.08f),teal);
                Letter(open,i==0?"BUD   5":"DABS   8",new(x,2.09f,-.623f),1.44f,Palette.Cream);
            }
            var lamp=Group(open,"Counter light").gameObject.AddComponent<Light>();
            lamp.transform.localPosition=new(0,2.32f,-1.69f);lamp.range=4;lamp.intensity=2.7f;lamp.color=new(1,.64f,.31f);
            BuildRoad(wood,teal,cream,red,black,brass,glow,glass,green,wax);
            open.gameObject.SetActive(false);
        }
        void OnDestroy(){foreach(var item in owned)if(item)Destroy(item);}

        static int Capacity(GameData d)=>d.marketTier==0?420:840;
        public static string Hint(GameData d)
        {
            if(!d.marketOwned)return $"F   Buy Cheefas Spot   /   {Price:N0} vibes";
            string action=d.marketTier switch {0=>"F  Storage 126k",1=>"F  Auto 336k",_=>"Auto restock on"};
            return $"Reserve {d.marketReserve}   {(d.marketTier<2?"E  Bud   Shift+E  Dabs   ":"")}{action}";
        }
        static bool CanUse(GameManager g)=>Near(g.Player.transform.position) && !g.Paused && !g.RaidActive && g.Started && (!g.Coop || g.Coop.Ready);
        public static void Use(GameManager g)
        {
            if(!CanUse(g))return;
            var d=g.Data;
            if(d.marketOwned && d.marketTier>=2){g.HUD.Toast($"Cheefas Spot earned {d.marketEarnings:N0} vibes.");return;}
            int cost=!d.marketOwned?Price:d.marketTier==0?126000:336000;
            if(d.vibes<cost){g.HUD.Toast($"Need {cost-d.vibes:N0} more vibes.");return;}
            d.vibes-=cost;
            if(!d.marketOwned)
            {
                d.marketOwned=true;d.marketStock=0;d.marketDabs=0;d.marketReserve=420;d.marketTier=0;
                g.HUD.Toast("Cheefas Spot is yours! E for bud or Shift+E for dabs.");
            }
            else
            {
                d.marketTier++;
                g.HUD.Toast(d.marketTier==1?"Counter and reserve now hold 840 each.":"Automatic restocking installed.");
            }
            g.Notify();
        }
        static int Transfer(GameData d,bool dabs=false,bool automatic=false)
        {
            int count=Mathf.Min(d.marketReserve,Mathf.Max(0,Capacity(d)-d.marketStock-d.marketDabs));
            int pressed=automatic?Mathf.Clamp((count+d.marketStock-d.marketDabs+1)/2,0,count):dabs?count:0;
            d.marketReserve-=count;d.marketStock+=count-pressed;d.marketDabs+=pressed;
            return count;
        }
        public static void Restock(GameManager g,bool dabs=false)
        {
            if(!CanUse(g) || !g.Data.marketOwned)return;
            int n=Transfer(g.Data,dabs);
            g.HUD.Toast(n>0?$"Stocked {n} {(dabs?"dabs":"bud")}":g.Data.marketStock+g.Data.marketDabs>=Capacity(g.Data)?"Counter full":"Reserve growing  •  7 bud/sec");
            g.Notify();
        }
        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Started || g.Paused || g.RaidActive || (g.Coop && !g.Coop.Ready))return;
            var d=g.Data;
            if(open.gameObject.activeSelf!=d.marketOwned)
            {
                closed.gameObject.SetActive(!d.marketOwned);open.gameObject.SetActive(d.marketOwned);
                previous=-1;
                if(car)ResetVisit();
            }
            if(!d.marketOwned)return;
            float dt=Time.deltaTime;
            d.marketGrowth+=dt*7;
            int grown=(int)d.marketGrowth;
            d.marketGrowth-=grown;
            d.marketReserve=Mathf.Min(Capacity(d),d.marketReserve+grown);
            if(d.marketTier>=2)Transfer(d,automatic:true);
            Visit(g,dt);
            int key=d.marketStock+1000*d.marketDabs+1000000*d.marketTier;
            if(previous!=key)
            {
                previous=key;
                UpdateWall(d);
                board.text=$"Bud {d.marketStock}    Dabs {d.marketDabs}    /    {Capacity(d)}";
                for(int i=0;i<fills.Length;i++)
                {
                    float level=Mathf.Clamp01(4f*(i<4?d.marketStock:d.marketDabs)/Capacity(d)-i%4);
                    fills[i].gameObject.SetActive(level>0);
                    fills[i].localScale=new(1,Mathf.Max(.05f,level),1);
                }
            }
        }
    }
}
