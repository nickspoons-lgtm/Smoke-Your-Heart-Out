using System.Collections.Generic;
using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    // Field model. The lid, handle and upper platen turn about a common pin.
    internal sealed class PocketPress
    {
        public Transform Root { get; }
        public Transform Grip { get; }
        readonly Transform hinge, latch, flower, rosin;
        readonly Transform[] lamps=new Transform[6];
        readonly List<Object> parts=new();

        T Own<T>(T part) where T:Object {parts.Add(part);return part;}
        static Transform Node(Transform parent,string label,Vector3 at)
        {
            var t=new GameObject(label).transform;
            t.SetParent(parent,false);
            t.localPosition=at;
            return t;
        }
        public PocketPress(Transform parent)
        {
            Root=Node(parent,"Pocket press",default);
            hinge=Node(Root,"Clamshell hinge",new(-.405f,.025f,0));
            var amber=Own(FarmWorld.Mat(new Color(1,.446f,.046f),.19f));
            var enamel=Own(FarmWorld.PbrMat(new Color(.92f,.296f,.09f),"equipment_enamel",.235f,.002f,new Vector2(3,3)));
            // Neutral grain keeps the orange lacquer independent of the green equipment paint.
            enamel.mainTexture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            enamel.SetFloat("_NormalStrength",.32f);
            var cream=Own(FarmWorld.Mat(new Color(.962f,.83f,.56f),.135f));
            var brass=Own(FarmWorld.Mat(new Color(.952f,.558f,.164f),.55f));
            var iron=Own(FarmWorld.Mat(new Color(.059f,.085f,.11f),.38f));
            var alloy=Own(FarmWorld.Mat(new Color(.58f,.667f,.699f),.61f));
            var wood=Own(FarmWorld.Mat(new Color(.86f,.51f,.34f),0,Resources.Load<Texture2D>("Textures/Generated/CedarGrain"),null,new(1,2)));
            var leaf=Own(FarmWorld.PbrMat(new Color(.61f,.88f,.42f),"plant_bud",0,.005f,Vector2.one));
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor",new Color(.94f,.29f,.012f));
            // Deep rolled edges on both covers. Positions on the lid are measured from the pin.
            Own(Shell(Root,"Lower casting",enamel,
                new(-.186f,-.32f,.219f,.139f,.079f),new(-.18f,-.375f,.257f,.19f,.098f),
                new(-.147f,-.413f,.306f,.221f,.12f),new(-.092f,-.434f,.324f,.242f,.125f),
                new(-.06f,-.43f,.32f,.236f,.118f),new(-.048f,-.416f,.31f,.224f,.112f)));
            Own(Shell(hinge,"Domed cover",enamel,
                new(.066f,.015f,.706f,.196f,.11f),new(.071f,-.003f,.721f,.228f,.117f),
                new(.082f,-.014f,.73f,.238f,.119f),new(.13f,.002f,.714f,.224f,.121f),
                new(.168f,.042f,.684f,.199f,.124f),new(.198f,.096f,.616f,.146f,.109f),
                new(.205f,.147f,.538f,.103f,.092f)));
            // Close the underside of the hollow stamping, visible while opening.
            RoundedPart(hinge,"Insulator",new(.36f,.074f,0),new(.664f,.023f,.41f),iron);
            Mesh Turn(string name,params Vector2[] profile)=>Own(ProceduralArt.BuildLatheMesh(name,profile,40));
            var plate=Turn("Spun platen",new(0,-.025f),new(.184f,-.025f),new(.196f,-.021f),new(.2f,-.014f),
                new(.2f,.011f),new(.194f,.023f),new(.181f,.026f),new(0,.026f));
            var pin=Turn("Shoulder bolt",new(0,-.5f),new(.84f,-.5f),new(1,-.4f),new(1,.39f),new(.91f,.49f),new(0,.5f));
            var barrel=Turn("Sleeved grip",new(0,-.034f),new(.054f,-.03f),new(.067f,-.019f),new(.07f,.014f),
                new(.061f,.035f),new(.057f,.241f),new(.068f,.278f),new(.066f,.31f),new(.047f,.331f),new(0,.338f));
            Transform Mount(Transform root,Mesh mesh,Material finish,Vector3 p,Vector3 scale,float roll=0)
            {
                var t=FarmCraft.Mount(root,mesh,finish,p);
                t.localScale=scale;t.localRotation=Quaternion.Euler(0,0,roll);
                return t;
            }
            Mount(Root,plate,alloy,new(-.031f,-.023f,0),Vector3.one);
            Mount(hinge,plate,alloy,new(.374f,.023f,0),Vector3.one,180);
            Mount(hinge,plate,brass,new(.374f,.052f,0),new(1.018f,.37f,1.018f));
            Mount(Root,plate,brass,new(-.031f,-.048f,0),new(1.018f,.32f,1.018f));
            flower=Mount(Root,plate,leaf,new(-.031f,.045f,0),Vector3.one);
            rosin=Mount(Root,Own(AmberFinish.Pool()),Own(AmberFinish.Create(.48f)),new(-.031f,.009f,0),Vector3.one);
            // A continuous lever from the hinge to a turned walnut grip.
            var spine=new FarmCraft();
            spine.Tube(28,t=>new(.02f+t*.835f,.103f+.148f*Mathf.Sin(t*2.05f),0),.04f,Vector3.forward,14);
            Mount(hinge,Own(spine.Bake("Lever spine")),iron,default,Vector3.one);
            Mount(hinge,barrel,wood,new(.765f,.245f,0),Vector3.one,-90);
            Grip=Node(hinge,"Lever grip",new(.924f,.245f,0));
            foreach(float x in new[]{.769f,.804f,1.018f,1.062f})
                Mount(hinge,pin,brass,new(x,.245f,0),new(.07f,.013f,.07f),-90);
            // Opposing hinge barrels and visible slotted fasteners.
            for(int side=-1;side<=1;side+=2)
            {
                void Bearing(float z,float r,float depth,Material finish)
                {
                    Mount(Root,pin,finish,new(-.405f,.025f,z*side),new(r,depth,r)).localRotation=Quaternion.Euler(90,0,0);
                }
                Bearing(.103f,.084f,.21f,iron);
                Bearing(.204f,.091f,.081f,brass);
                Bearing(.248f,.064f,.028f,alloy);
                RoundedPart(Root,"Slot",new(-.405f,.025f,side*.264f),new(.08f,.011f,.005f),iron).localRotation=Quaternion.Euler(0,0,29);
                RoundedPart(hinge,"Link",new(.039f,.078f,side*.146f),new(.096f,.211f,.061f),brass).localRotation=Quaternion.Euler(0,0,-25);
                for(int i=0;i<7;i++)
                    RoundedPart(hinge,"Cooling slot",new(.205f+i*.041f,.122f,side*.224f),new(.021f,.057f,.014f),iron).localRotation=Quaternion.Euler(0,0,-22);
                RoundedPart(hinge,"Ivory stripe",new(.36f,.093f,side*.236f),new(.519f,.014f,.009f),cream);
                foreach(float x in new[]{.121f,.58f})
                {
                    var bolt=Mount(hinge,pin,brass,new(x,.111f,side*.234f),new(.019f,.017f,.019f));
                    bolt.localRotation=Quaternion.Euler(90,0,0);
                    RoundedPart(hinge,"Screw slot",new(x,.111f,side*.244f),new(.023f,.005f,.004f),iron)
                        .localRotation=Quaternion.Euler(0,0,28*side);
                }
                RoundedPart(Root,"Foot",new(.19f*side,-.19f,0),new(.114f,.03f,.278f),iron);
            }
            latch=Node(Root,"Thumb latch",new(.302f,-.096f,0));
            RoundedPart(latch,"Lock",new(.018f,.052f,0),new(.046f,.19f,.126f),iron);
            RoundedPart(latch,"Thumb pad",new(.041f,.121f,0),new(.026f,.047f,.144f),brass);
            RoundedPart(Root,"Bezel",new(-.035f,-.101f,-.241f),new(.384f,.096f,.022f),brass);
            RoundedPart(Root,"Heat strip",new(-.035f,-.101f,-.254f),new(.364f,.076f,.015f),iron);
            for(int j=0;j<6;j++)
            {
                var p=new Vector3(-.174f+j*.055f,-.101f,-.264f);
                RoundedPart(Root,"Indicator",p,new(.036f,.037f,.005f),alloy);
                lamps[j]=RoundedPart(Root,"Heat",p+Vector3.back*.005f,new(.037f,.038f,.006f),amber);
            }
            Root.gameObject.SetActive(false);
        }

        public static float Travel(float phase)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.45f,phase))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.83f,phase)));
        public void Animate(float phase)
        {
            float squeeze=Travel(phase);
            hinge.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(34,0,squeeze));
            latch.localRotation=Quaternion.Euler(0,0,-46+43*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1,squeeze)));
            float pressed=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.45f,phase));
            flower.localPosition=new(-.031f,.004f+Mathf.Lerp(.048f,.008f,pressed),0);
            float size=.47f+.24f*pressed;
            flower.localScale=new(size,Mathf.Lerp(1.82f,.3f,pressed),size);
            rosin.localScale=new(.363f*pressed,.014f,.354f*pressed);
            rosin.gameObject.SetActive(pressed>.01f);
            for(int i=0;i<lamps.Length;i++)lamps[i].gameObject.SetActive(squeeze*6>i);
        }
        public void Dispose(){foreach(var o in parts)Object.Destroy(o);}
    }
}
