using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class BackMarket : MonoBehaviour
    {
        const int Price=84000;
        static readonly Vector3 Window=new(-36,0,-29.5f);
        public static bool Near(Vector3 p)=>p.z<-29 && (p-Window).sqrMagnitude<9;
        readonly System.Collections.Generic.List<Object> owned=new();
        Transform open,closed,crate,driver;
        OrchardTruck car;
        TextMesh board;
        Material ink;
        float elapsed;
        bool driving,paid;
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
            var shop=Group(transform,"Back road trading post");
            shop.localPosition=new(-36,0,-28.14f);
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
            Letter(shop,"CLOVER   TRADING   CO.",new(0,3.97f,-.59f),5.28f,Palette.Cream);
            for(int i=0;i<12;i++)
                RoundedPart(closed,"Weathered shutter",new(0,1.176f+i*.126f,-1.15f),new(5.64f,.123f,.1f),dust);
            RoundedPart(closed,"Dust",new(0,1.122f,-1.03f),new(6.18f,.03f,1.1f),dust);
            for(int i=-1;i<=1;i+=2)
                RoundedPart(closed,"Batten",new(i*1.56f,1.86f,-1.276f),new(2.72f,.21f,.09f),wood).localRotation=Quaternion.Euler(0,0,22*i);
            RoundedPart(closed,"Sale board",new(0,1.84f,-1.36f),new(2.53f,.67f,.12f),cream);
            Letter(closed,"FOR SALE",new(0,1.83f,-1.44f),2.12f,Palette.BarnDark);
            var herbs=Keep(FarmWorld.Mat(new Color(.38f,.65f,.12f)));
            for(int i=-6;i<=6;i++)
            {
                float x=.395f*i;
                PrimitivePart(open,PrimitiveType.Cylinder,"Preserves",new(x,2.34f,-.36f),new(.29f,.15f,.29f),i%3==0?red:herbs);
                PrimitivePart(open,PrimitiveType.Cylinder,"Jar lid",new(x,2.5f,-.36f),new(.31f,.024f,.31f),brass);
                RoundedPart(open,"Label",new(x,2.34f,-.496f),new(.17f,.12f,.021f),cream);
            }
            RoundedPart(open,"Sales board",new(0,.561f,-1.35f),new(4.28f,.578f,.09f),teal);
            board=Letter(open,"Stock   000,000   /   420,000",new(0,.56f,-1.418f),3.33f,Palette.Cream);
            RoundedPart(open,"Till",new(1.96f,1.32f,-1.08f),new(1,.405f,.64f),teal);
            RoundedPart(open,"Register",new(1.96f,1.56f,-1.08f),new(.83f,.26f,.37f),black);
            Letter(open,"OPEN",new(1.96f,1.56f,-1.29f),.66f,Palette.Sun);
            for(int i=0;i<6;i++)RoundedPart(open,"Key",new(1.61f+i*.14f,1.46f,-1.377f),new(.104f,.063f,.12f),cream);
            crate=Group(open,"Stock crates");
            for(int i=0;i<3;i++)
            {
                float x=-2.03f+i*1.16f;
                for(int j=0;j<3;j++)RoundedPart(crate,"Slat",new(x,1.19f+.113f*j,-1.32f),new(1.1f,.103f,.084f),wood);
                var mesh=FarmCraft.Crop(i);owned.Add(mesh);
                FarmCraft.Mount(crate,mesh,GetComponent<FarmWorld>().FlowerFinish,new(x,1.35f-.106f*i,-.91f));
            }
            var lamp=Group(open,"Counter light").gameObject.AddComponent<Light>();
            lamp.transform.localPosition=new(0,2.32f,-1.69f);lamp.range=4;lamp.intensity=2.7f;lamp.color=new(1,.64f,.31f);
            var arrow=Group(transform,"Market directions");
            arrow.localPosition=new(-43.42f,2.36f,-15.76f);
            arrow.localRotation=Quaternion.Euler(0,180,0);
            RoundedPart(arrow,"Market sign",default,new(2.64f,.56f,.117f),teal);
            Letter(arrow,"BACK MARKET  >",new(0,0,-.079f),2.36f,Palette.Cream);
            open.gameObject.SetActive(false);
        }
        void OnDestroy(){foreach(var item in owned)if(item)Destroy(item);}

        public static string Hint(GameData d)=>d.marketOwned?
            $"Back Market    {d.marketStock:N0} / 420 bud    +{d.marketEarnings:N0} vibes earned":
            $"F   Buy Back Market   /   {Price:N0} vibes";
        public static void Use(GameManager g)
        {
            var d=g.Data;
            if(!Near(g.Player.transform.position) || g.Paused || g.RaidActive || !g.Started)return;
            if(d.marketOwned){g.HUD.Toast("Stock grows automatically. Drivers pay 5 vibes per bud.");return;}
            if(d.vibes<Price){g.HUD.Toast($"Need {Price-d.vibes:N0} more vibes.");return;}
            d.vibes-=Price;d.marketOwned=true;d.marketStock=420;
            g.HUD.Toast("Open for business! The store grows its own supply.");
            g.Notify();
        }
        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Started || g.Paused || g.RaidActive || (g.Coop && !g.Coop.Ready))return;
            var d=g.Data;
            if(!d.marketOwned)return;
            if(!car)
            {
                closed.gameObject.SetActive(false);open.gameObject.SetActive(true);
                car=OrchardTruck.Customer(transform);
                driver=Group(car.transform,"Driver window");driver.localPosition=new(0,1.94f,0);
                car.gameObject.SetActive(false);
            }
            float dt=Time.deltaTime;
            d.marketGrowth+=dt*7;
            int grown=(int)d.marketGrowth;
            d.marketGrowth-=grown;
            d.marketStock=Mathf.Min(420,d.marketStock+grown);
            elapsed+=dt;
            if(!driving && d.marketStock>0 && (elapsed>=6 || d.marketEarnings==0))
            {
                driving=true;paid=false;elapsed=0;
                car.gameObject.SetActive(true);
            }
            if(driving)
            {
                // Cruise under the trees, brake at the window and pull away.
                float u=Mathf.Clamp01((6-elapsed)/6);
                float v=Mathf.Clamp01((elapsed-10)/6);
                car.DrivePast(-36-49*u*u+49*v*v);
                if(elapsed>=7.5f && !paid)
                {
                    paid=true;
                    int sold=Mathf.Min(d.marketStock,210);
                    int income=Mathf.Min(int.MaxValue-d.vibes,sold*5);
                    d.marketStock-=sold;d.vibes+=income;d.marketEarnings+=income;
                    if((g.Player.transform.position-Window).sqrMagnitude<225)
                    {
                        g.HUD.Speak(driver,$"Thanks!   +{income:N0} vibes",2.2f);
                    }
                    g.Notify();
                }
                if(elapsed>=16){driving=false;elapsed=0;car.gameObject.SetActive(false);}
            }
            if(previous!=d.marketStock)
            {
                previous=d.marketStock;
                board.text=$"Stock   {previous} / 420    •    5 vibes each";
                crate.gameObject.SetActive(previous>0);
            }
        }
    }
}
