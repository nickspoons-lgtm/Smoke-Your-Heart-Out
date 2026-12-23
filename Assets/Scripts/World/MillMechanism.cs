using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Transform returns;

        void BuildReturns(Material iron)
        {
            returns=Group(inlinePress,"Return springs");
            returns.localPosition=new(0,1.946f,.214f);
            var coils=new FarmCraft();
            foreach(float x in new[]{-.322f,.322f})
            {
                // A continuous helix around each existing guide rod.
                coils.Tube(224,t=>{
                    float angle=t*Mathf.PI*20;
                    return new(x+.042f*Mathf.Cos(angle),-.517f*t,.042f*Mathf.Sin(angle));
                },.0092f,Vector3.up,10);
                PrimitivePart(platen,PrimitiveType.Cylinder,"Spring seat",new(x,.101f,.214f),
                    new(.116f,.012f,.116f),iron);
                PrimitivePart(platen,PrimitiveType.Cylinder,"Bronze washer",new(x,.114f,.214f),
                    new(.108f,.004f,.108f),copper);
            }
            FarmCraft.Mount(returns,Remember(coils.Bake("Coiled bronze")),copper,default);
            // Concentric grooves and machined edges catch the light on the rising ram.
            var rings=new FarmCraft();
            for(int j=0;j<5;j++)
                rings.Tube(48,u=>new(.216f*Mathf.Cos(6.283185f*u),.209f+j*.033f,
                    .216f*Mathf.Sin(6.283185f*u)),.006f,Vector3.up,8);
            FarmCraft.Mount(platen,Remember(rings.Bake("Piston lands")),copper,default);
        }

        void SetPressure(float stroke,float pressure,float t)
        {
            returns.localScale=new(1,(.138f+.36f*stroke)/.517f,1);
            float pulse=pressure*(1.25f*Mathf.Sin(87*t)+.7f*Mathf.Sin(46*t));
            // Viewed from +Z the high end is on the right (-X).
            needle.localRotation=Quaternion.Euler(0,0,-125+236*pressure+pulse);
        }

        void BuildDial(Transform body,Material iron,Material ivory,Material brass)
        {
            Vector3 origin=new(-.697f,1.692f,.75f);
            var ink=Keep(FarmWorld.Mat(new Color(.055f,.08f,.098f),.16f));
            var warning=Keep(FarmWorld.Mat(new Color(.83f,.105f,.043f),.32f));
            var safe=Keep(FarmWorld.Mat(new Color(.025f,.39f,.31f),.22f));
            void Turn(string name,Vector2[] profile,Material material)
            {
                var mesh=Remember(ProceduralArt.BuildLatheMesh(name,profile,80));
                FarmCraft.Mount(body,mesh,material,origin).localRotation=Quaternion.Euler(90,0,0);
            }
            Turn("Spun rim",new Vector2[]{new(.15f,-.032f),new(.174f,-.014f),new(.177f,.035f),
                new(.173f,.052f),new(.162f,.063f),new(.152f,.064f),new(.149f,.055f),new(.149f,.035f)},copper);
            Turn("Dial seal",new Vector2[]{new(.151f,.057f),new(.142f,.057f),new(.14f,.042f)},iron);
            Turn("Porcelain",new Vector2[]{new(.15f,.034f),new(.143f,.041f),new(0,.041f)},ivory);
            Turn("Crystal",new Vector2[]{new(.147f,.06f),new(.138f,.066f),new(.11f,.074f),
                new(.062f,.082f),new(0,.085f)},jarGlass);
            Vector3 Point(float degrees,float r,float depth)
                =>Quaternion.Euler(0,0,degrees)*Vector3.up*r+Vector3.forward*depth;
            void Arc(float begin,float end,Material mat)
            {
                var band=new FarmCraft();
                band.Skin(60,1,(u,v)=>Point(Mathf.Lerp(begin,end,u),.132f-.01f*v,.042f));
                FarmCraft.Mount(body,Remember(band.Bake("Pressure band")),mat,origin);
            }
            Arc(-125,-47,ink);
            Arc(-45,71,safe);
            Arc(73,125,warning);
            var marks=new FarmCraft();
            for(int j=0;j<=50;j++)
            {
                float a=-125+5*j;
                bool major=j%5==0;
                marks.Skin(1,1,(u,v)=>Point(a+(u-.5f)*(major?3.5f:1.45f),
                    .119f-v*(major?.033f:.014f),.043f));
            }
            FarmCraft.Mount(body,Remember(marks.Bake("Graduations")),ink,origin);
            var print=new Color(.085f,.054f,.035f);
            for(int j=0;j<=5;j++)
            {
                string value=(2*j).ToString();
                Letter(inlinePress,value,origin+Point(-125+50*j,.068f,.044f),
                    .014f*value.Length,print).transform.localRotation=Quaternion.Euler(0,180,0);
            }
            Letter(inlinePress,"LOAD",origin+new Vector3(0,-.069f,.044f),.065f,print)
                .transform.localRotation=Quaternion.Euler(0,180,0);
            needle=Group(inlinePress,"Pressure");
            needle.localPosition=origin+Vector3.forward*.049f;
            var pointer=new FarmCraft();
            pointer.Skin(1,1,(u,v)=>new((u-.5f)*Mathf.Lerp(.022f,.003f,v),-.034f+.159f*v,0));
            FarmCraft.Mount(needle,Remember(pointer.Bake("Vermilion hand")),warning,default);
            Turn("Spindle",new Vector2[]{new(.022f,.05f),new(.021f,.059f),new(.017f,.062f),new(0,.062f)},ink);
            Turn("Pin",new Vector2[]{new(.012f,.062f),new(.009f,.065f),new(0,.065f)},brass);
        }
    }
}
