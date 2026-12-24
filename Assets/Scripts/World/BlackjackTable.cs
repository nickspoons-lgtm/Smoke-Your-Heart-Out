using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class Farmhouse
    {
        internal Farmhand CardDealer { get; private set; }

        void BuildBlackjack()
        {
            var table=new GameObject("Blackjack | High Meadow").transform;
            table.SetParent(transform,false);
            table.localPosition=CardTable-Site;
            table.localRotation=Quaternion.Euler(0,90,0);
            var dealer=Farmhand.Create(table,false,true,dealer:true);
            CardDealer=dealer.GetComponent<Farmhand>();
            dealer.name="Blackjack dealer";
            dealer.localPosition=new(0,-.98f,-.921f);
            var body=dealer.gameObject.AddComponent<CapsuleCollider>();
            body.center=Vector3.up*.87f;body.height=1.74f;body.radius=.32f;
            dealer.gameObject.SetActive(true);

            Material Finish(Color color,float metal=0,string texture=null)
            {
                var mat=FarmWorld.Mat(color,metal,texture==null?null:Resources.Load<Texture2D>("Textures/Generated/"+texture),null,new(3,2));
                assets.Add(mat);
                return mat;
            }
            var felt=new Material(Resources.Load<Shader>("CasinoBaize")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/WorkDenim")
            };
            assets.Add(felt);
            var hide=Finish(new(.46f,.21f,.155f),.035f,"SaddleLeather");
            var wood=Finish(new(.74f,.39f,.18f),.085f,"CedarGrain");
            var gold=Finish(new(.96f,.63f,.19f),.57f);
            var black=Finish(new(.043f,.049f,.065f));
            var chalk=Finish(new(.99f,.89f,.62f));
            var red=Finish(new(.79f,.065f,.09f));
            var blue=Finish(new(.05f,.21f,.63f));
            var velvet=Finish(new(.49f,.104f,.116f),.035f,"WorkDenim");
            DressParlor(velvet,gold,wood);
            var chips=new[]{red,blue,black};
            BuildWagers(table,new[]{chalk,red,blue,Finish(new(.05f,.54f,.32f)),black,
                Finish(new(.53f,.16f,.64f)),gold,Finish(new(.95f,.36f,.08f)),Finish(new(.09f,.68f,.71f)),velvet},chalk,black,felt);
            const float back=-.54f;
            Vector3 Arc(float a,float r,float y)=>new(Mathf.Sin(a)*r,y,back+Mathf.Cos(a)*r);
            void Mount(FarmCraft art,string name,Material mat)
            {
                var mesh=art.Bake(name);
                assets.Add(mesh);
                FarmCraft.Mount(table,mesh,mat,default);
            }
            var cloth=new FarmCraft();
            cloth.Skin(80,12,(u,v)=>Arc((u-.5f)*Mathf.PI,1.53f*(1-v),0));
            Mount(cloth,"Half moon baize",felt);
            var skirt=new FarmCraft();
            skirt.Skin(80,1,(u,v)=>Arc((u-.5f)*Mathf.PI,1.587f,-.21f+.205f*v));
            skirt.Skin(80,1,(u,v)=>Arc((u-.5f)*Mathf.PI,1.587f*v,-.21f));
            Mount(skirt,"Curved apron",wood);
            var cushion=new FarmCraft();
            cushion.Tube(96,u=>Arc((u-.5f)*Mathf.PI,1.547f,.017f),.091f,Vector3.up,24);
            Mount(cushion,"Padded leather armrest",hide);
            RoundedPart(table,"Straight rail",new(0,-.079f,back),new(3.27f,.273f,.138f),wood);
            var brass=new FarmCraft();
            var lines=new FarmCraft();
            foreach(float y in new[]{-.173f,-.065f})
                brass.Tube(96,u=>Arc((u-.5f)*Mathf.PI,1.589f,y),.009f,Vector3.up);
            brass.Tube(96,u=>Arc((u-.5f)*Mathf.PI,1.49f,.089f),.004f,Vector3.up);
            foreach(float radius in new[]{.855f,.971f,1.004f})
                lines.Skin(72,1,(u,v)=>Arc((u-.5f)*2.36f,radius-.009f*v,.002f));
            for(int j=-2;j<=2;j++)
            {
                float a=j*.475f;
                Vector3 seat=Arc(a,1.235f,.003f);
                lines.Tube(40,u=>seat+new Vector3(Mathf.Sin(u*6.283185f),0,Mathf.Cos(u*6.283185f))*.121f,.006f,Vector3.up);
                brass.Tube(40,u=>seat+new Vector3(Mathf.Sin(u*6.283185f),0,Mathf.Cos(u*6.283185f))*.142f,.004f,Vector3.up);
            }
            for(int j=-3;j<=3;j++)
            {
                float x=j*.441f;
                float z=back+Mathf.Sqrt(1.58f*1.58f-x*x);
                var hit=table.gameObject.AddComponent<BoxCollider>();
                hit.center=new(x,-.445f,(back+z)/2);
                hit.size=new(.46f,1.075f,z-back+.125f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 p=new(side*.88f,-.98f,-.067f);
                var leg=ProceduralArt.BuildLatheMesh("Turned walnut",new Vector2[]{
                    new(.25f,.085f),new(.25f,.16f),new(.204f,.187f),new(.185f,.23f),
                    new(.143f,.33f),new(.134f,.47f),new(.166f,.526f),new(.181f,.568f),
                    new(.154f,.603f),new(.175f,.679f),new(.26f,.727f),new(.26f,.78f)},36);
                assets.Add(leg);FarmCraft.Mount(table,leg,wood,p);
                RoundedPart(table,"Splayed foot",p+Vector3.up*.063f,new(.49f,.126f,.956f),wood);
                brass.Tube(40,u=>p+new Vector3(.18f*Mathf.Sin(6.283185f*u),.565f,.18f*Mathf.Cos(6.283185f*u)),.014f,Vector3.up);
            }
            Mount(brass,"Gold piping",gold);
            Mount(lines,"Screen printed layout",chalk);
            var font=Resources.Load<Font>("Fonts/Rye-Regular");
            var ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=font.material.mainTexture};
            assets.Add(ink);
            void Print(string words,float width,Vector3 pos,Color color)
            {
                var text=new GameObject(words).AddComponent<TextMesh>();
                text.transform.SetParent(table,false);text.transform.localPosition=pos;
                text.transform.localRotation=Quaternion.Euler(90,180,0);
                text.font=font;text.fontSize=96;text.anchor=TextAnchor.MiddleCenter;
                text.text=words;text.color=color;
                var render=text.GetComponent<MeshRenderer>();render.sharedMaterial=ink;
                text.characterSize=width/render.localBounds.size.x;
            }
            Print("BLACKJACK PAYS 3 TO 2",.903f,new(0,.005f,.136f),Palette.Cream);
            Print("DEALER STANDS ON 17",.584f,new(0,.005f,.211f),Palette.Cream);
            foreach(int side in new[]{-1,1})
                Print("HIGH MEADOW",.215f,new(side*.75f,.005f,.39f),new(1,.77f,.21f));
            RoundedPart(table,"Dealer bank",new(0,.022f,-.348f),new(.91f,.059f,.238f),black);
            var inlays=new FarmCraft();
            var colors=new[]{new FarmCraft(),new FarmCraft(),new FarmCraft()};
            for(int j=0;j<12;j++)
            {
                Vector3 p=new((j-5.5f)*.071f,.068f,-.35f);
                for(int k=0;k<11-j%4;k++)
                {
                    Vector3 chip=p+Vector3.forward*(k*.016f-.081f);
                    var art=colors[j/2%3];
                    art.Tube(1,v=>chip+Vector3.forward*(v-.5f)*.015f,.033f,Vector3.up,20);
                    art.Skin(20,1,(u,v)=>chip+new Vector3(Mathf.Cos(u*6.283185f)*.033f*(1-v),Mathf.Sin(u*6.283185f)*.033f*(1-v),.0075f));
                    for(int mark=0;mark<3;mark++)
                        inlays.Skin(3,1,(u,v)=>{
                            float a=mark*1.257f+.22f+.39f*u+.05f*k;
                            return chip+new Vector3(.0334f*Mathf.Cos(a),.0334f*Mathf.Sin(a),.013f*(v-.5f));
                        });
                }
            }
            for(int j=0;j<3;j++)Mount(colors[j],"Chip rack",chips[j]);
            Mount(inlays,"Ivory edge spots",chalk);
            var shoe=new GameObject("Six deck shoe").transform;
            shoe.SetParent(table,false);shoe.localPosition=new(-.797f,.016f,-.27f);
            shoe.localRotation=Quaternion.Euler(0,24,0);
            RoundedPart(shoe,"Tray",default,new(.227f,.033f,.357f),black);
            RoundedPart(shoe,"Cards",new(0,.069f,0),new(.171f,.123f,.306f),chalk);
            foreach(int side in new[]{-1,1})
            {
                float x=.1f*side;
                RoundedPart(shoe,"Side",new(x,.084f,0),new(.024f,.181f,.35f),black);
                RoundedPart(shoe,"Shoe piping",new(x,.173f,0),new(.016f,.004f,.337f),gold);
                RoundedPart(shoe,"Lip",new(x*.75f,.102f,.163f),new(.046f,.145f,.019f),wood);
                RoundedPart(shoe,"Guide",new(x*.75f,.102f,.175f),new(.006f,.136f,.004f),gold);
            }
            RoundedPart(shoe,"Cover",new(0,.155f,-.059f),new(.222f,.038f,.242f),black);
            RoundedPart(shoe,"Inlay",new(0,.175f,-.06f),new(.067f,.005f,.067f),gold).localRotation=Quaternion.Euler(0,45,0);
            RoundedPart(shoe,"Inlay",new(0,.178f,-.06f),new(.044f,.005f,.044f),velvet).localRotation=Quaternion.Euler(0,45,0);
            var tray=new GameObject("Discard well").transform;
            tray.SetParent(table,false);tray.localPosition=new(.76f,.02f,-.272f);
            tray.localRotation=Quaternion.Euler(0,-17,0);
            RoundedPart(tray,"Discard tray",default,new(.219f,.038f,.288f),wood);
            RoundedPart(tray,"Played cards",new(0,.045f,0),new(.167f,.067f,.23f),chalk);
            RoundedPart(tray,"Card back",new(0,.079f,0),new(.15f,.004f,.213f),velvet);
            foreach(int side in new[]{-1,1})
            {
                RoundedPart(tray,"Rail",new(side*.099f,.056f,0),new(.021f,.097f,.282f),wood);
                RoundedPart(tray,"Cap",new(side*.099f,.106f,0),new(.02f,.008f,.281f),gold);
            }
            var etching=new FarmCraft();
            for(int i=0;i<5;i++)
            {
                float y=.019f+.012f*i;
                etching.Tube(1,u=>new Vector3(.166f*u-.083f,y,.116f),.00094f,Vector3.up);

            }
            var cuts=etching.Bake("Paper layers");assets.Add(cuts);
            FarmCraft.Mount(tray,cuts,wood,default);
            FarmCraft.Mount(shoe,cuts,wood,new(0,.034f,.038f));
            var foil=new FarmCraft();
            for(int i=0;i<3;i++)
                foil.Tube(4,u=>new Vector3(.061f*Mathf.Sin(6.283185f*u),.082f,.088f*Mathf.Cos(6.283185f*u))*(1-.24f*i)+Vector3.up*(.082f*.24f*i),.0021f,Vector3.up);
            var seal=foil.Bake("Foil diamonds");assets.Add(seal);
            FarmCraft.Mount(tray,seal,gold,default);
        }
    }
}
