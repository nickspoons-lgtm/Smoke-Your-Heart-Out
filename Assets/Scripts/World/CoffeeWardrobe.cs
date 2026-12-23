using UnityEngine;
using static UnityEngine.Mathf;
using System.Collections.Generic;

namespace SmokeYourHeartOut
{
    internal sealed partial class CoffeeActors
    {
        Material Cloth(Color tint, bool checkedWeave=false)
        {
            var m=new Material(Resources.Load<Shader>("OrchardWorkwear")){
                color=tint,mainTexture=Resources.Load<Texture2D>("Textures/Generated/WorkDenim")};
            m.SetFloat("_Plaid",checkedWeave?1:0);
            owned.Add(m);
            return m;
        }

        readonly Dictionary<(Transform,Material),FarmCraft> patterns=new();
        FarmCraft Cut(Transform bone,Material fabric)
        {
            if(!patterns.TryGetValue((bone,fabric),out var piece))
                patterns[(bone,fabric)]=piece=new FarmCraft();
            return piece;
        }
        void Sew()
        {
            foreach(var pair in patterns)
            {
                var mesh=pair.Value.Bake("Coffee visit • "+pair.Key.Item1.name);
                owned.Add(mesh);
                FarmCraft.Mount(pair.Key.Item1,mesh,pair.Key.Item2,default);
            }
            patterns.Clear();
        }

        // Cross sections use height, half-width, depth and forward offset.
        static void Fit(FarmCraft part,params Vector4[] rings)
        {
            part.Skin(32,rings.Length-1,(u,v)=>{
                var r=rings[RoundToInt(v*(rings.Length-1))];
                float a=u*2*PI;
                return new Vector3(r.y*Sin(a),r.x,r.w-r.z*Cos(a));
            },true);
        }

        static void Pad(FarmCraft part,Vector3 p,Vector3 r,float roll=0)
        {
            var q=Quaternion.Euler(0,0,roll);
            part.Skin(16,10,(u,v)=>{
                float a=u*PI*2,b=(v-.5f)*PI;
                return p+q*new Vector3(Sin(a)*Cos(b)*r.x,Sin(b)*r.y,-Cos(a)*Cos(b)*r.z);
            },true);
        }

        void Tailor(Transform body,bool mom,Material coat,Material welt,Material brass,Material cream,Material trim)
        {
            float waist=mom?.242f:.298f;
            var cloth=Cut(body,coat);
            Fit(cloth,new(.753f,0,0,0),new(.764f,.29f,.199f,.005f),new(.787f,.311f,.22f,.007f),
                new(.818f,.31f,.222f,.007f),new(.862f,.3f,.214f,.008f),new(.994f,waist,.2f,.009f),
                new(1.035f,waist+.014f,.203f,.008f),new(1.062f,waist,.201f,.008f),
                new(1.214f,.294f,.209f,.001f),new(1.289f,.317f,.189f,0),new(1.335f,.282f,.172f,0),
                new(1.388f,.177f,.137f,0),new(1.398f,0,0,0));
            var hem=Cut(body,welt);
            Fit(hem,new(.766f,.296f,.21f,.005f),new(.783f,.314f,.227f,.007f),new(.817f,.316f,.228f,.007f),
                new(.823f,.304f,.215f,.007f));
            hem.Tube(18,t=>new Vector3(0,.79f+t*.55f,.222f-.013f*Sin(t*PI)-.036f*Pow(t,6)),.025f,Vector3.forward);
            for(int k=0;k<4;k++)
            {
                float y=.872f+k*.108f;
                Pad(Cut(body,brass),new(0,y,.24f),new(.018f,.018f,.009f));
                Pad(hem,new(0,y,.25f),new(.006f,.006f,.002f));
            }
            var collar=Cut(body,trim);
            Fit(collar,new(1.318f,.156f,.168f,0),new(1.35f,.205f,.202f,.012f),new(1.392f,.195f,.195f,0),
                new(1.42f,.151f,.165f,0),new(1.426f,.09f,.12f,0));
            for(int s=-1;s<=1;s+=2)
            {
                int side=s;
                collar.Tube(20,t=>new Vector3(side*(.016f+.183f*t),1.267f+.12f*t+.015f*Sin(t*PI),.196f-.097f*t*t),.039f,Vector3.forward);
                // Flat curved patch pockets sit against the outside of the coat.
                Vector3 Pocket(float u,float v){
                    float x=.088f+.143f*u;
                    float w=Lerp(.304f,waist,SmoothStep(0,1,v));
                    return new(side*x,.84f+.147f*v+.037f*u+.018f*Pow(u*2-1,4),.038f+.219f*Sqrt(1-x*x/(w*w)));
                }
                hem.Skin(12,6,Pocket,side<0);
                Cut(body,trim).Tube(14,t=>Pocket(t,1),.012f,Vector3.forward);
                for(int j=0;j<8;j++)
                {
                    float at=j/8f;
                    Cut(body,cream).Tube(2,t=>Pocket(at+.07f*t,.88f)+Vector3.forward*.005f,.002f,Vector3.forward,5);
                }
            }
            if(mom)
            {
                for(int j=0;j<7;j++){
                    float a=j*PI*2/7;
                    Pad(Cut(body,cream),new(.142f+.026f*Cos(a),1.192f+.026f*Sin(a),.201f),new(.011f,.016f,.008f),a*Rad2Deg-90);
                }
                Pad(Cut(body,brass),new(.142f,1.192f,.21f),Vector3.one*.015f);
            }
        }

