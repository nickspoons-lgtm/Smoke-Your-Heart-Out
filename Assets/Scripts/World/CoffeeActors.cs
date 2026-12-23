using UnityEngine;
using static SmokeYourHeartOut.Coachwork;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Short procedural performance, driven in real time while the farm is paused.
    internal sealed partial class CoffeeActors : MonoBehaviour
    {
        internal class Parent
        {
            internal Transform body,head,mouth,arm,gesture,cup;
            internal Transform[] brows=new Transform[2],eyes=new Transform[2],legs=new Transform[2];
        }
        readonly System.Collections.Generic.List<Object> owned=new();
        internal readonly Parent[] family=new Parent[2];

        Material Dye(Color color)
        {
            var m=FarmWorld.Mat(color);owned.Add(m);return m;
        }
        static Transform Joint(Transform p,string name,Vector3 pos)
        {
            var part=new GameObject(name).transform;
            part.SetParent(p,false);part.localPosition=pos;return part;
        }
        internal void Cast()
        {
            var dark=Dye(new(.047f,.021f,.023f));
            var cream=Dye(new(.98f,.84f,.58f));
            var shadow=new Material(Resources.Load<Shader>("PaletteParticles")){
                mainTexture=ProceduralArt.SoftParticleTexture,color=new Color(.058f,.021f,.014f,.8f),renderQueue=2987
            };
            owned.Add(shadow);
            var denim=Cloth(new(.104f,.213f,.318f));
            var leather=Dye(new(.31f,.122f,.051f));
            var brass=Dye(new(.87f,.51f,.19f));
            for(int i=0;i<2;i++)
            {
                bool mom=i==0;
                var skin=Dye(mom?new(.82f,.456f,.28f):new Color(.63f,.32f,.172f));
                var hair=Dye(mom?new(.25f,.081f,.047f):new Color(.31f,.245f,.197f));
                var coat=Cloth(mom?new(.68f,.133f,.089f):new Color(.051f,.345f,.302f),!mom);
                var welt=Cloth(mom?new(.348f,.038f,.054f):new Color(.024f,.117f,.14f));
                var trim=Cloth(mom?new(.93f,.55f,.248f):new Color(.89f,.746f,.503f));
                var strand=Dye(mom?new(.31f,.102f,.052f):new Color(.407f,.331f,.263f));
                var actor=family[i]=new Parent();
                var body=actor.body=Joint(transform,mom?"Mom":"Dad",default);
                body.localScale=Vector3.one*(mom?.947f:1.04f);
                Transform Round(Transform root,Vector3 p,Vector3 size,Material m)=>PrimitivePart(root,PrimitiveType.Sphere,"Detail",p,size,m);
                Tailor(body,mom,coat,welt,brass,cream,trim);
                var head=actor.head=Joint(body,"Head",new(0,1.62f,.015f));
                Round(head,default,new(.497f,.554f,.454f),skin);
                Round(head,new(0,.144f,-.061f),new(.521f,.369f,.47f),hair);
                Locks(head,mom,hair,strand,brass);
                Round(head,new(0,-.037f,.223f),new(.091f,.077f,.079f),skin);
                actor.mouth=Round(head,new(0,-.139f,.195f),new(.091f,.022f,.018f),dark);
                for(int k=0;k<2;k++)
                {
                    int s=k*2-1;
                    var hip=actor.legs[k]=Joint(body,"Hip",new(.139f*s,.811f,0));
                    Trousers(hip,s,denim,trim,dark,leather);
                    PrimitivePart(body,PrimitiveType.Quad,"Boot shadow",new(.14f*s,.008f,.038f),new(.64f,.82f,1),shadow).localRotation=Quaternion.Euler(90,0,0);
                    Round(head,new(s*.238f,-.018f,0),new(.084f,.135f,.085f),skin);
                    Round(head,new(.188f*s,.134f,.037f),new(.138f,.217f,.252f),hair);
                    Round(head,new(s*.096f,.022f,.202f),new(.092f,.102f,.043f),cream);
                    actor.eyes[k]=Round(head,new(s*.091f,.025f,.226f),new(.054f,.078f,.028f),dark);
                    Round(head,new(s*.091f-.011f,.047f,.24f),Vector3.one*.017f,cream);
                    actor.brows[k]=Round(head,new(s*.099f,.095f,.203f),new(.117f,.027f,.028f),hair);
                    if(mom)
                    {
                        var rim=new FarmCraft();
                        rim.Tube(32,t=>new(.073f*Cos(PI*2*t),.064f*Sin(PI*2*t),0),.008f,Vector3.forward);
                        var frame=rim.Bake("Reading glasses");owned.Add(frame);
                        FarmCraft.Mount(head,frame,dark,new(.098f*s,.022f,.247f));
                        Round(head,new(.244f*s,-.082f,.032f),Vector3.one*.051f,brass);
                    }
                    else Round(head,new(s*.056f,-.088f,.22f),new(.137f,.058f,.044f),hair).localRotation=Quaternion.Euler(0,0,-s*17);
                    var shoulder=Joint(body,"Shoulder",new(s*.292f,1.27f,0));
                    Sleeve(shoulder,s,s==(mom?-1:1),coat,welt,trim,skin);
                    if(s==(mom?-1:1))actor.gesture=shoulder;
                    else actor.arm=shoulder;
                }
                if(mom)RoundedPart(head,"Bridge",new(0,.025f,.247f),new(.051f,.014f,.013f),dark);
                var cup=actor.cup=Joint(actor.arm,"Coffee",new(0,-.39f,.399f));
                var porcelain=ProceduralArt.BuildLatheMesh("Glazed mug",new Vector2[]{
                    new(0,-.11f),new(.078f,-.105f),new(.096f,-.074f),new(.115f,.095f),new(.11f,.112f),new(.097f,.111f),new(.091f,.058f)},32);
                owned.Add(porcelain);FarmCraft.Mount(cup,porcelain,cream,default);
                Round(cup,new(0,.081f,0),new(.197f,.017f,.197f),dark);
                var arc=new FarmCraft();
                arc.Tube(22,t=>new((mom?1:-1)*(.096f+.081f*Sin(PI*t)),.078f*Cos(PI*t),0),.018f,Vector3.forward);
                var handle=arc.Bake("Mug handle");owned.Add(handle);FarmCraft.Mount(cup,handle,cream,default);
                var stripe=Cut(cup,welt);
                foreach(float level in new[]{.071f,.085f})
                    stripe.Tube(48,t=>new Vector3(.115f*Sin(t*PI*2),level,.115f*Cos(t*PI*2)),.004f,Vector3.up);
                // Wrap each monogram around the taper. Local +X reads left from the front.
                Vector3 Glaze(float x,float y)
                {
                    float r=.107f+y*.112f;
                    return new(-r*Sin(x/.107f),y,r*Cos(x/.107f));
                }
                void Ink(float x,float y,float u,float v)=>stripe.Tube(8,t=>Glaze(Lerp(x,u,t),Lerp(y,v,t)),.009f,Vector3.forward);
                Ink(-.037f,-.05f,-.037f,.043f);
                if(mom)
                {
                    Ink(-.037f,.043f,0,-.011f);
                    Ink(0,-.011f,.037f,.043f);
                    Ink(.037f,.043f,.037f,-.05f);
                }
                else
                {
                    for(int sign=-1;sign<=1;sign+=2)
                        Ink(-.037f,-.0035f+sign*.0465f,-.006f,-.0035f+sign*.0465f);
                    stripe.Tube(24,t=>Glaze(-.006f+.047f*Sin(PI*t),-.0035f+.0465f*Cos(PI*t)),.009f,Vector3.forward);
                }
            }
            Sew();
        }
        internal void Perform(float t,bool pass)
        {
            float Bend(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float walk=1-Bend(0,1.55f),react=Bend(1.7f,2.43f)*(1-Bend(5.65f,6.29f));
            for(int i=0;i<2;i++)
            {
                var a=family[i];int s=i*2-1;
                float stride=Sin(t*10+i*PI)*walk;
                float talk=i==0?Bend(1.2f,1.59f)*(1-Bend(3.28f,3.5f)):Bend(3.6f,3.89f)*(1-Bend(5.93f,6.3f));
                a.body.localPosition=new(s*.605f,.043f*Abs(stride),-1.37f*walk-(pass?0:.27f)*s*react);
                a.body.localRotation=Quaternion.Euler(pass?0:7*react,-s*(12+27*Bend(.42f,1.08f)*(1-Bend(1.6f,2.15f))),0);
                a.head.localRotation=Quaternion.Euler(6*walk+(pass?5*Sin(t*6):-8)*react,pass?0:12*Sin(t*7)*react,pass?-6*s*react:0);
                for(int k=0;k<2;k++)
                {
                    a.legs[k].localRotation=Quaternion.Euler((k==0?1:-1)*32*stride,0,0);
                    a.brows[k].localRotation=Quaternion.Euler(0,0,(2*k-1)*(pass?-10:26)*react);
                    a.eyes[k].localScale=new(.054f,.077f*(1-.88f*Pow(Max(0,Cos(t*3+i)),45)),.028f);
                }
                float sip=pass && i==0?Bend(3.51f,4.35f)*(1-Bend(4.9f,5.51f)):0;
                a.head.localRotation=Quaternion.Slerp(a.head.localRotation,Quaternion.Euler(2,0,0),sip);
                a.head.localPosition=new(0,1.62f,.015f+.06f*sip);
                a.arm.localRotation=Quaternion.Euler(-24-36*sip,s*(6+40*sip),0);
                a.cup.localRotation=Quaternion.Euler(24+9*sip,0,0);
                a.gesture.localRotation=pass
                    ?Quaternion.Euler(-13-49*react,0,s*(7+react*(109+19*Sin(t*8+i))))
                    :Quaternion.Euler(-10-react*(62+8*Sin(t*7)),s*23,s*16);
                a.mouth.localScale=new(pass?.125f:.081f,.021f+talk*.049f*Abs(Sin(t*13)),.018f);
            }
        }
        void OnDestroy(){foreach(var item in owned)Destroy(item);}
    }
}
