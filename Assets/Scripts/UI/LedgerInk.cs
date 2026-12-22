using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // Small engraved marks on the ledger. A single mesh holds the frame and stitching.
    public sealed class LedgerInk : MaskableGraphic
    {
        int count,owned;
        static readonly Color32 Gold=new(255,204,100,255), Pine=new(23,80,65,255);
        public static LedgerInk Add(Transform parent,Vector2 low,Vector2 high)
        {
            var go=new GameObject("Letterpress",typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(parent,false);
            var ink=go.AddComponent<LedgerInk>();
            ink.raycastTarget=false;
            var r=ink.rectTransform;
            r.anchorMin=low;r.anchorMax=high;
            r.offsetMin=r.offsetMax=Vector2.zero;
            return ink;
        }

        public void Levels(int value,int max)
        {
            if(count==max && value==owned)return;
            owned=value;
            count=max;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r=rectTransform.rect;
            Vector2 Point(float x,float y)=>new(r.xMin+x*r.width,r.yMin+y*r.height);
            void Stroke(Vector2 a,Vector2 b,float width,Color32 tint)
            {
                var step=Vector2.Perpendicular((b-a).normalized)*width*.5f;
                int first=vh.currentVertCount;
                vh.AddVert(a+step,tint,default);vh.AddVert(b+step,tint,default);
                vh.AddVert(b-step,tint,default);vh.AddVert(a-step,tint,default);
                vh.AddTriangle(first,first+1,first+2);vh.AddTriangle(first,first+2,first+3);
            }
            void Diamond(Vector2 p,float radius,Color32 c)
            {
                var d=new Vector2(radius*.5f,radius*.5f);
                Stroke(p-d,p+d,radius*1.414f,c);
            }
            if(count>0)
            {
                float size=Mathf.Min(r.height*.48f,r.width/(2*count+2));
                for(int i=0;i<count;i++)
                {
                    var center=Point(1-(i+.5f)/count,.5f);
                    Diamond(center,size,i>=count-owned?Pine:new Color32(167,124,79,255));
                    if(i<count-owned)Diamond(center,size*.59f,new Color32(255,240,200,255));
                }
                return;
            }
            var line=new Color32(236,188,103,161);
            float unit=r.height;
            foreach(float y in new[]{.85f,.974f})
            {
                Stroke(Point(.026f,y),Point(.974f,y),.0015f*unit,line);
                foreach(float x in new[]{.026f,.974f})Diamond(Point(x,y),unit*.005f,Gold);
            }
            for(int i=0;i<74;i++)
                Stroke(Point(.019f+.013f*i,.012f),Point(.026f+.013f*i,.012f),unit*.0016f,line);
            // Sewn centre of the two leaves.
            for(int i=0;i<7;i++)
            {
                float y=.18f+i*.092f;
                foreach(float end in new[]{y,y+.044f})
                    Diamond(Point(.5f,end),unit*.0049f,new Color32(87,47,22,210));
                Stroke(Point(.5f,y),Point(.5f,y+.044f),unit*.0034f,new Color32(142,79,38,255));
                Stroke(Point(.4995f,y),Point(.4995f,y+.044f),unit*.0014f,Gold);
            }
        }
    }
}
