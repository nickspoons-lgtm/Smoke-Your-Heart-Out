using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        readonly OrchardTruck[] trucks=new OrchardTruck[2];
        readonly Transform[] walkers=new Transform[2];
        float timer;
        int visitors,soloLane;
        readonly bool[] paid=new bool[2];
        readonly Transform[] parcels=new Transform[2];
        void ResetVisit()
        {
            for(int i=0;i<2;i++)
            {
                if(trucks[i])trucks[i].gameObject.SetActive(false);
                if(walkers[i])walkers[i].gameObject.SetActive(false);
                paid[i]=false;
            }
            visitors=0;
            timer=0;
        }
        // Reuse both animated rigs. No per-visit meshes or material instances.
        static readonly Color[] colors={
            new(.81f,.194f,.094f),new(.092f,.42f,.58f),new(.23f,.53f,.34f),new(.86f,.51f,.072f),
            new(.52f,.19f,.35f),new(.216f,.26f,.52f),new(.65f,.36f,.2f),new(.31f,.61f,.59f)};
        static readonly Color[] skinTones={new(.88f,.6f,.413f),new(.71f,.417f,.22f),new(.51f,.271f,.16f),new(.361f,.187f,.105f)};
        static readonly Color[] hairTones={new(.113f,.059f,.041f),new(.42f,.152f,.077f),new(.78f,.558f,.257f),new(.52f,.47f,.41f)};
        int lastShirt=-1,lastPaint=-1;
        void DressShopper(int lane)
        {
            int Next(int previous)=>(previous+Random.Range(1,colors.Length))%colors.Length;
            var shirt=colors[lastShirt=Next(lastShirt)];
            var paint=colors[lastPaint=Next(lastPaint)];
            var skin=skinTones[Random.Range(0,skinTones.Length)];
            var hair=hairTones[Random.Range(0,hairTones.Length)];
            var pants=Color.Lerp(colors[Random.Range(0,colors.Length)],new Color(.095f,.157f,.216f),.77f);
            bool cap=Random.value<.5f;
            walkers[lane].GetComponent<Farmhand>().DressVisitor(shirt,skin,hair,pants,cap,Random.value<.6f,Random.Range(.91f,1.045f));
            trucks[lane].DressDriver(paint,shirt,skin,cap?pants:Color.Lerp(shirt,Color.white,.48f));
        }

        void BeginVisit(int lane)
        {
            if(!trucks[lane])
            {
                trucks[lane]=OrchardTruck.Customer(transform,lane==1);
                var walker=walkers[lane]=Farmhand.Create(transform,lane==0,shopper:true);
                walker.name="Cheefas Spot visitor";
                var bag=Group(walker.GetComponent<Farmhand>().Grip,"Parcel");
                bag.localPosition=new(-.023f,-.277f,0);
                var kraft=Keep(FarmWorld.Mat(new Color(.95f,.69f,.411f),0,
                    Resources.Load<Texture2D>("Textures/Generated/LedgerPaper")));
                var ribbon=Keep(FarmWorld.Mat(new Color(.05f,.31f,.19f)));
                RoundedPart(bag,"Paper",default,new(.21f,.322f,.254f),kraft);
                RoundedPart(bag,"Band",default,new(.216f,.076f,.26f),ribbon);
                RoundedPart(bag,"Fold",new(0,.143f,0),new(.218f,.042f,.263f),kraft);
                var handles=new FarmCraft();
                foreach(int side in new[]{-1,1})
                    handles.Tube(20,v=>new(.062f*side*(1-Mathf.Sin(Mathf.PI*v)),
                        .16f+.129f*Mathf.Sin(Mathf.PI*v),.073f*Mathf.Cos(Mathf.PI*v)),.008f,Vector3.right);
                FarmCraft.Mount(bag,Remember(handles.Bake("Carry loops")),ribbon,default);
            }
            DressShopper(lane);
            parcels[lane]=walkers[lane].GetComponent<Farmhand>().Grip.Find("Parcel");
            parcels[lane].gameObject.SetActive(false);
            trucks[lane].gameObject.SetActive(true);
        }
        // Follow the same quarter circle in reverse when backing out.
        void Park(OrchardTruck car,float bay,float t)
        {
            float angle=Mathf.Min(1,t/2.5f)*Mathf.PI*.5f;
            float extra=1.5f*Mathf.Clamp01((t-2.5f)/.8f);
            car.DriveRoute(new(bay-6+6*Mathf.Sin(angle),.04f,-50+6*Mathf.Cos(angle)-extra),
                angle*Mathf.Rad2Deg,bay-6+angle*6+extra);
        }
        void Walk(Transform driver,float offset,float bay,float t,bool returning)
        {
            Vector3 door=new(bay+1.67f,.06f,-51.5f),hood=new(bay+1.67f,.06f,-55);
            Vector3 porch=new(-36+offset,.06f,-57.6f),till=new(-36+offset,.06f,-61.6f);
            float middle=Vector3.Distance(hood,porch);
            float distance=t*(7.5f+middle);
            Vector3 a=door,b=hood;
            if(distance>3.5f){distance-=3.5f;a=hood;b=porch;
                if(distance>middle){distance-=middle;a=porch;b=till;}}
            driver.position=Vector3.MoveTowards(a,b,distance);
            driver.rotation=Quaternion.RotateTowards(driver.rotation,Quaternion.LookRotation(returning?a-b:b-a),Time.deltaTime*420);
        }
        internal static int WaitLimit(int rank)=>rank switch {0=>75,1=>50,2=>30,3=>16,_=>6};
        internal static int AdPrice(int rank)=>rank switch {0=>7500,1=>24000,2=>68000,3=>145000,_=>0};
        internal static void Advertise(GameManager g)
        {
            var d=g.Data;
            int cost=AdPrice(d.marketing);
            if(!g.HUD.MarketOpen || !CanUse(g) || !d.marketOwned || cost<=0 || cost>d.vibes)return;
            d.vibes-=cost;
            d.customerWait*=WaitLimit(d.marketing+1)/(float)WaitLimit(d.marketing);
            d.marketing++;
            g.Notify();
            g.SavePurchase();
        }
        void Visit(GameManager g,float dt)
        {
            var d=g.Data;
            if(visitors==0)
            {
                // Wait between departures and new arrivals, even if the shop
                // temporarily runs dry. The shop update pauses with gameplay.
                if(d.customerWait>0)
                {
                    // Existing saves may still have a ten-minute wait pending.
                    d.customerWait=Mathf.Min(d.customerWait,WaitLimit(d.marketing));
                    float consumed=Mathf.Min(d.customerWait,dt);
                    d.customerWait-=consumed;
                    dt-=consumed;
                    if(d.customerWait>0)return;
                }
                if(d.marketStock+d.marketDabs<=0)return;
                soloLane=Random.Range(0,2);
                visitors=d.marketStock+d.marketDabs>=420?2:1;
            }
            timer+=dt;
            // A full reverse arc takes 3.3 s. Give the east truck another second
            // to straighten out before the west truck backs into its lane.
            const float convoyGap=4.3f;
            bool finished=true;
            for(int i=0;i<visitors;i++)
                finished &= Advance(g,visitors==1?soloLane:1-i,timer-convoyGap*i);
            if(finished)
            {
                ResetVisit();
                d.customerWait=Random.Range(1,WaitLimit(d.marketing)+1);
            }
        }
        bool Advance(GameManager g,int lane,float elapsed)
        {
            if(elapsed<0)return false;
            if(!trucks[lane] || !trucks[lane].gameObject.activeSelf)
            {
                if(paid[lane])return true;
                BeginVisit(lane);
            }
            var d=g.Data;
            var car=trucks[lane];
            var driver=walkers[lane];
            var parcel=parcels[lane];
            float bay=lane==0?-40:-32;
            float start=bay-6;
            bool walking=elapsed>=8.3f && elapsed<21.3f;
            driver.gameObject.SetActive(walking);
            car.driverSeat.gameObject.SetActive(!walking);
            if(elapsed<5)
            {
                float t=elapsed/5;
                float x=Mathf.Lerp(-86,start,t*(1.5f-.5f*t));
                car.DriveRoute(new(x,.04f,-44),0,x);
            }
            else if(elapsed<8.3f)Park(car,bay,elapsed-5);
            else if(walking)
            {
                Park(car,bay,3.3f);
                bool returning=elapsed>=16.3f;
                Walk(driver,visitors==1?0:lane==0?-.46f:.46f,bay,Mathf.Clamp01((returning?21.3f-elapsed:elapsed-8.3f)/5),returning);
                if(elapsed>=14 && !paid[lane])
                {
                    paid[lane]=true;
                    int room=int.MaxValue-d.vibes;
                    int order=Mathf.Min(GameData.Goal-d.smoked,210+Mathf.Clamp(d.marketStock+d.marketDabs-840,0,210));
                    int dabs=0,bud=0;
                    // Higher-value strains sell first across both kinds of jars.
                    for(int grade=3;grade>=0 && order>0;grade--)
                    {
                        int resin=Mathf.Min(order,d.shopDabs.Count(grade,d.marketDabs),room/8);
                        order-=resin;room-=8*resin;dabs+=resin;
                        int flower=Mathf.Min(order,d.shopBud.Count(grade,d.marketStock),room/5);
                        order-=flower;room-=5*flower;bud+=flower;
                    }
                    d.shopDabs.Take(dabs);d.shopBud.Take(bud);
                    int sold=bud+dabs;
                    int income=bud*5+dabs*8;
                    d.marketDabs-=dabs;d.marketStock-=bud;d.vibes+=income;d.marketEarnings+=income;
                    g.CreditSale(sold);
                    parcel.gameObject.SetActive(sold>0);
                    if((g.Player.transform.position-Window).sqrMagnitude<225)
                        g.HUD.Speak(driver.Find("Head"),sold>0?$"Thanks!   +{income:N0} vibes":"Maybe next time",2.2f);
                    g.Notify();
                }
            }
            else if(elapsed<24.6f)Park(car,bay,24.6f-elapsed);
            else
            {
                float t=elapsed-24.6f;
                float x=start+14*(t<2?t*t*.25f:t-1);
                car.DriveRoute(new(x,.04f,-44),0,x);
                if(x>86)
                {
                    car.gameObject.SetActive(false);
                    return true;
                }
            }
            return false;
        }
    }
}
