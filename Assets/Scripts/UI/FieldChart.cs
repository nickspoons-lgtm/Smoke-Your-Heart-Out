using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // A folded survey sheet held over the right side of the live view.
    public sealed class FieldChart : MaskableGraphic
    {
        const float W=564,H=754,L=55,B=113,X=454,Y=552;
        static readonly Color32 ink=new(35,57,47,255), paper=new(255,234,177,255),
            rust=new(161,54,27,255), white=new(255,249,222,255);
        Text route, count;
        Texture2D crop;
        Color32[] pixels;
        readonly Color32[] pigments=new Color32[4*26*34];
        int revision=-1, mappedSeason=-1;
        float nextScan,opened;
        Vector2 player,nearest,engine,harvester,pickup,enginePin,headerPin;
        float yaw;
        bool found,tractor,combine,parked;
        Text truckLabel,combineLabel;
        FieldChart symbols;
        bool overlay;

        public static FieldChart Create(Transform parent)
        {
            var chart=new GameObject("Sundown survey",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<FieldChart>();
            chart.transform.SetParent(parent,false);
            var rt=chart.rectTransform;
            rt.anchorMax=rt.anchorMin=new(1,.5f);
            rt.pivot=new(1,.5f);
            rt.sizeDelta=new(W,H);
            rt.anchoredPosition=new(-48,6);
            rt.localRotation=Quaternion.Euler(0,0,-1.6f);
            chart.raycastTarget=false;
            chart.Build();
            return chart;
        }

        T Place<T>(string label,float x,float y,float width,float height) where T:Graphic
        {
            T item=new GameObject(label,typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<T>();
            item.transform.SetParent(transform,false);
            var r=item.rectTransform;
            r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;
            r.anchoredPosition=new(x,y); r.sizeDelta=new(width,height);
            item.raycastTarget=false;
            return item;
        }

        Text Print(string value,float x,float y,float width,int size,Color tint,bool display=false)
        {
            var t=Place<Text>("Map lettering",x,y,width,size+14);
            t.font=Resources.Load<Font>(display?"Fonts/Rye-Regular":"Fonts/BarlowCondensed-SemiBold");
            t.alignment=TextAnchor.MiddleCenter;
            t.color=tint;t.fontSize=size;t.text=value;
            return t;
        }

        void Build()
        {
            crop=new Texture2D(DistantRows.Width,DistantRows.Height,TextureFormat.RGBA32,false)
                {name="Harvest survey",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            pixels=new Color32[DistantRows.Width*DistantRows.Height];
            for(int n=0;n<=25;n++)
            for(int j=0;j<34;j++)
            {
                float shade=(j%17)*.006f+(j>=17?.12f:0);
                pigments[n*34+j]=n==0 ? Color.Lerp(new Color32(187,121,69,255),paper,.5f+shade) :
                    Color.Lerp(new Color32(135,164,67,255),new Color32(16,80,53,255),n*.037f-shade);
            }
            Color32[] dyes={default,new(230,124,35,255),new(187,55,54,255),new(132,75,182,255)};
            for(int grade=1;grade<=3;grade++)
            for(int k=0;k<26*34;k++)
                pigments[grade*26*34+k]=Color.Lerp(pigments[k],dyes[grade],(k/34)*.033f);
            Place<RawImage>("Crop coverage",L,B,X,Y).texture=crop;
            symbols=Place<FieldChart>("Survey marks",0,0,W,H);
            symbols.overlay=true;
            Print("Field Notes",36,684,273,35,ink,true);
            count=Print("",289,687,237,27,rust);
            route=Print("",18,18,528,29,white);
            Print("BARN",174,72,90,20,rust);
            Print("N",507,659,39,22,ink);
            Print("YOU",69,73,56,20,ink);
            Print("TRACTOR",443,73,89,18,ink);
            combineLabel=Print("COMBINE",443,42,89,18,ink);
            truckLabel=Print("TRUCK",313,73,91,18,ink);
            for(int i=0;i<5;i++) Print(((char)('A'+i)).ToString(),L+(i+.5f)*X/5-18,662,36,16,ink);
            for(int i=0;i<6;i++) Print((6-i).ToString(),18,B+(i+.5f)*Y/6-15,33,18,ink);
        }

        static Vector2 Map(Vector3 p)=>new(
            L+X*Mathf.Clamp01(.5f+p.x/FarmWorld.FieldWidth),
            B+Y*Mathf.Clamp01((p.z-FarmWorld.RowStart)/FarmWorld.FieldDepth));

        protected override void OnEnable() { base.OnEnable(); nextScan=0; opened=Time.unscaledTime; }
        protected override void OnDestroy() { if(crop) Destroy(crop); base.OnDestroy(); }

        void LateUpdate()
        {
            if(overlay) return;
            var game=GameManager.Instance;
            var data=game.World.Survey;
            if(data==null) return;
            float scale=((RectTransform)transform.parent).rect.height*.72f/H;
            transform.localScale=Vector3.one*scale;
            float enter=Mathf.SmoothStep(0,1,(Time.unscaledTime-opened)/.18f);
            rectTransform.anchoredPosition=new(-45+(1-enter)*(W*scale+60),6);
            rectTransform.localRotation=Quaternion.Euler(0,0,-.65f-7*(1-enter));
            var eye=game.Player.transform.position;
            symbols.player=Map(eye);
            symbols.yaw=game.Player.transform.eulerAngles.y*Mathf.Deg2Rad;
            var vehicle=game.World.Tractor;
            symbols.tractor=vehicle && vehicle.gameObject.activeInHierarchy;
            if(symbols.tractor) symbols.engine=Map(vehicle.transform.position);
            var second=game.World.Combine;
            symbols.combine=second && second.gameObject.activeInHierarchy;
            combineLabel.gameObject.SetActive(symbols.combine);
            if(symbols.combine)symbols.harvester=Map(second.transform.position);
            var truck=game.World.Pickup;
            symbols.parked=truck && game.Data.truck>0 && !truck.Driving;
            truckLabel.gameObject.SetActive(symbols.parked);
            if(symbols.parked) symbols.pickup=Map(truck.transform.position);
            // The two machines and the player can all be inside a single map icon.
            Vector2 Pin(Vector2 actual,float direction)
            {
                if((actual-player).sqrMagnitude<36*36 || (symbols.combine && symbols.tractor &&
                    (symbols.engine-symbols.harvester).sqrMagnitude<32*32))
                    return new(Mathf.Clamp(actual.x+direction*34,L+9,L+X-9),Mathf.Min(B+Y-12,actual.y+29));
                return actual;
            }
            symbols.enginePin=Pin(symbols.engine,-1);
            symbols.headerPin=Pin(symbols.harvester,1);
            symbols.SetVerticesDirty();
            if(Time.unscaledTime<nextScan)return;
            nextScan=Time.unscaledTime+.17f;
            int season=MillionPlantFieldRenderer.StrainSeason(game.Data.smoked);
            if(revision!=data.Revision || mappedSeason!=season)
            {
                mappedSeason=season;
                revision=data.Revision;
                int standing=0;
                for(int i=0;i<pixels.Length;i++)
                {
                    int n=data.cover[i], row=i/DistantRows.Width;
                    standing+=n;
                    int grade=MillionPlantFieldRenderer.PatchGrade(i%DistantRows.Width,row,season);
                    pixels[i]=pigments[(grade*26+n)*34+(i*37+row*13)%17+(row%4==0?17:0)];
                }
                crop.SetPixels32(pixels);crop.Apply(false);
                count.text=$"{standing:N0} standing";
            }
            symbols.found=data.FindStanding(eye,out var target);
            if(!symbols.found) { route.text="All rows cut";return; }
            symbols.nearest=Map(target);
            Vector3 delta=target-eye;delta.y=0;
            float angle=Vector3.SignedAngle(game.Player.transform.forward,delta,Vector3.up);
            string turn=Mathf.Abs(angle)<8 ? "ahead" : Mathf.Abs(angle)>172 ? "behind" :
                $"{Mathf.Abs(angle):0}° {(angle<0?"left":"right")}";
            route.text=delta.magnitude<1.1f ? "Crop within reach" : $"Nearest plant    {delta.magnitude:N0} m    {turn}";
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2 origin=rectTransform.rect.min;
            void Tri(Vector2 a,Vector2 b,Vector2 c,Color tint)
            {
                int k=vh.currentVertCount;
                vh.AddVert(origin+a,tint,Vector2.zero);vh.AddVert(origin+b,tint,Vector2.zero);
                vh.AddVert(origin+c,tint,Vector2.zero);vh.AddTriangle(k,k+1,k+2);
            }
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color tint)
            { Tri(a,b,c,tint);Tri(c,d,a,tint); }
            void Box(float x,float y,float w,float h,Color tint)=>
                Quad(new(x,y),new(x,y+h),new(x+w,y+h),new(x+w,y),tint);
            void Line(Vector2 a,Vector2 b,float width,Color tint)
            {
                Vector2 d=Vector2.Perpendicular((b-a).normalized)*(.5f*width);
                Quad(a-d,a+d,b+d,b-d,tint);
            }
            void Dot(Vector2 p,float r,Color tint)
            {
                for(int i=0;i<20;i++)
                {
                    float t=i*Mathf.PI*.1f,u=(i+1)*Mathf.PI*.1f;
                    Tri(p,p+r*new Vector2(Mathf.Cos(t),Mathf.Sin(t)),p+r*new Vector2(Mathf.Cos(u),Mathf.Sin(u)),tint);
                }
            }
            if(!overlay)
            {
                Box(6,-10,W,H,new Color(0,0,0,.38f));
                Box(0,0,W,H,paper);
                Box(9,9,W-18,H-18,rust);Box(12,12,W-24,H-24,paper);
                Box(17,16,W-34,55,ink);
                Box(L-4,B-4,X+8,Y+8,ink);
                Box(42,681,465,2,rust);
                for(int i=0;i<6;i++) Box(34+i*86,735,62,2,rust);
                return;
            }
            Color grid=new Color(1,.91f,.72f,.36f);
            for(int i=1;i<5;i++)Box(L+X*i/5,B,2.2f,Y,grid);
            for(int i=1;i<6;i++)Box(L,B+Y*i/6,X,2.2f,grid);
            for(int i=1;i<3;i++)
            {
                Box(L+X*i/3-6,B,6,Y,new Color(0,0,0,.07f));
                Box(L+X*i/3,B,5,Y,new Color(1,1,1,.08f));
            }
            Tri(new(526,653),new(513,604),new(526,616),rust);
            Tri(new(526,653),new(539,604),new(526,616),ink);
            float barn=Map(GameManager.Instance.World.SupplyDoor).x;
            Box(barn-10,81,20,14,rust);
            Tri(new(barn-15,95),new(barn,107),new(barn+15,95),rust);
            Box(barn-4,81,8,10,paper);
            Box(425,81,15,15,new Color32(237,122,19,255));
            Tri(new(59,101),new(48,79),new(70,79),ink);
            Tri(new(59,95),new(54,81),new(64,81),new Color32(0,156,181,255));
            if(found && Vector2.Distance(nearest,player)>20)
            {
                Vector2 d=(nearest-player).normalized;
                for(float r=20;r<Vector2.Distance(nearest,player)-12;r+=16)
                    Line(player+d*r,player+d*(r+8),3,white);
                Dot(nearest,12,ink);Dot(nearest,9,white);Dot(nearest,6,rust);
            }
            if(parked)
            {
                void Pickup(Vector2 c)
                {
                    Dot(c,13,ink);Dot(c,10,new Color32(100,232,183,255));
                    Box(c.x-6,c.y-3,12,5,ink);Box(c.x,c.y+1,4,4,ink);
                    Dot(c+new Vector2(-4,-4),2,ink);Dot(c+new Vector2(4,-4),2,ink);
                }
                Pickup(new(309,89));
                Pickup(pickup);
            }
            if(combine)
            {
                void Header(Vector2 p)
                {
                    Box(p.x-8,p.y-9,16,17,ink);
                    Box(p.x-6,p.y-7,12,13,new Color32(253,218,90,255));
                    Box(p.x-14,p.y+4,28,6,ink);
                }
                Header(new(432,58));
                if(headerPin!=harvester)Line(harvester,headerPin,3,ink);
                Header(headerPin);
            }
            if(tractor)
            {
                if(enginePin!=engine)Line(engine,enginePin,3,ink);
                Box(enginePin.x-11,enginePin.y-10,22,20,ink);
                Box(enginePin.x-8,enginePin.y-7,16,14,new Color32(255,154,37,255));
            }
            Vector2 f=new(Mathf.Sin(yaw),Mathf.Cos(yaw)),side=Vector2.Perpendicular(f);
            Tri(player+f*25,player-f*13+side*15,player-f*13-side*15,ink);
            Tri(player+f*19,player-f*10+side*10,player-f*10-side*10,white);
            Tri(player+f*12,player-f*7+side*6,player-f*7-side*6,new Color32(0,156,181,255));
        }
    }
}
