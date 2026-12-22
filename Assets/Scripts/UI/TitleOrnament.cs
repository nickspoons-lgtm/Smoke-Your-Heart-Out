using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed class TitleOrnament : MaskableGraphic
    {
        bool button,secondary,mirror,sun;
        static readonly Color32 Ink=new(52,22,40,255);
        static readonly Color32 Gold=new(255,190,58,255);
        static readonly Color32 Light=new(255,240,170,255);

        public static void Sprig(Transform parent,bool right)
        {
            var go=new GameObject("Gilded sprig",typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(parent,false);
            var art=go.AddComponent<TitleOrnament>();
            art.mirror=right;
            art.raycastTarget=false;
            var r=art.rectTransform;
            float x=right?.679f:.072f;
            r.anchorMin=new(x,.329f);r.anchorMax=new(x+.249f,.525f);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        public static void Sunrise(Transform parent)
        {
            var go=new GameObject("Orchard sunrise",typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(parent,false);
            var art=go.AddComponent<TitleOrnament>();
            art.sun=true;
            art.raycastTarget=false;
            var r=art.rectTransform;
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
        }

        public static void Plate(Button control,bool dark)
        {
            var go=new GameObject("Enamel plate",typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(control.transform,false);
            go.transform.SetAsFirstSibling();
            var art=go.AddComponent<TitleOrnament>();
            art.button=true;
            art.secondary=dark;
            art.raycastTarget=false;
            var r=art.rectTransform;
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.offsetMin=r.offsetMax=Vector2.zero;
            control.image.color=Color.clear;
            control.targetGraphic=art;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r=rectTransform.rect;
            float w=r.width,h=r.height;
            void Vertex(float x,float y,Color32 tint)=>
                vh.AddVert(new Vector3(r.xMin+(mirror?w-x:x),r.yMin+y),tint,Vector2.zero);
            void Join(int k)
            {
                vh.AddTriangle(k-2,k-1,k);vh.AddTriangle(k,k-1,k+1);
            }
            void Diamond(float x,float y,float width,float height,Color32 tint)
            {
                int k=vh.currentVertCount;
                Vertex(x-width,y,tint);Vertex(x,y+height,tint);
                Vertex(x,y-height,tint);Vertex(x+width,y,tint);
                Join(k+2);
            }
            if(sun)
            {
                float mid=w*.5f,baseY=h*.47f,radius=Mathf.Min(w*.104f,h*.24f);
                int start=vh.currentVertCount;
                Vertex(mid,baseY,Gold);
                for(int j=0;j<=28;j++)
                {
                    float angle=j*Mathf.PI/28;
                    float x=Mathf.Cos(angle),y=Mathf.Sin(angle);
                    Vertex(mid+x*radius,baseY+y*radius,Color32.Lerp(Gold,Light,y));
                    if(j!=0)vh.AddTriangle(start,start+j,start+j+1);
                }
                for(int j=1;j<=9;j++)
                {
                    float angle=j*Mathf.PI/10;
                    float x=Mathf.Cos(angle),y=Mathf.Sin(angle);
                    int k=vh.currentVertCount;
                    Vertex(mid+(x*1.16f+y*.066f)*radius,baseY+(y*1.16f-x*.066f)*radius,Gold);
                    Vertex(mid+(x*1.16f-y*.066f)*radius,baseY+(y*1.16f+x*.066f)*radius,Gold);
                    float length=(j%2==0?1.36f:1.55f)*radius;
                    Vertex(mid+x*length,baseY+y*length,Light);
                    vh.AddTriangle(k,k+1,k+2);
                }
                for(int j=0;j<3;j++)
                    Diamond(mid,baseY-(.16f+j*.203f)*radius,(1.34f-j*.36f)*radius,.073f*radius,Gold);
                return;
            }
            if(button)
            {
                void PlateLayer(float inset,float offset,Color32 bottom,Color32 top)
                {
                    float cut=h*.165f;
                    int first=vh.currentVertCount;
                    void Column(float x,float notch)
                    {
                        int k=vh.currentVertCount;
                        Vertex(x,offset+inset+notch,bottom);
                        Vertex(x,h+offset-inset-notch,top);
                        if(k!=first)Join(k);
                    }
                    Column(inset,cut);Column(inset+cut,0);
                    Column(w-inset-cut,0);Column(w-inset,cut);
                }
                PlateLayer(0,-h*.07f,Ink,Ink);
                PlateLayer(.021f*h,0,new Color32(142,62,31,255),Light);
                PlateLayer(.056f*h,0,Ink,Ink);
                Color32 low=secondary?new Color32(15,50,53,255):new Color32(241,144,32,255);
                Color32 high=secondary?new Color32(34,98,86,255):new Color32(255,227,99,255);
                PlateLayer(.084f*h,0,low,high);
                foreach(float x in new[]{.26f*h,w-.26f*h})
                {
                    Diamond(x,.49f*h,.069f*h,.098f*h,Ink);
                    Diamond(x,.51f*h,.044f*h,.068f*h,Light);
                }
                return;
            }
            // Tapered stem with pairs of swept, two-tone leaves.
            Diamond(w*.51f,h*.44f,w*.49f,h*.062f,Ink);
            Diamond(w*.51f,h*.47f,w*.49f,h*.033f,Gold);
            Diamond(w*.94f,h*.47f,w*.056f,h*.19f,Gold);
            Diamond(w*.94f,h*.47f,w*.024f,h*.083f,Ink);
            for(int side=-1;side<=1;side+=2)
            for(int leaf=0;leaf<4;leaf++)
            {
                float x0=w*(.335f+leaf*.152f);
                float length=w*(.29f-leaf*.038f);
                float lift=side*h*(.41f-leaf*.053f);
                for(int j=0;j<=10;j++)
                {
                    float t=j*.1f;
                    float x=x0-length*t;
                    float y=h*.47f+lift*t*(1.6f-.6f*t);
                    float half=h*(.105f-leaf*.011f)*Mathf.Sin(t*Mathf.PI);
                    int k=vh.currentVertCount;
                    Vertex(x,y-half,Gold);Vertex(x,y+half,Light);
                    if(j>0)Join(k);
                }
            }
        }
    }
}
