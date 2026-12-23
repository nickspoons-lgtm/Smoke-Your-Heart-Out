using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Transform nozzle,puddle,stream,receiver;
        readonly Transform[] flowers=new Transform[3];
        Transform pilot,needle,drop;
        void DressCabinet(Transform body,Material iron,Material brass,Material green,Material light)
        {
            var ivory=Keep(FarmWorld.Mat(new Color(.95f,.81f,.52f),.36f));
            void Face(string name,float x,float y,float z,float r,Material finish)
            {
                PrimitivePart(body,PrimitiveType.Cylinder,name,new(x,y,z),new(2*r,.012f,2*r),finish)
                    .localRotation=Quaternion.Euler(90,0,0);
            }
            RoundedPart(body,"Toe plate",new(0,.15f,0),new(2.13f,.2f,1.5f),iron);
            RoundedPart(body,"Skirt",new(0,.48f,0),new(2.06f,.42f,1.4f),green);
            RoundedPart(body,"Service panel",new(0,.476f,.7f),new(1.41f,.324f,.04f),iron);
            for(int j=0;j<4;j++)
                RoundedPart(body,"Louvre",new(0,.39f+j*.063f,.726f),new(1.3f,.041f,.055f),green).localRotation=Quaternion.Euler(-26,0,0);
            for(int k=-1;k<=1;k+=2)
            {
                RoundedPart(body,"Crown stripe",new(0,2.3f+k*.198f,.663f),new(1.68f,.016f,.012f),ivory);
                RoundedPart(body,"Folded edge",new(k*1.022f,1.37f,.686f),new(.082f,1.45f,.14f),iron);
                RoundedPart(body,"Coachline",new(0,1.34f+k*.61f,.734f),new(1.96f,.019f,.01f),ivory);
                RoundedPart(body,"Brass fillet",new(k*.48f,1.44f,.743f),new(.016f,.77f,.024f),brass);
                RoundedPart(body,"Brass fillet",new(0,1.44f+k*.396f,.743f),new(.96f,.016f,.024f),brass);
                for(int j=0;j<3;j++)Face("Window stud",k*.43f,1.24f+j*.2f,.766f,.013f,ivory);
                Face("Grip foot",.821f,1.44f+k*.186f,.747f,.059f,iron);
                Face("Grip ferrule",.821f,1.44f+k*.186f,.767f,.044f,brass);
                Face("Cover screw",k*.91f,.835f,.737f,.026f,brass);
                for(int j=0;j<6;j++)
                {
                    float y=.855f+.031f*j;
                    RoundedPart(body,"Air slot",new(k*.61f,y,.734f),new(.42f,.02f,.009f),iron);
                    RoundedPart(body,"Air lip",new(k*.61f,y+.009f,.741f),new(.42f,.009f,.022f),green);
                }
            }
            var grip=new FarmCraft();
            grip.Tube(28,u=>new Vector3(.821f,1.44f-.186f*Mathf.Cos(Mathf.PI*u),.767f+.118f*Mathf.Sin(Mathf.PI*u)),.028f,Vector3.right,12);
            FarmCraft.Mount(body,Remember(grip.Bake("Bow handle")),brass,default);
            Face("Gauge bezel",-.697f,1.692f,.75f,.171f,brass);
            Face("Gauge shadow",-.697f,1.692f,.765f,.155f,iron);
            Face("Porcelain dial",-.697f,1.692f,.78f,.144f,ivory);
            for(int i=-6;i<=6;i++)
            {
                var q=Quaternion.Euler(0,0,i*20);
                RoundedPart(body,"Pressure mark",new Vector3(-.697f,1.692f,.789f)+q*Vector3.up*.117f,
                    new(.008f,i%2==0?.034f:.017f,.005f),i<-3?brass:iron).localRotation=q;
            }
            needle=Group(inlinePress,"Pressure");
            needle.localPosition=new(-.697f,1.692f,.8f);
            RoundedPart(needle,"Needle",new(0,.041f,0),new(.012f,.143f,.006f),iron);
            Face("Needle hub",-.697f,1.692f,.808f,.024f,brass);
            Face("Lamp socket",.715f,1.818f,.749f,.096f,iron);
            Face("Lamp ring",.715f,1.818f,.765f,.073f,brass);
            Face("Unlit lens",.715f,1.818f,.777f,.058f,green);
            pilot=PrimitivePart(inlinePress,PrimitiveType.Sphere,"Cycle light",new(.715f,1.818f,.783f),new(.115f,.115f,.062f),light);
        }

        void BuildFeed(Transform housing,Material iron,Material brass)
        {
            nozzle=Group(inlinePress,"Retracting inlet");
            var tube=ProceduralArt.BuildLatheMesh("Bored feed sleeve",new Vector2[]{
                new(.11f,-.59f),new(.11f,-.056f),new(.122f,-.048f),new(.122f,-.008f),
                new(.114f,0),new(.099f,0),new(.094f,-.006f),new(.094f,-.59f)},32);
            FarmCraft.Mount(nozzle,Remember(tube),brass,default).localRotation=Quaternion.Euler(0,0,-90);
            receiver=Group(inlinePress,"Whole flower outlet");
            var mouth=FarmCraft.Mount(receiver,tube,brass,default);
            mouth.localRotation=Quaternion.Euler(0,0,90);
            PrimitivePart(housing,PrimitiveType.Cylinder,"Outlet",new(.3f,1.054f,.5f),new(.16f,.076f,.16f),brass);
            PrimitivePart(housing,PrimitiveType.Cylinder,"Drain",new(.3f,1.13f,.5f),new(.124f,.004f,.124f),iron);
            for(int j=0;j<3;j++)
                PrimitivePart(nozzle,PrimitiveType.Cylinder,"Feed collar",new(-.062f-j*.052f,0,0),
                    new(.233f,.009f,.233f),iron).localRotation=Quaternion.Euler(0,0,90);
            for(int j=0;j<9;j++)
                RoundedPart(housing,"Fluted die",new(-.31f+j*.057f,1.166f,.565f),new(.027f,.083f,.014f),iron);
            var heads=new FlowerHeads();
            heads.Add(Vector3.zero,.1f);
            var mesh=Remember(heads.Bake());
            for(int i=0;i<flowers.Length;i++)flowers[i]=FarmCraft.Mount(inlinePress,mesh,freshFlower,default);
            var amber=Keep(AmberFinish.Create(.7f));
            drop=PrimitivePart(inlinePress,PrimitiveType.Sphere,"Last drop",default,Vector3.one,amber);
            puddle=FarmCraft.Mount(inlinePress,Remember(AmberFinish.Pool()),amber,default);
            var strand=ProceduralArt.BuildLatheMesh("Amber runoff",new Vector2[]{
                new(0,-1),new(.48f,-.97f),new(.61f,-.85f),new(.57f,-.67f),new(.43f,-.5f),
                new(.31f,-.28f),new(.32f,.24f),new(.43f,.67f),new(.66f,.91f),new(.77f,1),new(0,1)},24);
            stream=FarmCraft.Mount(inlinePress,Remember(strand),amber,default);
        }

        // Animate a representative batch, independently of the simulation tick.
        void AnimatePress(float t)
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            receiver.localPosition=new(.452f-.168f*(Ease(.16f,.35f)-Ease(.813f,.97f)),1.455f,.478f);
            receiver.gameObject.SetActive(passingBud && t<1);
            if(passingBud)
            {
                needle.localRotation=Quaternion.Euler(0,0,120);
                pilot.gameObject.SetActive(t<.985f);
                drop.gameObject.SetActive(false);stream.gameObject.SetActive(false);puddle.gameObject.SetActive(false);
                platen.localPosition=Vector3.up*1.69f;
                nozzle.localPosition=new(-.82f+.55f*(Ease(0,.138f)-Ease(.54f,.69f)),1.455f,.478f);
                for(int i=0;i<flowers.Length;i++)
                {
                    var headBud=flowers[i];
                    float u=Mathf.InverseLerp(.125f+i*.154f,.535f+i*.154f,t);
                    headBud.gameObject.SetActive(u>0 && u<1);
                    headBud.localPosition=new(Mathf.Lerp(-.355f,.367f,u),1.455f-.061f*Mathf.Sin(u*Mathf.PI),.478f);
                    headBud.localRotation=Quaternion.Euler(0,75*i+u*170,90+18*Mathf.Sin(6.28f*u));
                    headBud.localScale=Vector3.one*.94f;
                }
                return;
            }
            float stroke=.64f*Ease(.38f,.5f)+.36f*Ease(.49f,.645f)-Ease(.76f,.985f);
            float load=Ease(.47f,.655f)-Ease(.745f,.895f);
            needle.localRotation=Quaternion.Euler(0,0,120-load*(222+3*Mathf.Sin(t*107)));
            platen.localPosition=Vector3.up*(1.69f-.36f*stroke);
            nozzle.localPosition=new(-.82f+.57f*(Ease(0,.085f)-Ease(.296f,.38f)),1.455f,.478f);
            pilot.gameObject.SetActive(t<.985f);
            float height=Mathf.Min(.16f,platen.localPosition.y-1.316f)*(1-Ease(.621f,.699f));
            for(int i=0;i<flowers.Length;i++)
            {
                var bud=flowers[i];
                float u=Mathf.InverseLerp(.072f+i*.077f,.278f+i*.071f,t);
                bud.gameObject.SetActive(u>0 && height>.001f);
                if(!bud.gameObject.activeSelf)continue;
                float flight=Mathf.Min(1,u/.77f);
                float bounce=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.77f,1,u));
                float radius=.93f+.2f*(1-height/.16f);
                bud.localPosition=new(Mathf.Lerp(-.335f,.13f-i*.157f,1-(1-u)*(1-u)),
                    Mathf.Lerp(1.455f,1.22f+height*.404f,flight*flight)+.022f*bounce,.465f+.026f*i);
                bud.localRotation=Quaternion.Euler(0,i*71+u*170,Mathf.Lerp(-85,0,flight)+bounce*13);
                bud.localScale=new(radius,height/.16f,radius);
            }
            float flow=Ease(.528f,.732f),tail=Ease(.74f,.9f);
            float left=Mathf.Lerp(-.218f,.296f,tail),right=Mathf.Lerp(-.218f,.341f,flow);
            puddle.gameObject.SetActive(right>left && tail<1);
            puddle.localPosition=new((left+right)/2,1.225f,.537f);
            puddle.localScale=new(right-left,.044f-.021f*tail,.171f-.088f*tail);
            float head=Ease(.681f,.762f),end=Ease(.873f,.925f);
            stream.gameObject.SetActive(head>end);
            stream.localPosition=new(.3f,1.226f-.05f*(head+end),.526f);
            float width=.052f*(1-.73f*Ease(.818f,.91f))*(1+.055f*Mathf.Sin(t*107));
            stream.localScale=new(width,.05f*(head-end),width);
            float bead=Ease(.855f,.918f)-Ease(.949f,.972f);
            drop.gameObject.SetActive(bead>0);
            float fall=Mathf.InverseLerp(.915f,.967f,t);
            drop.localPosition=new(.3f,1.212f-.089f*fall*fall,.526f);
            drop.localScale=new Vector3(.037f,.053f,.037f)*bead;
        }
    }
}
