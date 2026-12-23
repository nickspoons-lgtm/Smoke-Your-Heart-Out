using UnityEngine;
using UnityEngine.UI;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        static readonly Vector3 NoticeSite=new(-34.19f,1.61f,-15.07f);
        static readonly string[] Rules={
            "Thou who is clowned, sparks the mound. | Litalations 3.7:4",
            "If thou end the bowl, they shall cleanse the bowl. | The book of cleansing and clearing 4.2:7",
            "Thou who forgets to clear it, will rightfully hear it. | Book of bong etiquette 7:46:2",
            "If bong has ice, less water will suffice. | Book of bong etiquette. 8.1:9",
            "If thou want buzz, chops the cuz. | Nicalations 5.4:7",
            "If thou share the tree, I am in debt to thee. Book of etiquette. | 3.8:6",
            "Thou who creates floor weed does the hair removal deed. | Book of etiquette. 3.7:5",
            "For the sesh to be the best, send the link to the rest. | Book of sights and sounds 5.8:3",
            "If the cheefas split the pack, the rest is divided back. | Book of etiquette. 3.8:6",
            "When its warm, preferably we smoke outside the dorm. | Smokalations 2.9.7"
        };
        GameObject reading;
        public bool FacingScroll(Transform eye)
        {
            var delta=NoticeSite-eye.position;
            return delta.z<0 && delta.sqrMagnitude<6.25f && Vector3.Dot(eye.forward,delta.normalized)>.89f;
        }
        void Typeset(RectTransform page)
        {
            page.sizeDelta=new(790,1020);
            var paper=page.gameObject.AddComponent<RawImage>();
            paper.texture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            paper.color=new Color(1,.9f,.69f);
            var ink=new Color(.185f,.077f,.042f);
            var red=new Color(.52f,.129f,.057f);
            var serif=Resources.Load<Font>("Fonts/Alegreya-Italic");
            var display=Resources.Load<Font>("Fonts/Rye-Regular");
            void Line(float x,float y,float w,float h,string value,int size,Font face,Color color,TextAnchor align)
            {
                var line=CreateText("Letterpress",page,value,size,color,align,FontStyle.Normal,new(x,1-y-h),new(x+w,1-y));
                line.font=face;
                line.resizeTextForBestFit=true;
                line.resizeTextMinSize=17;line.resizeTextMaxSize=size;
            }
            Line(.035f,.014f,.93f,.077f,"10 cheefa commandments",42,display,red,TextAnchor.MiddleCenter);
            for(int i=0;i<10;i++)
            {
                float top=.098f+.0878f*i;
                Line(.035f,top,.076f,.085f,(i+1)+".",28,display,red,TextAnchor.MiddleRight);
                Line(.129f,top,.825f,.085f,Rules[i],29,serif,ink,TextAnchor.MiddleLeft);
            }
            foreach(float y in new[]{.018f,.907f,.983f})
                CreateImage("Rule",page,red,new(.039f,y),new(.961f,y+.002f),default,default);
            foreach(float x in new[]{.026f,.971f})
                CreateImage("Margin",page,red,new(x,.018f),new(x+.003f,.985f),default,default);
        }
        internal void HangScroll(Transform parent,Material cedar,Material brass)
        {
            var frame=new GameObject("Farmhouse rules").transform;
            frame.SetParent(parent,false);
            frame.position=NoticeSite;
            var support=frame.gameObject.AddComponent<BoxCollider>();
            support.center=new(0,-.34f,-.08f);
            support.size=new(1.43f,2.53f,.19f);
            RoundedPart(frame,"Cedar back",new(0,0,-.088f),new(1.4f,1.848f,.12f),cedar);
            for(int s=-1;s<=1;s+=2)
            {
                RoundedPart(frame,"Foot",new(s*.541f,-1.54f,-.08f),new(.29f,.145f,.46f),cedar);
                RoundedPart(frame,"Post",new(s*.541f,-1.11f,-.098f),new(.132f,.86f,.143f),cedar);
                RoundedPart(frame,"Band",new(s*.541f,-1.35f,-.098f),new(.156f,.085f,.164f),brass);
                RoundedPart(frame,"Stile",new(s*.681f,0,0),new(.085f,1.89f,.13f),cedar);
                RoundedPart(frame,"Inlay",new(s*.668f,0,.069f),new(.014f,1.79f,.013f),brass);
                var rod=PrimitivePart(frame,PrimitiveType.Cylinder,"Spindle",new(0,s*.86f,.036f),new(.121f,.76f,.121f),cedar);
                rod.localRotation=Quaternion.Euler(0,0,90);
                foreach(float x in new[]{-.767f,.767f})
                    PrimitivePart(frame,PrimitiveType.Sphere,"Finial",new(x,s*.86f,.035f),new(.15f,.163f,.163f),brass);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var shaft=PrimitivePart(frame,PrimitiveType.Cylinder,"Rolled edge",new(0,.838f*s,.036f),new(.138f,.642f,.138f),cedar);
                shaft.localRotation=Quaternion.Euler(0,0,90);
                foreach(float x in new[]{-.626f,.626f,-.709f,.709f})
                {
                    var ferrule=PrimitivePart(frame,PrimitiveType.Cylinder,"Ferrule",new(x,.851f*s,.036f),new(.15f,.019f,.15f),brass);
                    ferrule.localRotation=Quaternion.Euler(0,0,90);
                }
            }
            var board=new GameObject("Parchment",typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();
            board.SetParent(frame,false);
            board.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            board.localScale=Vector3.one*.001647f;
            board.localRotation=Quaternion.Euler(0,180,0);
            Typeset(board);
        }
        public void ReadScroll(GameManager g)
        {
            if(!reading)
            {
                reading=CreatePanel("Read scroll",_canvas.transform,new Color(.05f,.021f,.015f,.84f),Vector2.zero,Vector2.one,default,default);
                var sheet=new GameObject("Typeset rules",typeof(RectTransform)).GetComponent<RectTransform>();
                sheet.SetParent(reading.transform,false);
                Typeset(sheet);
                CreateText("Close",reading.transform,"Esc   Close",25,Palette.Cream,TextAnchor.MiddleCenter,FontStyle.Normal,new(.29f,0),new(.71f,.054f));
            }
            var bounds=((RectTransform)_canvas.transform).rect;
            reading.transform.Find("Typeset rules").localScale=Vector3.one*Mathf.Min(bounds.width/858,bounds.height/1160);
            reading.SetActive(true);
            g.SetPaused(true);
        }
    }
}

