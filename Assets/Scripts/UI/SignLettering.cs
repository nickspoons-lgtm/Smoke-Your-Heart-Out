using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // Warp the actual font vertices, keeping the logo crisp at any canvas scale.
    public sealed class SignLettering : BaseMeshEffect
    {
        public bool gilded;
        public float rise;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount==0) return;
            var letters=new List<UIVertex>();
            vh.GetUIVertexStream(letters);
            var rect=graphic.rectTransform.rect;
            float low=float.MaxValue,high=float.MinValue;
            for(int i=0;i<letters.Count;i++)
            {
                float y=letters[i].position.y;
                low=Mathf.Min(low,y);high=Mathf.Max(high,y);
            }
            var output=new List<UIVertex>(letters.Count*12);
            float unit=Mathf.Max(1,(high-low)/110f);
            void Print(float x,float y,Color32 color,bool face=false)
            {
                foreach(var original in letters)
                {
                    var v=original;
                    float u=2*(v.position.x-rect.center.x)/Mathf.Max(1,rect.width);
                    float t=Mathf.InverseLerp(low,high,v.position.y);
                    v.position+=new Vector3(x*unit,y*unit+rise*(1-u*u),0);
                    if(face)
                    {
                        Color bottom=gilded?new Color32(244,116,34,255):new Color32(255,188,96,255);
                        Color top=gilded?new Color32(255,235,119,255):new Color32(255,252,214,255);
                        v.color=Color.Lerp(bottom,top,Mathf.SmoothStep(0,1,t*1.38f));
                    }
                    else v.color=color;
                    output.Add(v);
                }
            }
            Color ink=new Color32(51,18,40,255);
            Print(0,-11,ink);
            Print(-3,-9,ink);Print(3,-9,ink);
            Print(0,-6,new Color32(172,56,32,255));
            Print(-2,-4,new Color32(180,65,36,255));
            Print(2,-4,new Color32(180,65,36,255));
            Print(-2,1,ink);Print(2,1,ink);Print(0,2,ink);Print(0,-2,ink);
            Print(0,0,Color.white,true);
            vh.Clear();
            vh.AddUIVertexTriangleStream(output);
        }
    }
}
