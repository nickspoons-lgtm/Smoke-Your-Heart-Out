using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        readonly OrchardTruck[] trucks=new OrchardTruck[2];
        readonly Transform[] walkers=new Transform[2];
        Transform parcel;
        float timer;
        int lane;
        bool paid;
        void ResetVisit()
        {
            car.gameObject.SetActive(false);
            driver.gameObject.SetActive(false);
            car=null;timer=0;paid=false;
        }
        void BeginVisit()
        {
            if(!trucks[lane])
            {
                trucks[lane]=OrchardTruck.Customer(transform,lane==1);
                var walker=walkers[lane]=Farmhand.Create(transform,lane==0);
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
            car=trucks[lane];driver=walkers[lane];
            parcel=driver.GetComponent<Farmhand>().Grip.Find("Parcel");
            parcel.gameObject.SetActive(false);
            car.gameObject.SetActive(true);
        }
        // Follow the same quarter circle in reverse when backing out.
        void Park(float bay,float t)
        {
            float angle=Mathf.Min(1,t/2.5f)*Mathf.PI*.5f;
            float extra=1.5f*Mathf.Clamp01((t-2.5f)/.8f);
            car.DriveRoute(new(bay-6+6*Mathf.Sin(angle),.04f,-50+6*Mathf.Cos(angle)-extra),
                angle*Mathf.Rad2Deg,bay-6+angle*6+extra);
        }
        void Walk(float bay,float t,bool returning)
        {
            Vector3 door=new(bay+1.67f,.06f,-51.5f),hood=new(bay+1.67f,.06f,-55);
            Vector3 porch=new(-36,.06f,-57.6f),till=new(-36,.06f,-61.6f);
            float middle=Vector3.Distance(hood,porch);
            float distance=t*(7.5f+middle);
            Vector3 a=door,b=hood;
            if(distance>3.5f){distance-=3.5f;a=hood;b=porch;
                if(distance>middle){distance-=middle;a=porch;b=till;}}
            driver.position=Vector3.MoveTowards(a,b,distance);
            driver.rotation=Quaternion.RotateTowards(driver.rotation,Quaternion.LookRotation(returning?a-b:b-a),Time.deltaTime*420);
        }
        void Visit(GameManager g,float dt)
        {
            var d=g.Data;
            if(!car)
            {
                // Wait between departures and new arrivals, even if the shop
                // temporarily runs dry. The shop update pauses with gameplay.
                if(d.customerWait>0)
                {
                    float consumed=Mathf.Min(d.customerWait,dt);
                    d.customerWait-=consumed;
                    dt-=consumed;
                    if(d.customerWait>0)return;
                }
                if(d.marketStock+d.marketDabs<=0)return;
                BeginVisit();
            }
            timer+=dt;
            float bay=lane==0?-40:-32;
            float start=bay-6;
            bool walking=timer>=8.3f && timer<21.3f;
            driver.gameObject.SetActive(walking);
            car.driverSeat.gameObject.SetActive(!walking);
            if(timer<5)
            {
                float t=timer/5;
                float x=Mathf.Lerp(-86,start,t*(1.5f-.5f*t));
                car.DriveRoute(new(x,.04f,-44),0,x);
            }
            else if(timer<8.3f)Park(bay,timer-5);
            else if(walking)
            {
                bool returning=timer>=16.3f;
                Walk(bay,Mathf.Clamp01((returning?21.3f-timer:timer-8.3f)/5),returning);
                if(timer>=14 && !paid)
                {
                    paid=true;
                    int room=int.MaxValue-d.vibes;
                    int order=210+Mathf.Clamp(d.marketStock+d.marketDabs-840,0,210);
                    int dabs=Mathf.Min(order/2,d.marketDabs,room/8);
                    int bud=Mathf.Min(order-dabs,d.marketStock,(room-8*dabs)/5);
                    int sold=bud+dabs;
                    int income=bud*5+dabs*8;
                    d.marketDabs-=dabs;d.marketStock-=bud;d.vibes+=income;d.marketEarnings+=income;
                    parcel.gameObject.SetActive(sold>0);
                    if((g.Player.transform.position-Window).sqrMagnitude<225)
                        g.HUD.Speak(driver.Find("Head"),sold>0?$"Thanks!   +{income:N0} vibes":"Maybe next time",2.2f);
                    g.Notify();
                }
            }
            else if(timer<24.6f)Park(bay,24.6f-timer);
            else
            {
                float t=timer-24.6f;
                float x=start+14*(t<2?t*t*.25f:t-1);
                car.DriveRoute(new(x,.04f,-44),0,x);
                if(x>86)
                {
                    ResetVisit();
                    lane=1-lane;
                    d.customerWait=Random.Range(1,601);
                }
            }
        }
    }
}
