using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Transform nozzle,receiver;
        Material millFlowers;
        readonly Vector4[] footprints=new Vector4[3];
        static readonly int BedShadows=Shader.PropertyToID("_BedShadows");
        Mesh chaff;
        Transform chaffRoot;
        readonly Vector3[] flecks=new Vector3[3*7*4];

        // A handful of torn sepals per impact. Use one small dynamic mesh for all
        // three bursts so the press never spawns or destroys particles per cycle.
        void BuildChaff()
        {
            chaff=Remember(new Mesh{name="Loose bracts"});
            chaff.MarkDynamic();
            var indices=new int[flecks.Length/4*6];
            var colors=new Color32[flecks.Length];
            for(int i=0;i<flecks.Length/4;i++)
            {
                int k=i*4,j=i*6;
                indices[j]=k;indices[j+1]=k+1;indices[j+2]=k+2;
                indices[j+3]=k;indices[j+4]=k+2;indices[j+5]=k+3;
                colors[k]=colors[k+3]=new Color32(92,116,27,255);
                colors[k+1]=i%3==0?new Color32(255,172,42,255):new Color32(159,203,50,255);
                colors[k+2]=new Color32(223,229,87,255);
            }
            chaff.vertices=flecks;chaff.triangles=indices;chaff.colors32=colors;
            chaff.bounds=new Bounds(new(0,1.29f,.5f),new(.65f,.22f,.29f));
            chaffRoot=FarmCraft.Mount(inlinePress,chaff,Keep(new Material(Resources.Load<Shader>("MillChaff"))),default);
        }

        void Shed(int index,float t,float contact,float x,float z,float height)
        {
            for(int j=0;j<7;j++)
            {
                int id=index*7+j;
                float phase=id*2.39996f;
                float age=Mathf.Clamp01((t-contact-.003f*(j%3))/(.061f+.006f*j));
                float spread=(1-(1-age)*(1-age))*(.066f+.009f*(j%4));
                float size=.006f*(1+.18f*(id%4))*Mathf.SmoothStep(0,1,age*7)*
                    (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.505f,.603f,t)));
                var p=new Vector3(x+Mathf.Sin(phase)*spread,
                    1.224f+Mathf.Min(height*.82f,age*(1-age)*(.17f+.033f*j)),
                    Mathf.Min(.567f,z+Mathf.Cos(phase)*spread));
                float spin=phase+age*(j%2==0?6:-8);
                var tip=new Vector3(Mathf.Cos(spin),Mathf.Sin(spin)*(1-age),Mathf.Sin(spin)*age)*size;
                var side=new Vector3(-Mathf.Sin(spin),Mathf.Cos(spin)*(1-age),Mathf.Cos(spin)*age)*size*.42f;
                int k=id*4;
                flecks[k]=p-tip;flecks[k+1]=p+side;
                flecks[k+2]=p+tip;flecks[k+3]=p-side;
            }
        }
        readonly Transform[] flowers=new Transform[3];
        Transform pilot,needle,drop,rollerTray;
        readonly Transform[] rollers=new Transform[9];
        readonly Transform[] strands=new Transform[3];
        Material copper;
        Transform drainRing;
        readonly Transform[] plumes=new Transform[6];
        readonly Transform[] beads=new Transform[3];
        // The carriage slides out of the back of the cabinet during the whole-bud pass.
        void BuildTransport(Transform housing,Material iron)
        {
            rollerTray=Group(inlinePress,"Retractable transfer rollers");
            var steel=Keep(FarmWorld.Mat(new Color(.92f,.94f,1),.42f,
                Resources.Load<Texture2D>("Textures/Generated/OrchardSteel"),null,Vector2.one));
            var roller=Remember(ProceduralArt.BuildLatheMesh("Knurled wheel",new Vector2[]{
                new(0,-.091f),new(.019f,-.091f),new(.024f,-.087f),new(.024f,-.069f),
                new(.0215f,-.064f),new(.0215f,.064f),new(.024f,.069f),new(.024f,.087f),
                new(.019f,.091f),new(.012f,.091f),new(.012f,.099f),new(.01f,.102f),new(0,.102f)},24));

            for(int i=0;i<rollers.Length;i++)
            {
                float x=(i-4)*.052f;
                rollers[i]=FarmCraft.Mount(rollerTray,roller,i%2==0?copper:steel,new(x,0,0));
            }
            // Match the rotation of each slotted spindle to the travel of the buds.
            var groove=new FarmCraft();
            groove.Tube(1,t=>new(.016f*(t-.5f),.103f,0),.0024f,Vector3.forward,6);
            var key=Remember(groove.Bake("Spindle keyway"));
            foreach(var wheel in rollers)FarmCraft.Mount(wheel,key,iron,default);
            RoundedPart(rollerTray,"Roller rail",new(0,-.021f,.092f),new(.478f,.055f,.015f),iron);
            RoundedPart(rollerTray,"Chain cover",new(0,-.039f,.104f),new(.47f,.008f,.009f),copper);
            foreach(int sign in new[]{-1,1})
            {
                PrimitivePart(rollerTray,PrimitiveType.Cylinder,"Slide",new(sign*.19f,-.036f,-.27f),
                    new(.028f,.35f,.028f),steel).localRotation=Quaternion.Euler(90,0,0);
                PrimitivePart(housing,PrimitiveType.Cylinder,"Die guide",new(sign*.322f,1.602f,.214f),
                    new(.045f,.445f,.045f),steel);
                for(int j=0;j<3;j++)
                    PrimitivePart(housing,PrimitiveType.Cylinder,"Guide collar",new(sign*.322f,1.246f+j*.023f,.214f),
                        new(.078f,.009f,.078f),copper);
                PrimitivePart(housing,PrimitiveType.Cylinder,"Guide base",new(sign*.322f,1.157f,.214f),
                    new(.091f,.089f,.091f),iron);
            }
        }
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
            BuildDial(body,iron,ivory,brass);
            Face("Lamp socket",.715f,1.818f,.749f,.096f,iron);
            Face("Lamp ring",.715f,1.818f,.765f,.073f,brass);
            Face("Unlit lens",.715f,1.818f,.777f,.058f,green);
            pilot=PrimitivePart(inlinePress,PrimitiveType.Sphere,"Cycle light",new(.715f,1.818f,.783f),new(.115f,.115f,.062f),light);
        }

        void BuildFeed(Transform housing,Material iron,Material brass)
        {
            BuildTransport(housing,iron);
            nozzle=Group(inlinePress,"Retracting inlet");
            var tube=ProceduralArt.BuildLatheMesh("Bored feed sleeve",new Vector2[]{
                new(.11f,-.59f),new(.11f,-.056f),new(.122f,-.048f),new(.122f,-.008f),
                new(.114f,0),new(.099f,0),new(.094f,-.006f),new(.094f,-.59f)},32);
            FarmCraft.Mount(nozzle,Remember(tube),brass,default).localRotation=Quaternion.Euler(0,0,-90);
            receiver=Group(inlinePress,"Whole flower outlet");
            var mouth=FarmCraft.Mount(receiver,tube,brass,default);
            mouth.localRotation=Quaternion.Euler(0,0,90);
            // A shallow dished channel on the die carries the oil to the funnel.
            var gutter=new FarmCraft();
            gutter.Skin(32,18,(u,v)=>{
                float angle=u*Mathf.PI*2;
                float lip=Mathf.SmoothStep(0,1,v);
                float w=.075f-.038f*lip;
                float z=w*Mathf.Cos(angle);
                return new(.171f+.129f*v,1.204f+.009f*Mathf.Sin(angle)+.016f*(z*z/(w*w))-.012f*lip,.526f+z);
            },true);
            FarmCraft.Mount(housing,Remember(gutter.Bake("Runoff channel")),copper,default);
            var vapour=Keep(new Material(Resources.Load<Shader>("SunsetVapour")));
            var veil=new FarmCraft();
            veil.Skin(1,1,(u,v)=>new(u-.5f,v-.5f,0));
            var quad=Remember(veil.Bake("Steam curl"));
            var tint=new Color(1,.894f,.68f,.34f);
            quad.colors=new[]{tint,tint,tint,tint};
            for(int i=0;i<plumes.Length;i++)
                plumes[i]=FarmCraft.Mount(inlinePress,quad,vapour,default);
            var throat=ProceduralArt.BuildLatheMesh("Flared catch funnel",new Vector2[]{
                new(.046f,-.132f),new(.046f,-.052f),new(.053f,-.037f),new(.084f,-.014f),
                new(.087f,-.005f),new(.084f,0),new(.074f,0),new(.071f,-.009f),
                new(.035f,-.036f),new(.032f,-.062f),new(.032f,-.113f)},40);
            FarmCraft.Mount(housing,Remember(throat),copper,new(.305f,1.136f,.526f));
            PrimitivePart(housing,PrimitiveType.Cylinder,"Drain",new(.305f,1.113f,.526f),new(.112f,.004f,.112f),iron);
            for(int j=0;j<3;j++)
                PrimitivePart(nozzle,PrimitiveType.Cylinder,"Feed collar",new(-.062f-j*.052f,0,0),
                    new(.233f,.009f,.233f),iron).localRotation=Quaternion.Euler(0,0,90);
            RoundedPart(housing,"Heat sink",new(-.052f,1.156f,.558f),new(.535f,.092f,.032f),iron);
            for(int j=0;j<17;j++)
            {
                float x=-.293f+j*.03f;
                RoundedPart(housing,"Heat fin",new(x,1.155f,.574f),new(.012f,.081f,.036f),copper);
            }
            RoundedPart(housing,"Lower ferrule",new(-.052f,1.115f,.571f),new(.523f,.013f,.041f),iron);
            var heads=new FlowerHeads();
            heads.Add(Vector3.zero,.1f);
            var mesh=Remember(heads.Bake());
            millFlowers=Keep(new Material(freshFlower));
            for(int i=0;i<flowers.Length;i++)flowers[i]=FarmCraft.Mount(inlinePress,mesh,millFlowers,default);
            BuildChaff();
            var amber=millResin=Keep(AmberFinish.Create(.58f));
            var ripple=new FarmCraft();
            ripple.Tube(36,u=>new(Mathf.Cos(u*6.283185f),0,Mathf.Sin(u*6.283185f)),.127f,Vector3.up);
            drainRing=FarmCraft.Mount(inlinePress,Remember(ripple.Bake("Impact ring")),amber,new(.305f,1.121f,.526f));
            for(int i=0;i<beads.Length;i++)
                beads[i]=PrimitivePart(inlinePress,PrimitiveType.Sphere,"Exuded resin",default,Vector3.one,amber);
            drop=PrimitivePart(inlinePress,PrimitiveType.Sphere,"Last drop",default,Vector3.one,amber);
            BuildPour(amber);
            var strand=ProceduralArt.BuildLatheMesh("Amber runoff",new Vector2[]{
                new(0,-1),new(.48f,-.97f),new(.61f,-.85f),new(.57f,-.67f),new(.43f,-.5f),
                new(.31f,-.28f),new(.32f,.24f),new(.43f,.67f),new(.66f,.91f),new(.77f,1),new(0,1)},24);
            Remember(strand);
            for(int i=0;i<strands.Length;i++)
                strands[i]=FarmCraft.Mount(inlinePress,strand,amber,default);
        }

        // Animate a representative batch, independently of the simulation tick.
        void AnimatePress(float t)
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            for(int j=0;j<plumes.Length;j++)
            {
                float age=(t-.745f-.014f*j)/.178f;
                var plume=plumes[j];
                plume.gameObject.SetActive(!passingBud && age>0 && age<1);
                if(!plume.gameObject.activeSelf)continue;
                float drift=Mathf.Sin(j*4.2f+age*3.1f);
                float size=.128f*Mathf.Sin(age*Mathf.PI);
                plume.localPosition=new(-.197f+.068f*j+.028f*drift,1.254f+.31f*age,.623f+.009f*drift);
                plume.localScale=new(size,size*(.64f+age),1);
                plume.localRotation=Quaternion.Euler(0,0,j*51+46*age);
            }
            chaffRoot.gameObject.SetActive(!passingBud && t>.226f && t<.603f);
            rollerTray.gameObject.SetActive(passingBud && t<1);
            receiver.localPosition=new(.452f-.168f*(Ease(.16f,.35f)-Ease(.813f,.97f)),1.455f,.478f);
            receiver.gameObject.SetActive(passingBud && t<1);
            if(passingBud)
            {
                // A route switch can skip the last frame of the outgoing cycle.
                System.Array.Clear(footprints,0,footprints.Length);
                copper.SetVectorArray(BedShadows,footprints);
                millFlowers.SetFloat("_Crush",0);
                copper.SetFloat("_Heat",0);
                float extend=Ease(0,.172f)-Ease(.835f,1);
                rollerTray.localPosition=new(0,1.366f,Mathf.Lerp(-.39f,.478f,extend));
                float turns=Mathf.Clamp(t-.1f,0,.75f)*(.722f/.41f)/.0215f;
                for(int j=0;j<rollers.Length;j++)
                    rollers[j].localRotation=Quaternion.Euler(0,0,27*j-turns*Mathf.Rad2Deg)*Quaternion.Euler(90,0,0);
                drainRing.gameObject.SetActive(false);
                foreach(var bubble in beads)bubble.gameObject.SetActive(false);
                foreach(var thread in strands)thread.gameObject.SetActive(false);
                SetPressure(0,0,0);
                pilot.gameObject.SetActive(t<.985f);
                drop.gameObject.SetActive(false);runoff.gameObject.SetActive(false);catchPool.gameObject.SetActive(false);
                platen.localPosition=Vector3.up*1.69f;
                nozzle.localPosition=new(-.82f+.55f*(Ease(0,.138f)-Ease(.54f,.69f)),1.455f,.478f);
                for(int i=0;i<flowers.Length;i++)
                {
                    var headBud=flowers[i];
                    float u=Mathf.InverseLerp(.125f+i*.154f,.535f+i*.154f,t);
                    headBud.gameObject.SetActive(u>0 && u<1);
                    float x=Mathf.Lerp(-.355f,.367f,u);
                    float contact=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.291f,.197f,Mathf.Abs(x)));
                    float ride=1.443f+.0028f*Mathf.Cos(2*Mathf.PI*x/.052f);
                    headBud.localPosition=new(x,Mathf.Lerp(1.455f,ride,contact),.478f+.005f*Mathf.Sin(i*5+u*6));
                    headBud.localRotation=Quaternion.Euler(8*Mathf.Sin(6.28f*u),6*Mathf.Cos(i+u*5)+contact*76*Mathf.Sin(6.28f*u),90+contact*9*Mathf.Sin(i*7+u*13));
                    headBud.localScale=Vector3.one*.94f;
                }
                return;
            }
            float stroke=.64f*Ease(.38f,.5f)+.36f*Ease(.49f,.645f)-Ease(.76f,.985f);
            float load=Ease(.47f,.655f)-Ease(.745f,.895f);
            copper.SetFloat("_Heat",load);
            SetPressure(stroke,load,t);
            platen.localPosition=Vector3.up*(1.69f-.36f*stroke);
            nozzle.localPosition=new(-.82f+.57f*(Ease(0,.085f)-Ease(.296f,.38f)),1.455f,.478f);
            pilot.gameObject.SetActive(t<.985f);
            float height=Mathf.Min(.16f,platen.localPosition.y-1.316f)*(1-Ease(.621f,.699f));
            float crush=1-height/.16f;
            millFlowers.SetFloat("_Crush",crush);
            for(int i=0;i<flowers.Length;i++)
            {
                var bud=flowers[i];
                float launch=.072f+i*.077f;
                float landingTime=.226f+i*.066f;
                float flight=Mathf.InverseLerp(launch,landingTime,t);
                float settle=Mathf.InverseLerp(landingTime,landingTime+.084f,t);
                float bounce=4*settle*(1-settle)*(.029f-.005f*i);
                float size=i==0?.98f:i==1?.89f:.94f;
                float land=.122f-.148f*i;
                float z=i==0?.473f:i==1?.517f:.488f;
                float drift=i==2?-.017f:.026f;
                float x=Mathf.Lerp(-.346f,land-drift,1-(1-flight)*(1-flight))+
                    drift*(1-(1-settle)*(1-settle));
                float lift=(1-flight*flight)*.175f+bounce;
                float tilt=(i==0?22:i==1?-14:31)*(1-crush);
                float wobble=(i==1?1:-1)*Mathf.Sin(settle*7)*19*(1-settle);
                float radius=size*(1+.27f*crush);
                float scaleY=height/.16f*size;
                bud.gameObject.SetActive(flight>0 && height>.001f);
                bud.localPosition=new(x,1.22f+scaleY*.0625f+lift,Mathf.Lerp(.478f,z,flight));
                bud.localRotation=Quaternion.Euler(0,i*71+flight*156+settle*14,
                    Mathf.Lerp(-90,tilt,flight)+wobble);
                bud.localScale=new(radius,scaleY,radius);
                Vector3 root=inlinePress.TransformPoint(new Vector3(x,1.22f,z));
                footprints[i]=new(root.x,root.z,Mathf.Clamp01(1-lift*9)*Mathf.Clamp01(height*70),radius);
                if(chaffRoot.gameObject.activeSelf)Shed(i,t,landingTime,land,z,height);
            }
            copper.SetVectorArray(BedShadows,footprints);
            if(chaffRoot.gameObject.activeSelf)chaff.SetVertices(flecks);
            // Smaller beads well up individually before joining the runoff.
            for(int i=0;i<beads.Length;i++)
            {
                float birth=.495f+i*.027f;
                float size=Ease(birth,birth+.076f)-Ease(.626f+i*.025f,.702f+i*.024f);
                var beadHead=beads[i];
                beadHead.gameObject.SetActive(size>0);
                beadHead.localPosition=new(-.159f+.146f*i,1.226f,.559f+.015f*size);
                beadHead.localScale=new Vector3(.125f,.026f,.064f)*size;
            }
            float left=Pour(t);
            // Adhesion stretches three fine resin threads off the lifting hot plate.
            // Shortening both ends after the break keeps the tips on the receding pool.
            for(int i=0;i<strands.Length;i++)
            {
                var thread=strands[i];
                float x=.02f+.063f*i;
                float stretch=Ease(.76f,.839f+.012f*i);
                float release=Ease(.809f+.011f*i,.834f+.011f*i);
                bool visible=t>.76f && release<1 && x>=left;
                thread.gameObject.SetActive(visible);
                if(!visible)continue;
                Vector3 foot=new(x,1.23f,.55f);
                Vector3 tip=new(x-.019f*stretch,platen.localPosition.y-.091f,.548f);
                Vector3 span=(tip-foot)*(1-release);
                thread.localPosition=foot+span*.5f;
                thread.localRotation=Quaternion.FromToRotation(Vector3.up,span);
                float radius=(.029f-.019f*stretch)*(1-release);
                thread.localScale=new(radius,span.magnitude*.5f,radius);
            }
            float impact=Ease(.749f,.801f)-Ease(.801f,.866f)+Ease(.938f,.961f)-Ease(.961f,.995f);
            drainRing.gameObject.SetActive(impact>0);
            drainRing.localScale=new Vector3(.048f,.029f,.048f)*impact;
            drainRing.localPosition=new(.305f,1.122f+.005f*impact,.526f);
            float bead=Ease(.847f,.911f)-Ease(.946f,.963f);
            drop.gameObject.SetActive(bead>0);
            float fall=Mathf.InverseLerp(.903f,.954f,t);
            drop.localPosition=new(.316f-.011f*fall,1.201f-.094f*fall*fall,.527f);
            drop.localScale=new Vector3(.036f,.045f+.019f*Mathf.Sin(fall*Mathf.PI),.036f)*bead;
        }
    }
}
