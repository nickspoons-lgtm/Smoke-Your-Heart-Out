using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Transform nozzle,puddle,stream;
        readonly Transform[] flowers=new Transform[3];
        Transform pilot;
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
            PrimitivePart(housing,PrimitiveType.Cylinder,"Outlet",new(.3f,1.054f,.5f),new(.16f,.076f,.16f),brass);
            PrimitivePart(housing,PrimitiveType.Cylinder,"Drain",new(.3f,1.13f,.5f),new(.124f,.004f,.124f),iron);
            var heads=new FlowerHeads();
            heads.Add(Vector3.zero,.1f);
            var mesh=Remember(heads.Bake());
            for(int i=0;i<flowers.Length;i++)flowers[i]=FarmCraft.Mount(inlinePress,mesh,freshFlower,default);
            var amber=Keep(AmberFinish.Create(.7f));
            puddle=FarmCraft.Mount(inlinePress,Remember(AmberFinish.Pool()),amber,default);
            var strand=ProceduralArt.BuildLatheMesh("Amber runoff",new Vector2[]{
                new(0,-1),new(.48f,-.97f),new(.61f,-.85f),new(.57f,-.67f),new(.43f,-.5f),
                new(.31f,-.28f),new(.32f,.24f),new(.43f,.67f),new(.66f,.91f),new(.77f,1),new(0,1)},24);
            stream=FarmCraft.Mount(inlinePress,Remember(strand),amber,default);
        }

        // One cycle per delivery. All parts stay behind the inspection glass.
        void AnimatePress(float t)
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float stroke=Ease(.39f,.6f)-Ease(.75f,.98f);
            platen.localPosition=Vector3.up*(1.69f-.36f*stroke);
            nozzle.localPosition=new(-.82f+.52f*(Ease(0,.08f)-Ease(.29f,.39f)),1.455f,.49f);
            pilot.gameObject.SetActive(t<.985f);
            float height=Mathf.Min(.16f,platen.localPosition.y-.095f-1.22f)*(1-Ease(.6f,.67f));
            for(int i=0;i<flowers.Length;i++)
            {
                var bud=flowers[i];
                float u=Mathf.InverseLerp(.06f+i*.08f,.28f+i*.072f,t);
                bud.gameObject.SetActive(u>0 && height>.001f);
                if(!bud.gameObject.activeSelf)continue;
                float fall=Mathf.InverseLerp(.32f,1,u);
                bud.localPosition=new(Mathf.Lerp(-.39f,.138f-i*.15f,u),
                    Mathf.Lerp(1.455f,1.22f+height*.44f,fall*fall),.468f+.018f*i);
                bud.localRotation=Quaternion.Euler(0,i*71+u*170,0);
                bud.localScale=new(1.04f,height/.16f,1.04f);
            }
            float flow=Ease(.52f,.74f),tail=Ease(.74f,.93f);
            float left=Mathf.Lerp(-.22f,.3f,tail),right=Mathf.Lerp(-.22f,.34f,flow);
            puddle.gameObject.SetActive(right>left && tail<1);
            puddle.localPosition=new((left+right)/2,1.225f,.526f);
            puddle.localScale=new(right-left,.047f,.174f-.045f*tail);
            float head=Ease(.71f,.81f),end=Ease(.91f,.99f);
            stream.gameObject.SetActive(head>end);
            stream.localPosition=new(.3f,1.226f-.05f*(head+end),.526f);
            stream.localScale=new(.05f,.05f*(head-end),.05f);
        }
    }
}