        void Trousers(Transform hip,int side,Material denim,Material trim,Material sole,Material leather)
        {
            Fit(Cut(hip,denim),new(-.665f,.083f,.09f,0),new(-.611f,.11f,.118f,0),
                new(-.586f,.118f,.125f,0),new(-.566f,.108f,.114f,0),new(-.427f,.101f,.104f,0),
                new(-.387f,.105f,.123f,.009f),new(-.363f,.098f,.113f,.01f),new(-.324f,.111f,.117f,.009f),
                new(-.12f,.126f,.144f,0),new(.046f,.129f,.147f,0),new(.065f,0,0,0));
            var shoe=Cut(hip,leather);
            Fit(shoe,new(-.782f,.117f,.19f,.061f),new(-.753f,.12f,.197f,.065f),new(-.715f,.113f,.191f,.06f),
                new(-.687f,.109f,.15f,.028f),new(-.644f,.112f,.127f,0),new(-.61f,.119f,.13f,0),
                new(-.591f,.112f,.123f,0));
            Fit(Cut(hip,sole),new(-.81f,0,0,.062f),new(-.808f,.118f,.194f,.064f),
                new(-.779f,.125f,.204f,.065f),new(-.771f,.115f,.187f,.065f));
            for(int k=0;k<3;k++){
                float y=-.683f+.021f*k;
                Cut(hip,trim).Tube(9,u=>new Vector3(.112f*(u-.5f),y,.181f-.02f*k-.094f*Pow(u-.5f,2)),.005f,Vector3.up);
            }
            Cut(hip,trim).Tube(14,t=>new Vector3(side*(.103f+.02f*t),-.57f+.53f*t,.041f),.003f,Vector3.forward);
        }

        void Sleeve(Transform shoulder,int side,bool free,Material coat,Material welt,Material trim,Material skin)
        {
            Fit(Cut(shoulder,coat),new(-.373f,.057f,.078f,.03f),new(-.334f,.104f,.122f,.019f),
                new(-.289f,.115f,.116f,.009f),new(-.238f,.096f,.104f,0),new(-.213f,.105f,.11f,0),
                new(-.116f,.107f,.108f,0),new(-.026f,.112f,.112f,0),new(.04f,.083f,.091f,0),new(.074f,0,0,0));
            var sleeve=Joint(shoulder,"Rolled cuff",new(0,-.303f,.027f));
            sleeve.localRotation=Quaternion.Euler(-61,0,0);
            Fit(Cut(sleeve,coat),new(-.207f,.078f,.086f,0),new(-.17f,.091f,.089f,0),
                new(-.125f,.102f,.104f,0),new(-.089f,.105f,.107f,0),new(-.035f,.11f,.111f,0),
                new(.035f,.097f,.107f,0),new(.081f,0,0,0));
            Fit(Cut(sleeve,welt),new(-.226f,.074f,.081f,0),new(-.221f,.093f,.098f,0),
                new(-.159f,.104f,.107f,0),new(-.148f,.094f,.096f,0));
            Fit(Cut(sleeve,trim),new(-.181f,.102f,.107f,0),new(-.17f,.105f,.108f,0));
            var hand=Cut(shoulder,skin);
            Pad(hand,new(0,-.435f,.265f),new(.081f,.082f,.081f));
            for(int k=0;k<4;k++){
                float x=(k-1.5f)*.034f;
                if(free)
                    Pad(hand,new(x,-.48f,.322f-.013f*Abs(k-1)),new(.021f,.044f,.061f),x*135);
                else
                    Pad(hand,new(x,-.464f,.325f),new(.021f,.036f,.074f),x*56);
            }
            Pad(hand,new(-.06f*side,-.393f,.302f),new(.034f,.044f,.062f),side*28);
        }

        void Locks(Transform head,bool mom,Material hair,Material strand,Material brass)
        {
            for(int i=-3;i<=3;i++){
                float q=i/3f;
                float arc=Sqrt(1-.68f*q*q);
                Pad(Cut(head,hair),new(q*.179f,.209f-.031f*Abs(q),.128f*arc),
                    new(.071f,.073f+.023f*arc,.061f),mom?32*q:-34);
                for(int j=0;j<2;j++)
                {
                    float x=q*.18f+j*.011f;
                    Cut(head,strand).Tube(12,t=>new Vector3(x+.014f*Sin(t*PI)+.022f*(t-.5f)*(mom?-q:1),.165f+.105f*t-.023f*Abs(q),
                        .121f*arc+.069f*Sin(PI*(.23f+t*.72f))),.003f,Vector3.right,6);
                }
            }
            if(mom){
                for(int i=0;i<7;i++){
                    float a=i*2*PI/7;
                    Pad(Cut(head,hair),new(.09f*Cos(a),.315f+.07f*Sin(a),-.146f),new(.071f,.082f,.118f),a*Rad2Deg);
                }
                Cut(head,brass).Tube(12,t=>new Vector3(-.168f+.342f*t,.32f+.073f*t,-.131f),.008f,Vector3.forward);
            }
            else for(int side=-1;side<=1;side+=2){
                int s=side;
                for(int k=0;k<6;k++){
                    float y=-.072f-k*.0047f;
                    Cut(head,strand).Tube(12,t=>new Vector3(s*(.007f+t*.103f),y-.031f*t*t+.002f*Sin(6*t+k),.233f+.011f*Sin(t*PI)),.0024f,Vector3.up,6);
                }
            }
        }
    }
}
