using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket : MonoBehaviour
    {
        const int Price=10_000;
        static readonly Vector3 Window=new(-36,0,-61.5f);
        public static bool Near(Vector3 p)=>p.z>=-62.6f && (p-Window).sqrMagnitude<10;
        readonly System.Collections.Generic.List<Object> owned=new();
        Transform open,closed;
        readonly Transform[] fills=new Transform[8];
        TextMesh budCount,dabCount,totalCount;
        Material ink;
        Transform sellerHead;
        bool inStore;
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
            TextMesh StockPlaque(float x,string sample,Material material)
            {
                RoundedPart(open,"Plaque edge",new(x,.613f,-1.35f),new(1.77f,.448f,.09f),cream);
                RoundedPart(open,"Stock plaque",new(x,.613f,-1.395f),new(1.72f,.401f,.04f),material);
                return Letter(open,sample,new(x,.613f,-1.425f),1.34f,Palette.Cream);
            }
            budCount=StockPlaque(-1.55f,"Bud 1,680",teal);
            dabCount=StockPlaque(1.55f,"Dabs 1,680",red);
            RoundedPart(open,"Till",new(2.43f,1.32f,-1.08f),new(.72f,.405f,.64f),teal);
            RoundedPart(open,"Register",new(2.43f,1.56f,-1.08f),new(.693f,.26f,.37f),black);
            totalCount=Letter(open,"1,680 / 1,680",new(2.43f,1.285f,-1.406f),.64f,Palette.Cream);
            Letter(open,"OPEN",new(2.43f,1.56f,-1.29f),.66f,Palette.Sun);
            for(int i=0;i<6;i++)RoundedPart(open,"Key",new(2.136f+i*.118f,1.46f,-1.377f),new(.104f,.063f,.12f),cream);
            var seller=Farmhand.Create(open,true,true);
            seller.name="Cheefas Spot attendant";
            seller.localPosition=new(-.29f,.125f,-.75f);
            seller.localRotation=Quaternion.Euler(0,180,0);
            seller.localScale=Vector3.one*1.06f;
            sellerHead=seller.Find("Head");
            seller.gameObject.SetActive(true);
            PrepareJars(brass,teal,red);
            var stillLife=Group(open,"Counter hardware");
            var occlusion=Keep(new Material(Resources.Load<Shader>("PaletteParticles")){
                mainTexture=ProceduralArt.SoftParticleTexture, color=new Color(.09f,.034f,.021f,.76f),renderQueue=2987
            });
            for(int i=0;i<fills.Length;i++)
            {
                bool dab=i>=4;
                float x=(i%4)*.566f+(dab?.075f:-2.66f);
                var jar=Group(open,dab?"Dab jar":"Bud jar");
                jar.localPosition=new(x,1.106f,-1.18f);
                PrimitivePart(stillLife,PrimitiveType.Quad,"Contact",new(x,1.118f,-1.18f),new(.84f,.805f,1),occlusion).localRotation=Quaternion.Euler(90,0,0);
                Vector3 size=new(.795f,.776f,.795f);
                Shell(jar,Vector3.zero,size,dab);
                fills[i]=Contents(jar,Vector3.zero,size,dab,i);
                FarmCraft.Mount(stillLife,foil,brass,jar.localPosition);
                FarmCraft.Mount(stillLife,sleeve,dab?red:teal,jar.localPosition);
                // Individual letters follow the curved front of the label.
                string name=dab?"DABS":"BUD";
                for(int c=0;c<name.Length;c++)
                {
                    float angle=(c-(name.Length-1)*.5f)*.285f;
                    Vector3 at=new(.268f*Mathf.Sin(angle),.232f,-.268f*Mathf.Cos(angle));
                    var glyph=Letter(jar,name[c].ToString(),at,.063f,Palette.Cream);
                    glyph.transform.localRotation=Quaternion.Euler(0,-angle*Mathf.Rad2Deg,0);
                }
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?-1.77f:1.23f;
                RoundedPart(stillLife,"Price frame",new(x,2.09f,-.526f),new(1.902f,.453f,.073f),brass);
                foreach(int side in new[]{-1,1})
                {
                    PrimitivePart(stillLife,PrimitiveType.Sphere,"Price stud",new(x+.807f*side,2.09f,-.62f),new(.061f,.061f,.032f),brass);
                    RoundedPart(stillLife,"Bracket",new(x+.674f*side,2.413f,-.492f),new(.045f,.229f,.045f),brass);
                }
                RoundedPart(stillLife,"Price card",new(x,2.09f,-.57f),new(1.83f,.39f,.08f),teal);
                Letter(open,i==0?"BUD   5":"DABS   8",new(x,2.09f,-.623f),1.19f,Palette.Cream);
            }
            BatchDisplay(stillLife);
            var lamp=Group(open,"Counter light").gameObject.AddComponent<Light>();
            lamp.transform.localPosition=new(0,2.32f,-1.69f);lamp.range=4;lamp.intensity=1.95f;lamp.color=new(1,.64f,.31f);
            BuildRoad(wood,teal,cream,red,black,brass,glow);
            open.gameObject.SetActive(false);
        }
        void OnDestroy(){foreach(var item in owned)if(item)Destroy(item);}

        internal static int Capacity(GameData d)=>(d.marketTier==0?420:840)+(d.pipeline>0?840:0);
        internal static int FreeShelves(GameData d)=>Mathf.Max(0,Capacity(d)-d.marketStock-d.marketDabs);
        internal static int Available(GameData d)=>Mathf.Clamp(d.bud,0,FreeShelves(d));
        internal static bool AutoStock(GameData d)=>d.marketTier>=2 && d.autoStockFromBag;
        internal static int NextPrice(GameData d)=>!d.marketOwned?Price:d.marketTier==0?36000:d.marketTier==1?84000:0;
        public static string Hint(GameData d)=>d.marketOwned?"F   Cheefas Spot catalog":$"F   Cheefas Spot   /   {Price:N0} vibes";
        static bool CanUse(GameManager g)=>Near(g.Player.transform.position) && (!g.Paused || g.HUD.MarketOpen)
            && !g.RaidActive && g.Started && (!g.Coop || g.Coop.Ready);
        public static void Use(GameManager g)
        {
            if(!CanUse(g))return;
            var d=g.Data;
            if(d.marketOwned && d.marketTier>=2)
            {
                d.autoStockFromBag=!d.autoStockFromBag;
                g.Notify();g.SavePurchase();return;
            }
            int cost=NextPrice(d);
            if(d.vibes<cost){g.HUD.Toast($"Need {cost-d.vibes:N0} more vibes.");return;}
            d.vibes-=cost;
            if(!d.marketOwned)
            {
                d.marketOwned=true;d.marketStock=0;d.marketDabs=0;d.autoStockFromBag=false;d.marketTier=0;
                g.HUD.Toast("Cheefas Spot is yours!");
            }
            else
            {
                d.marketTier++;
                d.autoStockFromBag=d.marketTier>=2;
                g.HUD.Toast(d.marketTier==1?"Shelves now hold 840 jars.":"Auto restock on. Uses loose bud from your backpack.");
            }
            g.Notify();
            g.SavePurchase();
        }
        static int Transfer(GameData d,bool dabs=false,bool automatic=false,int limit=int.MaxValue)
        {
            int count=Mathf.Clamp(limit,0,Available(d));
            int pressed=automatic?Mathf.Clamp((count+d.marketStock-d.marketDabs+1)/2,0,count):dabs?count:0;
            d.bud-=count;d.marketStock+=count-pressed;d.marketDabs+=pressed;
            return count;
        }
        public static void Restock(GameManager g,bool dabs=false,int limit=int.MaxValue)
        {
            if(!CanUse(g) || !g.Data.marketOwned || AutoStock(g.Data))return;
            int n=Transfer(g.Data,dabs,limit:limit);
            if(n>0)g.SavePurchase();
            if(g.HUD.MarketOpen){g.Notify();return;}
            g.HUD.Toast(n>0?$"Stocked {n} {(dabs?"dabs":"bud")}":g.Data.marketStock+g.Data.marketDabs>=Capacity(g.Data)?"Counter full":"Harvest loose bud first");
            g.Notify();
        }
        Transform pipeLine,inlinePress,platen,bypass;
        internal void UpdatePipe(GameData d,float dt)
        {
            if(!jarGlass)return;
            if(d.pipeline>=1 && !pipeLine)BuildPipe();
            if(!pipeLine)return;
            if(pipeLine.gameObject.activeSelf!=(d.pipeline>=1))pipeLine.gameObject.SetActive(d.pipeline>=1);
            if(inlinePress.gameObject.activeSelf!=(d.pipeline>=2))inlinePress.gameObject.SetActive(d.pipeline>=2);
            bypass.gameObject.SetActive(d.pipeline==1);
            TickSight(dt);
            if(d.pipeline!=2 || pressMotion<=0)return;
            float previousMotion=pressMotion;
            pressMotion=Mathf.Max(0,pressMotion-dt/(passingBud?1.85f:3.25f));
            // Lead flower clears the rollers before the resin would reach the drain.
            float release=passingBud?.27f:.115f;
            if(previousMotion>release && pressMotion<=release)SendThroughSight(passingBud);
            if(pressMotion==0)NextLoad();
            AnimatePress(1-pressMotion);
        }

        // Coalesce new shipments while a load crosses the glass. Only show products
        // actually sent. Give the opposite route first turn when both are waiting.
        bool passingBud,queuedBud,queuedDabs;
        void NextLoad()
        {
            if(!queuedBud && !queuedDabs)return;
            passingBud=queuedBud && (!queuedDabs || !passingBud);
            if(passingBud)queuedBud=false;
            else queuedDabs=false;
            pressMotion=1;
        }

        void BuildPipe()
        {
            pipeLine=Group(transform,"Silo to Cheefas Spot");
            var run=Group(pipeLine,"Buried road crossing");
            run.localPosition=new(-53.12f,0,0);
            var iron=Keep(FarmWorld.Mat(new Color(.115f,.17f,.19f),.64f));
            var green=Keep(FarmWorld.PbrMat(new Color(.14f,.54f,.44f),"equipment_enamel",.4f,.02f,new(3,1)));
            var brass=Keep(FarmWorld.Mat(new Color(.96f,.51f,.11f),.68f));
            var tubes=new FarmCraft();
            var rims=new FarmCraft();
            void Segment(Vector3 from,Vector3 to,Vector3 guide)=>tubes.Tube(2,t=>Vector3.Lerp(from,to,t),.203f,guide,24);
            // Slip below the fence at -33 and the road from -38 to -46.
            // Wrap the outlet around the west tank so it can be followed from the dispenser.
            Segment(new(0,1.38f,-20.94f),new(-2.32f,1.38f,-20.94f),Vector3.up);
            Segment(new(-2.32f,1.38f,-20.94f),new(-2.32f,.92f,-25.52f),Vector3.right);
            Segment(new(-2.32f,.92f,-25.52f),new(0,.92f,-25.52f),Vector3.up);
            foreach(var corner in new Vector3[]{new(-2.32f,1.38f,-20.94f),new(-2.32f,.92f,-25.52f),new(0,.92f,-25.52f)})
                PrimitivePart(run,PrimitiveType.Sphere,"Return elbow",corner,Vector3.one*.5f,brass);
            Segment(new(0,.92f,-25.52f),new(0,.92f,-29.5f),Vector3.right);
            Segment(new(0,.22f,-30.2f),new(0,-1.4f,-30.2f),Vector3.right);
            Segment(new(0,-1.4f,-30.2f),new(0,-1.4f,-48.3f),Vector3.right);
            Segment(new(0,-1.4f,-48.3f),new(0,.22f,-48.3f),Vector3.right);
            for(int side=-1;side<=1;side+=2)
            {
                int sign=side;
                float z=sign>0?-29.5f:-49;
                tubes.Tube(18,t=>new(0,.22f+.7f*Mathf.Cos(t*1.5708f),z-sign*.7f*Mathf.Sin(t*1.5708f)),.203f,Vector3.right,24);
                RoundedPart(run,"Ground sleeve",new(0,.065f,z-sign*.7f),new(.86f,.19f,.86f),iron);
                PrimitivePart(run,PrimitiveType.Cylinder,"Brass seal",new(0,.185f,z-sign*.7f),new(.56f,.05f,.56f),brass);
            }
            Segment(new(0,.92f,-49),new(0,.92f,-60),Vector3.right);
            tubes.Tube(18,t=>new(.8f-.8f*Mathf.Cos(t*1.5708f),.92f,-60-.8f*Mathf.Sin(t*1.5708f)),.203f,Vector3.up,24);
            Segment(new(.8f,.92f,-60.8f),new(2.37f,.92f,-60.8f),Vector3.up);
            Segment(new(5.52f,.92f,-60.8f),new(SightStart,.92f,-60.8f),Vector3.up);
            Segment(new(SightEnd,.92f,-60.8f),new(11.22f,.92f,-60.8f),Vector3.up);
            var straight=new FarmCraft();
            straight.Tube(2,t=>new(2.37f+3.15f*t,.92f,-60.8f),.203f,Vector3.up,24);
            bypass=FarmCraft.Mount(pipeLine,Remember(straight.Bake("Straight feed")),green,new(-53.12f,0,0));
            bypass.gameObject.AddComponent<MeshCollider>().sharedMesh=bypass.GetComponent<MeshFilter>().sharedMesh;
            void Support(Vector3 p,Vector3 axis)
            {
                RoundedPart(run,"Cast foot",p-Vector3.up*.85f,new(.58f,.145f,.58f),iron);
                RoundedPart(run,"Pipe saddle",p-Vector3.up*.49f,new(.21f,.78f,.21f),iron);
                rims.Tube(2,t=>p+axis*(t-.5f)*.14f,.269f,Vector3.up,24);
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    Vector3 point=p+.235f*(Vector3.up*Mathf.Cos(a)+Vector3.Cross(axis,Vector3.up)*Mathf.Sin(a));
                    PrimitivePart(run,PrimitiveType.Cylinder,"Stud",point,new(.048f,.098f,.048f),iron).localRotation=Quaternion.FromToRotation(Vector3.up,axis);
                }
            }
            foreach(float z in new[]{-26,-29,-49.2f,-52,-55,-58,-59.9f})
                Support(new(0,.92f,z),Vector3.forward);
            foreach(float x in new[]{1,2.3f,7.2f,10.7f})Support(new(x,.92f,-60.8f),Vector3.right);
            Segment(new(10.45f,.92f,-60.8f),new(10.45f,.92f,-56.5f),Vector3.right);
            Segment(new(10.45f,.92f,-56.5f),new(10.45f,2.66f,-56.5f),Vector3.right);
            Segment(new(10.45f,2.66f,-56.5f),new(11.05f,2.66f,-57.15f),Vector3.up);
            foreach(float y in new[]{.92f,2.66f})
                PrimitivePart(run,PrimitiveType.Sphere,"Intake elbow",new(10.45f,y,-56.5f),Vector3.one*.49f,brass);
            FarmCraft.Mount(run,Remember(tubes.Bake("Enamel pipeline")),green,default);
            FarmCraft.Mount(run,Remember(rims.Bake("Brass couplings")),brass,default);
            BatchDisplay(run);
            foreach(var f in run.GetComponentsInChildren<MeshFilter>())
                if(f.sharedMesh && f.sharedMesh.name=="Reserve display")
                    f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            inlinePress=Group(pipeLine,"Inline press");
            inlinePress.localPosition=new(-47.6f,0,-60.8f);
            // A swept offset joins the original buried line to the sliding inlet.
            var riser=new FarmCraft();
            riser.Tube(44,t=>{
                float bend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.82f,t));
                return new(-3.15f+2.27f*t,.92f+.535f*bend,.478f*bend);
            },.203f,Vector3.up,32);
            var supply=FarmCraft.Mount(inlinePress,Remember(riser.Bake("Gooseneck feed")),green,default);
            supply.gameObject.AddComponent<MeshCollider>().sharedMesh=supply.GetComponent<MeshFilter>().sharedMesh;
            foreach(float x in new[]{-1.28f,-1.095f})
                PrimitivePart(inlinePress,PrimitiveType.Cylinder,"Inlet union",new(x,1.455f,.478f),
                    new(.465f,.043f,.465f),brass).localRotation=Quaternion.Euler(0,0,90);
            RoundedPart(inlinePress,"Anchor",new(0,.38f,0),new(2,.76f,1.35f),iron);
            var housing=Group(inlinePress,"Enclosed press cabinet");
            var shell=inlinePress.gameObject.AddComponent<BoxCollider>();
            shell.center=new(0,1.33f,0);shell.size=new(2.13f,2.66f,1.48f);
            // Four overlapping face plates surround a real, open inspection port.
            Block(housing,"Back",new(0,1.36f,-.665f),new(2.08f,1.49f,.11f),iron);
            Block(housing,"Apron",new(0,.875f,.676f),new(2.07f,.45f,.11f),green);
            Block(housing,"Lintel",new(0,1.93f,.676f),new(2.07f,.29f,.11f),green);
            Block(housing,"Roof seal",new(0,2.066f,0),new(2.08f,.11f,1.45f),iron);
            Block(housing,"Glass viewport",new(0,1.44f,.684f),new(.85f,.69f,.026f),jarGlass);
            var enamel=Keep(FarmWorld.Mat(new Color(.92f,.759f,.395f),.21f));
            enamel.EnableKeyword("_EMISSION");
            enamel.SetColor("_EmissionColor",new Color(.51f,.28f,.075f));
            for(int side=-1;side<=1;side+=2)
            {
                Block(housing,"Boxed side",new(side*.984f,1.36f,0),new(.12f,1.46f,1.39f),green);
                Block(housing,"Door",new(side*.721f,1.44f,.676f),new(.638f,.72f,.11f),green);
                RoundedPart(housing,"Window gasket",new(side*.431f,1.44f,.737f),new(.079f,.77f,.052f),iron);
                RoundedPart(housing,"Window trim",new(0,1.44f+side*.353f,.737f),new(.925f,.074f,.052f),iron);
                RoundedPart(housing,"Hinge",new(-.921f,1.44f+side*.354f,.75f),new(.094f,.223f,.067f),brass);
                for(int end=-1;end<=1;end+=2)
                    PrimitivePart(housing,PrimitiveType.Cylinder,"Bezel screw",new(side*.432f,1.44f+end*.352f,.766f),new(.045f,.014f,.045f),brass).localRotation=Quaternion.Euler(90,0,0);
                for(int i=0;i<5;i++)
                    RoundedPart(housing,"Vent",new(side*1.05f,1.5f+i*.086f,0),new(.028f,.045f,.72f),iron);
            }
            copper=Keep(new Material(Resources.Load<Shader>("MillCopper")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/RollerBrass")
            });
            copper.SetTexture("_Relief",Resources.Load<Texture2D>("Textures/Generated/Mill_relief"));
            DressCabinet(housing,iron,brass,green,enamel);
            RoundedPart(housing,"Lower jaw",new(-.18f,1.108f,.29f),new(.82f,.195f,.55f),iron);
            RoundedPart(housing,"Copper die",new(-.18f,1.206f,.29f),new(.82f,.028f,.573f),copper);
            BuildFeed(housing,iron,brass);
            BatchDisplay(housing);
            RoundedPart(inlinePress,"Die",new(0,.815f,0),new(1.48f,.18f,1.19f),brass);
            RoundedPart(inlinePress,"Crown",new(0,2.3f,0),new(2,.57f,1.32f),green);
            Letter(inlinePress,"FRESH DABS",new(0,2.3f,.68f),1.54f,Palette.Cream).transform.localRotation=Quaternion.Euler(0,180,0);
            for(int a=-1;a<=1;a+=2)
            for(int b=-1;b<=1;b+=2)
            {
                PrimitivePart(inlinePress,PrimitiveType.Cylinder,"Guide post",new(.83f*a,1.47f,.492f*b),new(.142f,.85f,.142f),brass);
                PrimitivePart(inlinePress,PrimitiveType.Cylinder,"Cap nut",new(.83f*a,2.6f,.492f*b),new(.24f,.072f,.24f),iron);
            }
            platen=Group(inlinePress,"Hydraulic ram");
            RoundedPart(platen,"Heated platen",default,new(1.42f,.19f,1.12f),iron);
            RoundedPart(platen,"Thermal jacket",new(0,-.025f,.561f),new(1.1f,.129f,.039f),copper);
            RoundedPart(platen,"Heated edge",new(0,-.067f,.584f),new(1.1f,.019f,.014f),enamel);
            for(int j=-4;j<=4;j++)
                PrimitivePart(platen,PrimitiveType.Cylinder,"Countersunk bolt",new(j*.087f,-.007f,.582f),
                    new(.025f,.005f,.025f),iron).localRotation=Quaternion.Euler(90,0,0);
            PrimitivePart(platen,PrimitiveType.Cylinder,"Piston",new(0,.47f,0),new(.43f,.49f,.43f),brass);
            foreach(float y in new[]{.111f,.145f,.179f})
                PrimitivePart(platen,PrimitiveType.Cylinder,"Piston packing",new(0,y,0),new(.48f,.011f,.48f),iron);
            BuildReturns(iron);
            BuildSight(run,iron,brass);
            AnimatePress(1);
        }

        float batchClock,pressMotion,restockClock;
        void TickSupply(GameData d,float dt)
        {
            // Only whole, unreserved backpack bud can go through auto restock.
            // A stopped or empty machine never banks missed transfers.
            if(AutoStock(d))
            {
                restockClock+=dt*7;
                int slots=(int)restockClock;
                restockClock-=slots;
                int spare=Mathf.Max(0,d.bud-GameManager.Instance.ReservedBud);
                int room=Mathf.Max(0,840-d.marketStock-d.marketDabs);
                if(slots>0 && spare>0 && room>0 &&
                   Transfer(d,automatic:true,limit:Mathf.Min(slots,Mathf.Min(room,spare)))>0)
                    GameManager.Instance.Notify();
            }
            else restockClock=0;
            if(d.pipeline<1)return;
            batchClock+=dt;
            if(batchClock<1)return;
            batchClock-=Mathf.Floor(batchClock);
            int sent=Mathf.Min(42,Mathf.Min(d.siloBud,FreeShelves(d)));
            if(sent<=0)return;
            // Shipped harvest is consumed once. Legacy exchange credit remains collectible.
            d.siloBud-=sent;
            int pressed=d.pipeline==2?Mathf.Clamp((sent+d.marketStock-d.marketDabs+1)/2,0,sent):0;
            d.marketStock+=sent-pressed;
            d.marketDabs+=pressed;
            if(d.pipeline==1)SendThroughSight(true);
            if(d.pipeline==2)
            {
                queuedBud|=sent>pressed;
                queuedDabs|=pressed>0;
                if(pressMotion<=0)NextLoad();
            }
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
                ResetVisit();
            }
            if(!d.marketOwned){if(d.pipeline>0 && !pipeLine)UpdatePipe(d,0);return;}
            float dt=Time.deltaTime;
            Vector3 p=g.Player.transform.position;
            bool inside=Mathf.Abs(p.x+36)<5.75f && p.z<-57.2f && p.z>-64.4f && p.y<4.7f;
            if(inside && !inStore)
            {
                g.HUD.Speak(sellerHead,CounterLines.Market[d.marketVisits%CounterLines.Market.Length],4.5f);
                d.marketVisits=(d.marketVisits+1)%CounterLines.Market.Length;
            }
            inStore=inside;
            TickSupply(d,dt);
            UpdatePipe(d,dt);
            Visit(g,dt);
            int key=d.marketStock+2000*d.marketDabs+4000000*(d.marketTier+3*d.pipeline);
            if(previous!=key)
            {
                previous=key;
                UpdateWall(d);
                budCount.text=$"Bud {d.marketStock:N0}";
                dabCount.text=$"Dabs {d.marketDabs:N0}";
                totalCount.text=$"{d.marketStock+d.marketDabs:N0} / {Capacity(d):N0}";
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
