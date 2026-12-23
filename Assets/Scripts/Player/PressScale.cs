using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    internal sealed partial class PressView
    {
        Transform pan,load,indicator,output;
        TextMesh weight;
        Material amber;
        float pressure,rate,settle;
        int shown=-1,capacity=-1,stock=-1;
        const float ScaleX=.71f;

        Mesh Turned(string name,params Vector2[] profile)
        {
            var mesh=ProceduralArt.BuildLatheMesh(name,profile,48);
            batches.Add(mesh);
            return mesh;
        }

        void OpenTin(Vector3 c,Material iron,Material ivory)
        {
            var cup=Turned("Spun tin",new(.085f,.031f),new(.086f,.074f),new(.083f,.08f),
                new(.078f,.08f),new(.076f,.074f),new(.076f,.054f),new(0,.054f));
            Cast(cup,iron,c,Vector3.one);
            Cast(disc,ivory,c+Vector3.up*.057f,new(.075f,.002f,.075f));
            amber=AmberFinish.Create(.18f);
            finishes.Add(amber);
            var surface=AmberFinish.Pool();
            batches.Add(surface);
            output=Piece(Root,"Open concentrate tin",surface,amber,c+Vector3.up*.066f,Vector3.one*.001f);
            output.gameObject.SetActive(false);
        }

        void BuildScale(Mesh box,Material iron,Material steel,Material ivory,Material red)
        {
            var paint=FarmWorld.Mat(new(.79f,.89f,.77f),.17f,
                Resources.Load<Texture2D>("Textures/Generated/SageEnamel"),null,new(.61f,.87f));
            paint.mainTextureOffset=new(.35f,.014f);
            finishes.Add(paint);
            Vector3 foot=new(ScaleX,-.241f,0);
            Cast(box,iron,foot+Vector3.up*.023f,new(.474f,.047f,.393f));
            Cast(box,paint,foot+Vector3.up*.065f,new(.458f,.061f,.382f));
            var body=Turned("Scale pedestal",new(.188f,.071f),new(.181f,.098f),
                new(.147f,.132f),new(.104f,.197f),new(.092f,.247f),new(0,.247f));
            Cast(body,paint,foot,Vector3.one);
            Cast(disc,steel,foot+Vector3.up*.265f,new(.064f,.088f,.064f));
            Vector3 dial=new(ScaleX,-.082f,-.155f);
            Cast(disc,iron,dial,new(.138f,.086f,.138f),90);
            Cast(collar,steel,dial+Vector3.back*.043f,new(.134f,.022f,.134f),90);
            Cast(disc,ivory,dial+Vector3.back*.047f,new(.12f,.014f,.12f),90);
            for(int i=0;i<=20;i++)
            {
                float a=112-i*11.2f;
                var q=Quaternion.Euler(0,0,a);
                Cast(box,i==20?red:iron,dial+q*Vector3.up*.097f+Vector3.back*.056f,
                    new(i%5==0?.009f:.004f,i%5==0?.031f:.014f,.003f),0,a);
            }
            indicator=Group(Root,"Scale needle",dial+Vector3.back*.06f);
            Piece(indicator,"Red pointer",box,red,Vector3.up*.036f,new(.009f,.113f,.004f));
            Cast(disc,iron,dial+Vector3.back*.067f,new(.013f,.013f,.013f),90);
            Cast(box,iron,dial+new Vector3(0,-.058f,-.057f),new(.163f,.052f,.007f));
            weight=Group(Root,"Batch weight",dial+new Vector3(0,-.058f,-.064f)).gameObject.AddComponent<TextMesh>();
            weight.font=Resources.Load<Font>("Fonts/Rye-Regular");
            weight.fontSize=76;
            weight.color=Palette.Cream;
            weight.anchor=TextAnchor.MiddleCenter;
            var type=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=weight.font.material.mainTexture};
            finishes.Add(type);
            weight.GetComponent<Renderer>().sharedMaterial=type;

            pan=Group(Root,"Spring pan",new(ScaleX,.062f,0));
            var tray=Turned("Rolled pan",new(0,-.012f),new(.125f,-.012f),new(.16f,.004f),
                new(.228f,.056f),new(.232f,.064f),new(.227f,.068f),new(.221f,.065f),
                new(.152f,.013f),new(.11f,0),new(0,0));
            Piece(pan,"Scale pan",tray,steel,default,new(1,1,.84f));
            var buds=new FlowerHeads();
            for(int j=0;j<8;j++)
            {
                float a=j*PI/4;
                buds.Add(new(.111f*Cos(a),.046f+.009f*Cos(3*a),.085f*Sin(a)),.063f);
            }
            buds.Add(new(-.048f,.081f,.02f),.084f);
            buds.Add(new(.042f,.089f,-.02f),.086f);
            var pile=buds.BakeOnTray(.002f);
            batches.Add(pile);
            var leaf=new Material(Resources.Load<Shader>("PressFlower")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/Calyx")};
            finishes.Add(leaf);
            load=Piece(pan,"Bud on scale",pile,leaf,default,Vector3.one);
            load.gameObject.SetActive(false);
        }

        // Cosmetic only. The game commits the actual inventory transaction at the start.
        internal void Weigh(int next,int limit,int total,int batch,float phase)
        {
            bool busy=phase>=0;
            int amount=busy?batch:next;
            bool changed=amount!=shown || limit!=capacity || stock!=total;
            if(!busy && !changed && settle<=0)return;
            if(changed)
            {
                if(!busy)settle=.72f;
                shown=amount;capacity=limit;stock=total;
                weight.text=limit==0?"—":amount.ToString("N0");
                weight.characterSize=.004f;
                var bounds=weight.GetComponent<Renderer>().localBounds.size;
                weight.characterSize*=Min(.134f/Max(.001f,bounds.x),.041f/Max(.001f,bounds.y));
            }
            float fraction=limit>0?Clamp01((float)amount/limit):0;
            float remaining=busy?1-SmoothStep(0,1,InverseLerp(.02f,.19f,phase)):1;
            float refill=busy?SmoothStep(0,1,InverseLerp(.81f,1,phase)):0;
            float fill=fraction*remaining+refill*next/Max(1,limit);
            pressure=SmoothDamp(pressure,fill,ref rate,.065f);
            indicator.localRotation=Quaternion.Euler(0,0,112-224*pressure);
            pan.localPosition=new(ScaleX,.062f-.036f*pressure,0);
            load.gameObject.SetActive(fill>.0001f);
            float size=(.39f+.61f*Sqrt(fill))*Clamp01(remaining+refill);
            load.localScale=new(size,size*(.68f+.32f*fill),size);
            float pour=busy?SmoothStep(0,1,InverseLerp(.68f,.96f,phase)):1;
            float resin=busy?Max(0,total-batch)+Min(total,batch)*pour:total;
            output.gameObject.SetActive(resin>0);
            float depth=Clamp01(Log(1+resin,2)/7);
            output.localScale=new(.137f,.013f+.03f*depth,.136f);
            output.localPosition=new(output.localPosition.x,.066f+(1.026f-Root.localPosition.y)/Root.localScale.y+.014f*depth,output.localPosition.z);
            amber.SetFloat("_Heat",busy?.18f+.72f*pour:.18f+.72f*Clamp01(settle/.72f));
            settle=busy?.72f:Max(0,settle-Time.deltaTime);
        }
    }
}
