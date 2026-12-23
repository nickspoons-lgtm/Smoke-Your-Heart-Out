using UnityEngine;
using static UnityEngine.Mathf;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class SiloFleet
    {
        sealed class Ram
        {
            readonly Transform sleeve,shaft,collar;
            readonly float size;
            internal Ram(Transform parent,float bore,Material metal,Material polish,Material rubber)
            {
                size=bore;
                Transform Rod(string name,Material mat)=>PrimitivePart(parent,PrimitiveType.Cylinder,name,default,Vector3.one,mat);
                sleeve=Rod("Hydraulic barrel",metal);
                shaft=Rod("Chrome piston",polish);
                collar=Rod("Wiper seal",rubber);
            }
            public void Stroke(Vector3 a,Vector3 b)
            {
                var v=b-a;
                var rot=Quaternion.FromToRotation(Vector3.up,v.normalized);
                float length=v.magnitude;
                float tube=Min(length*.92f,size*6.1f);
                void Fit(Transform section,float start,float end,float diameter)
                {
                    section.localPosition=a+v.normalized*((start+end)*.5f);
                    section.localRotation=rot;
                    section.localScale=new(diameter,(end-start)*.5f,diameter);
                }
                Fit(sleeve,0,tube,size);
                Fit(shaft,tube*.9f,length,size*.58f);
                Fit(collar,tube-.018f,tube+.005f,size*1.12f);
            }
        }

        sealed class Arm
        {
            public Transform upper,forearm,elbow,wrist;
            public Transform[] fingers=new Transform[2];
            public Ram ram;
            public int side;
            public void Reach(Vector3 target,float grip)
            {
                Vector3 shoulder=new(.456f*side,.77f,.17f);
                var d=target-shoulder;
                var axis=d.normalized;
                float distance=Min(1.27f,d.magnitude);
                var bend=Vector3.ProjectOnPlane(new Vector3(side,.31f,-.26f),axis).normalized;
                var joint=shoulder+axis*distance*.5f+bend*Sqrt(Max(0,.4096f-.25f*distance*distance));
                var end=shoulder+axis*distance;
                void Link(Transform link,Vector3 start,Vector3 stop)
                {
                    link.localPosition=(start+stop)*.5f;
                    link.localRotation=Quaternion.FromToRotation(Vector3.up,stop-start);
                }
                Link(upper,shoulder,joint);
                Link(forearm,joint,end);
                elbow.localPosition=joint;
                ram.Stroke(Vector3.Lerp(joint,shoulder,.54f),Vector3.Lerp(joint,end,.74f));
                wrist.localPosition=end;
                wrist.localRotation=Quaternion.Euler(target.y>1.2f?90:28,0,0);
                for(int j=0;j<2;j++)
                    fingers[j].localRotation=Quaternion.Euler(0,(j==0?-1:1)*Lerp(24,side==1?-9:-4,grip),0);
            }
        }

        Mesh linkMesh,bladeMesh,clawMesh,capMesh;
        readonly Material[] liveries=new Material[6];
        readonly Transform[] siloRings=new Transform[6];
        PickerOptics optics;
        Material chrome;
        static readonly Color[] PaintJobs={
            new(.97f,.52f,.039f),new(.047f,.63f,.54f),new(.86f,.106f,.045f),
            new(.28f,.35f,.85f),new(.96f,.76f,.44f),new(.42f,.69f,.088f)};
        static readonly float[] Patina={.83f,.62f,.94f,.76f,.88f,.58f};
        internal static Material Enamel(int id=0,float wear=.43f)
        {
            var paint=new Material(Resources.Load<Shader>("OrchardEnamel"));
            paint.mainTexture=Resources.Load<Texture2D>("Textures/Generated/HarvestEnamel");
            paint.color=PaintJobs[id];
            paint.SetColor("_Stripe",id==4 || id==0?new Color(.055f,.094f,.118f):new Color(1,.82f,.49f));
            paint.SetFloat("_Livery",id);paint.SetFloat("_Wear",wear);
            return paint;
        }

        void Fabricate()
        {
            chrome=FarmWorld.Mat(new Color(.72f,.79f,.85f),.7f);
            optics=gameObject.AddComponent<PickerOptics>();
            capMesh=Keep(FarmCraft.Lid());
            linkMesh=Keep(ProceduralArt.BuildLatheMesh("Forged link",new Vector2[]{
                new(.053f,-.32f),new(.08f,-.294f),new(.078f,-.24f),new(.055f,-.178f),
                new(.043f,.169f),new(.064f,.218f),new(.067f,.286f),new(.037f,.32f)},16));
            var hook=new FarmCraft();
            hook.Tube(24,t=>new(.094f*Sin(PI*t)-.04f*t,0,.31f*t),.031f,Vector3.up);
            clawMesh=Keep(hook.Bake("Articulated talon"));
            var blade=new FarmCraft();
            blade.Skin(8,16,(u,v)=>new((.06f*Cos(u*2*PI)+.036f)*(1-v)+.023f*Sin(v*PI),.022f*Sin(u*2*PI)*(1-v),.38f*v));
            bladeMesh=Keep(blade.Bake("Bypass blade"));
            var ring=new FarmCraft();
            ring.Tube(96,t=>new Vector3(1.86f*Cos(t*2*PI),0,1.86f*Sin(t*2*PI)),.063f,Vector3.up);
            var hoop=Keep(ring.Bake("Reinforcement hoop"));
            for(int k=0;k<6;k++)
            {
                siloRings[k]=FarmCraft.Mount(transform,hoop,paint,new(Dock.x,2.46f+.86f*k,-23));
                siloRings[k].gameObject.SetActive(false);
            }
        }

        void FitTools(Worker bot,Material coat)
        {
            var b=bot.body;
            bot.hinge=Child(b,"Hydraulic hinge",new(0,1.26f,-.95f));
            FarmCraft.Mount(bot.hinge,capMesh,coat,new(0,0,.42f));
            for(int j=0;j<2;j++)
            {
                int s=2*j-1;
                bot.lift[j]=new Ram(b,.06f,steel,chrome,tread);
                var pin=PrimitivePart(bot.hinge,PrimitiveType.Cylinder,"Pivot pin",new(.17f*s,0,.015f),new(.082f,.164f,.082f),chrome);
                pin.localRotation=Quaternion.Euler(0,0,90);
                RoundedPart(bot.hinge,"Pivot ear",new(.482f*s,0,.225f),new(.101f,.059f,.113f),steel);
                var arm=bot.arms[j]=new Arm{side=s,ram=new Ram(b,.066f,steel,chrome,tread)};
                arm.upper=FarmCraft.Mount(b,linkMesh,coat,default);
                arm.forearm=FarmCraft.Mount(b,linkMesh,steel,default);
                arm.elbow=PrimitivePart(b,PrimitiveType.Sphere,"Elbow bearing",default,Vector3.one*.179f,coat);
                arm.wrist=Child(b,j==0?"Gripper":"Shears",default);
                PrimitivePart(arm.wrist,PrimitiveType.Sphere,"Pivot",default,Vector3.one*.154f,steel);
                for(int k=0;k<2;k++)
                {
                    var finger=arm.fingers[k]=Child(arm.wrist,"Knuckle",new((2*k-1)*(j==0?.066f:.018f),k*.014f,0));
                    var tool=FarmCraft.Mount(finger,j==0?clawMesh:bladeMesh,j==0?coat:chrome,default);
                    if(k==0)tool.localRotation=Quaternion.Euler(0,0,180);
                }
            }
            for(int k=0;k<6;k++)
                bot.lights[k]=RoundedPart(b,"Fleet rank",new((k-2.5f)*.079f,.734f,.577f),new(.055f,.048f,.038f),iris);
            var sample=Keep(FarmCraft.Crop(4));
            bot.sprig=FarmCraft.Mount(bot.arms[0].wrist,sample,GetComponent<FarmWorld>().FlowerFinish,new(0,.139f,.22f));
            bot.sprig.localScale=Vector3.one*.39f;
            bot.sprig.gameObject.SetActive(false);
        }

        static void Pose(Worker bot,float open,float t)
        {
            bot.hinge.localRotation=Quaternion.Euler(-104*open,0,0);
            for(int j=0;j<2;j++)
            {
                float side=2*j-1;
                var end=bot.hinge.localPosition+bot.hinge.localRotation*new Vector3(.48f*side,0,.225f);
                bot.lift[j].Stroke(new(.455f*side,.884f,-.73f),end);
            }
            float Phase(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float reach=Phase(0,.18f)-Phase(.76f,1);
            var left=Vector3.Lerp(new(-.61f,.64f,.81f),new(-.08f,1.65f,-.42f),Phase(.42f,.74f));
            float arc=Sin(PI*Phase(.42f,.74f));
            left.x-=arc*.26f;
            left.y+=arc*.33f;
            var idle=new Vector3(-.647f,.71f,.58f);
            bot.arms[0].Reach(Vector3.Lerp(idle,left,reach),Phase(.16f,.28f)-Phase(.72f,.8f));
            bot.arms[1].Reach(Vector3.Lerp(new(.638f,.7f,.56f),new(.16f,.472f,.865f),Phase(.09f,.29f)-Phase(.43f,.64f)),
                Phase(.28f,.4f)-Phase(.44f,.62f));
            bot.sprig.gameObject.SetActive(t>.38f && t<.77f);
        }
    }
}

