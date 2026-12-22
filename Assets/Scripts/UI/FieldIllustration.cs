using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // Draw the belt in a 100-unit square so its line weights follow the canvas.
    public sealed class FieldIllustration : MaskableGraphic
    {
        int _kind;
        float _pulse;
        bool _golden;
        static readonly Color Ink = new Color32(33, 24, 42, 255);
        static readonly Color Water = new Color32(41, 188, 181, 255);
        static readonly Color Glass = new Color32(165, 241, 219, 255);
        static readonly Color Rust = new Color32(207, 66, 39, 255);
        static readonly Color Honey = new Color32(255, 180, 53, 255);

        public static FieldIllustration Add(Transform parent, int kind, Vector2 min, Vector2 max)
        {
            var go = new GameObject(kind < 0 ? "Edge shading" : "Tool illustration", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<FieldIllustration>();
            image._kind = kind;
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return image;
        }

        public void SetDetail(float pulse, bool golden)
        {
            if (Mathf.Approximately(_pulse,pulse) && _golden==golden) return;
            _pulse=pulse;
            _golden=golden;
            SetVerticesDirty();
        }

        // One continuous leather backing. Cut corners and seams stay proportional to belt height.
        static void Belt(VertexHelper vh, Rect r)
        {
            float h=r.height, w=r.width;
            void Quad(float x,float y,float right,float top,Color bottom,Color upper,float inset=0)
            {
                int k=vh.currentVertCount;
                vh.AddVert(new Vector3(r.xMin+x,r.yMin+y),bottom,Vector2.zero);
                vh.AddVert(new Vector3(r.xMin+x+inset,r.yMin+top),upper,Vector2.zero);
                vh.AddVert(new Vector3(r.xMin+right-inset,r.yMin+top),upper,Vector2.zero);
                vh.AddVert(new Vector3(r.xMin+right,r.yMin+y),bottom,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
            }
            Color welt = new Color32(109,61,41,255), thread = new Color32(202,140,82,220);
            Color low = new Color32(35,23,32,248), high = new Color32(67,39,35,245);
            Quad(0,0,w,h,Ink,Ink,.16f*h);
            Quad(.04f*h,0,w-.04f*h,.975f*h,welt,welt,.15f*h);
            Quad(.075f*h,0,w-.075f*h,.925f*h,low,high,.14f*h);
            int stitches=Mathf.Max(1,Mathf.RoundToInt((w-.6f*h)/(.126f*h)));
            float step=(w-.6f*h)/stitches;
            for (int i=0;i<stitches;i++)
            {
                float x=.3f*h+i*step;
                Quad(x,h*.863f,x+step*.59f,h*.881f,thread,thread);
            }
            for (int i=1;i<4;i++)
            {
                float x=w*i*.25f;
                Quad(x-.017f*h,.08f*h,x,.82f*h,Ink,Ink);
                Quad(x,.08f*h,x+.014f*h,.82f*h,welt,welt);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (_kind==-4) { Belt(vh,rect); return; }
            if (_kind == -3)
            {
                for(int i=0;i<=20;i++)
                {
                    float t=i/20f;
                    float x=Mathf.Lerp(rect.xMin,rect.xMax,t);
                    Color shade=new Color(.085f,.042f,.105f,.85f*(1-Mathf.SmoothStep(0,1,t)));
                    vh.AddVert(new Vector3(x,rect.yMin),shade,Vector2.zero);
                    vh.AddVert(new Vector3(x,rect.yMax),shade,Vector2.zero);
                    if(i==0) continue;
                    int k=i*2;
                    vh.AddTriangle(k-2,k-1,k);
                    vh.AddTriangle(k,k-1,k+1);
                }
                return;
            }
            if (_kind < 0)
            {
                Color shade = new Color(.065f,.038f,.092f,_kind == -1 ? .95f : .72f);
                Color transparent = new Color(shade.r,shade.g,shade.b,0);
                for (int row=0;row<=12;row++)
                {
                    float t = row / 12f;
                    float y = Mathf.Lerp(rect.yMin,rect.yMax,t);
                    Color c = Color.Lerp(transparent,shade,Mathf.SmoothStep(0,1,_kind == -1 ? 1-t : t));
                    vh.AddVert(new Vector3(rect.xMin,y),c,Vector2.zero);
                    vh.AddVert(new Vector3(rect.xMax,y),c,Vector2.zero);
                    if (row == 0) continue;
                    int v = row*2;
                    vh.AddTriangle(v-2,v,v+1);
                    vh.AddTriangle(v+1,v-1,v-2);
                }
                return;
            }
            float scale = Mathf.Min(rect.width,rect.height)*.01f;
            Vector3 P(float x,float y) => rect.center + new Vector2(x-50,y-50)*scale;
            void Disc(float x,float y,float radius,Color tint)
            {
                int start = vh.currentVertCount;
                vh.AddVert(P(x,y),tint,Vector2.zero);
                for(int i=0;i<=24;i++)
                {
                    float a = i*Mathf.PI/12;
                    vh.AddVert(P(x+radius*Mathf.Sin(a),y+radius*Mathf.Cos(a)),tint,Vector2.zero);
                    if(i>0) vh.AddTriangle(start,start+i,start+i+1);
                }
            }
            void Stroke(float x,float y,float u,float v,float width,Color tint)
            {
                Vector2 n = new Vector2(y-v,u-x).normalized * (width*.5f);
                int k = vh.currentVertCount;
                vh.AddVert(P(x+n.x,y+n.y),tint,Vector2.zero);
                vh.AddVert(P(u+n.x,v+n.y),tint,Vector2.zero);
                vh.AddVert(P(u-n.x,v-n.y),tint,Vector2.zero);
                vh.AddVert(P(x-n.x,y-n.y),tint,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2);
                vh.AddTriangle(k,k+2,k+3);
                Disc(x,y,width*.5f,tint);
                Disc(u,v,width*.5f,tint);
            }
            void Tube(float x,float y,float u,float v,float width,Color tint)
            {
                Stroke(x,y,u,v,width+7,Ink);
                Stroke(x,y,u,v,width,tint);
            }
            switch (_kind)
            {
                case 5: // Lungs
                    Tube(50,86,50,54,9,Glass);
                    for (int s=-1;s<=1;s+=2)
                    {
                        float cx=50+s*20;
                        Tube(cx,52,cx+s*6,29,29,Rust);
                        Stroke(cx,54,cx+s*6,30,21,new Color32(254,125,96,255));
                        Stroke(50,62,cx,42,6,Palette.Cream);
                        Stroke(cx,42,cx+s*7,43,4,Palette.Cream);
                        Stroke(cx-s*2,45,cx-s*1,34,4,Palette.Cream);
                    }
                    break;
                case 6: // Pitchfork
                    Tube(17,14,53,50,11,Honey);
                    Tube(15,12,28,25,13,Rust);
                    for (int t=-2;t<=2;t++)
                        Tube(51+t*7,48-t*7,76+t*7,73-t*7,5,Glass);
                    Tube(36,63,66,33,9,Water);
                    Disc(51,48,7,Ink); Disc(51,48,4,Honey);
                    break;
                case 7: // Tractor
                    Tube(29,37,77,37,22,Water);
                    Tube(31,38,31,75,7,Water);
                    Tube(55,41,47,75,7,Water);
                    Tube(19,77,55,77,7,Honey);
                    Stroke(40,54,39,68,9,Glass);
                    Tube(73,50,73,62,4,Ink);
                    Disc(28,28,22,Ink); Disc(28,28,12,Honey); Disc(28,28,5,Rust);
                    Disc(76,22,16,Ink); Disc(76,22,8,Honey); Disc(76,22,3,Rust);
                    break;
                case 8: // Crate
                    Tube(48,47,23,71,10,Water);
                    Tube(52,44,55,82,12,Water);
                    Tube(49,45,77,66,9,Water);
                    for(int j=0;j<3;j++) Tube(18,20+j*17,82,20+j*17,12,Honey);
                    Tube(23,17,23,57,7,Rust);
                    Tube(77,17,77,57,7,Rust);
                    break;
                case 9: // Case
                    Tube(28,31,70,31,37,Water);
                    Tube(18,60,75,75,15,Glass);
                    Stroke(20,61,34,65,7,Honey);
                    Stroke(16,40,83,40,4,Ink);
                    Tube(50,32,50,45,10,Honey);
                    break;
                case 10: // Boost packet
                    Tube(47,34,54,65,42,Rust);
                    Stroke(33,77,76,67,10,Palette.Cream);
                    Stroke(60,60,40,44,8,Honey);
                    Stroke(40,44,56,40,8,Honey);
                    Stroke(56,40,38,23,8,Honey);
                    break;
                case 4:
                    Disc(50,50,5.5f,Ink);
                    Disc(50,50,3.6f,Palette.Cream);
                    Tube(31,50,37,50,2,Palette.Cream);
                    Tube(63,50,69,50,2,Palette.Cream);
                    break;
                case 0:
                    Stroke(73,71,69-8*_pulse,81,4,Glass);
                    Stroke(69-8*_pulse,81,77,92+5*_pulse,4,Glass);
                    Tube(17,20,74,62,17,_golden?Honey:Palette.Cream);
                    Stroke(17,20,27,27,16,Honey);
                    Stroke(36,39,65,60,4,Color.white);
                    Disc(74,62,11,Ink);
                    Disc(74,62,8,Rust);
                    Disc(76,65,4+5*_pulse,Honey);
                    Disc(86,81,3,Palette.Gold);
                    break;
                case 1:
                    Tube(42,43,49,85,18,Glass);
                    Tube(38,85,59,85,7,Water);
                    Stroke(37,63,53,61,5,Honey);
                    Stroke(36,57,52,55,4,Water);
                    Tube(58,30,79,57,9,Glass);
                    Tube(72,62,86,52,8,Honey);
                    Disc(39,34,29,Ink);
                    Disc(39,34,25,Glass);
                    Disc(39,30,20,Water);
                    Stroke(22,19,56,19,8,Water);
                    Stroke(22,40,28,48,5,Color.white);
                    Disc(43,27+17*_pulse,4,Glass);
                    Disc(51,39+12*_pulse,3,Glass);
                    Tube(16,10,62,10,5,Water);
                    break;
                case 2:
                    Tube(21,18,21,69,10,Glass);
                    Tube(79,18,79,69,10,Glass);
                    float plate=42-16*_pulse;
                    Tube(50,plate,50,68,12,Glass);
                    Tube(76,65,88+6*_pulse,90-26*_pulse,6,Honey);
                    Tube(16,65,84,65,13,Water);
                    Tube(34,plate,66,plate,9,Honey);
                    Tube(15,15,85,15,14,Water);
                    Stroke(13,18,84,18,4,Honey);
                    Disc(21,65,4,Palette.Cream);
                    Disc(79,65,4,Palette.Cream);
                    Disc(50,73,19,Ink);
                    Disc(50,73,16,Honey);
                    Disc(50,73,13,Palette.Cream);
                    Stroke(50,73,42+16*_pulse,78,5,Rust);
                    Disc(50,73,3,Ink);
                    break;
                case 3:
                    Color violet=new Color32(187,145,249,255);
                    Disc(31,57,23,Ink);
                    Disc(31,57,19,violet);
                    Disc(31,57,11,Ink);
                    Tube(47,47,53,85,13,Glass);
                    Tube(43,86,63,86,7,violet);
                    Tube(59,37,81,56,9,Glass);
                    Tube(77,61,86,61,12,Rust);
                    Stroke(75,77-7*_pulse,89,77-7*_pulse,6,Honey);
                    Disc(47,33,27,Ink);
                    Disc(47,33,23,Glass);
                    Stroke(38,29,56,29,19,violet);
                    Stroke(32,34,36,44,5,Color.white);
                    Disc(53,29+9*_pulse,4,Palette.Cream);
                    Tube(25,10,69,10,6,violet);
                    break;
            }
        }
    }
}
