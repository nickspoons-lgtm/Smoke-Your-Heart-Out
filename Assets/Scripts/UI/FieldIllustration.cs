using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // Draw the belt in a 100-unit square so its line weights follow the canvas.
    public sealed class FieldIllustration : MaskableGraphic
    {
        int _kind;
        Texture2D leather;
        public override Texture mainTexture => leather ? leather : base.mainTexture;
        float _pulse;
        bool _golden;
        int _segments;
        float _fill;
        bool _selected;

        internal void SetTime(int minute)
        {
            if(_segments==minute)return;
            _segments=minute;
            SetVerticesDirty();
        }

        public void Meter(int amount, int capacity, bool selected)
        {
            int segments = capacity<=8 ? capacity : 1;
            float fill = Mathf.Clamp01(amount/(float)capacity);
            if (_segments==segments && _fill==fill && _selected==selected) return;
            _segments=segments;
            _fill=fill;
            _selected=selected;
            SetVerticesDirty();
        }

        void DrawMeter(VertexHelper vh, Rect rect)
        {
            Color background = _selected ? new Color32(255,193,101,78) : new Color32(255,225,179,65);
            Color foreground = _selected ? Palette.Gold : color;
            void Segment(float left, float right, Color tint)
            {
                int k=vh.currentVertCount;
                vh.AddVert(new(left,rect.yMin),tint,Vector2.zero);
                vh.AddVert(new(left,rect.yMax),tint,Vector2.zero);
                vh.AddVert(new(right,rect.yMax),tint,Vector2.zero);
                vh.AddVert(new(right,rect.yMin),tint,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
            }
            for (int i=0;i<_segments;i++)
            {
                float span=rect.width/_segments;
                float left=rect.xMin+span*i;
                float right=left+span-(i==_segments-1 ? 0 : rect.height*.39f);
                float end=Mathf.Lerp(left,right,_fill*_segments-i);
                if(end>left) Segment(left,end,foreground);
                if(end<right) Segment(end,right,background);
            }
        }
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
            if(kind==-8)image.leather=Resources.Load<Texture2D>("Textures/Generated/SaddleLeather");
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return image;
        }

        internal void DisplayProduct(int item)
        {
            if(item==_kind)return;
            _kind=item;
            SetVerticesDirty();
        }
        int _forkPoints=5;
        internal void ForkPreview(int level)
        {
            int points=level>GameManager.ForkLimit ? -1 : 4+Mathf.Clamp(level,1,GameManager.ForkLimit);
            if(points==_forkPoints)return;
            _forkPoints=points;
            SetVerticesDirty();
        }

        int hopperRows,readyPapers,turnStep,wheelTick;
        internal void Roller(float phase,float crank,int fill,int count,bool powered,bool running)
        {
            int tick=Mathf.FloorToInt(phase*72),wheel=Mathf.FloorToInt(crank*144);
            if(wheel==wheelTick && hopperRows==fill && readyPapers==count && turnStep==tick && _rolling==running && _selected==powered)return;
            wheelTick=wheel;hopperRows=fill;readyPapers=count;turnStep=tick;_rolling=running;_selected=powered;
            SetVerticesDirty();
        }
        float _phase = -1;
        bool _rolling;

        internal void AnimateTool(float phase, bool golden, bool rolling)
        {
            if (_phase == phase && _golden == golden && _rolling == rolling) return;
            _phase = phase;
            _golden = golden;
            _rolling = rolling;
            _pulse = phase < 0 ? 0 : _kind == 21 ? PressView.Force(phase) : Mathf.Sin(phase*Mathf.PI);
            SetVerticesDirty();
        }

        internal void Cycle(float phase)
        {
            if (_phase == phase) return;
            _phase = phase;
            SetVerticesDirty();
        }

        // A travelling brass stud rides the stitching, leaving inventory meters visible.
        void Timing(VertexHelper vh, Rect r)
        {
            if (_phase < 0) return;
            float y = r.center.y, h = r.height*.48f;
            float x = Mathf.Lerp(r.xMin+h,r.xMax-h,_phase);
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
            {
                int k=vh.currentVertCount;
                vh.AddVert(a,tint,Vector2.zero); vh.AddVert(b,tint,Vector2.zero);
                vh.AddVert(c,tint,Vector2.zero); vh.AddVert(d,tint,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
            }
            void Rail(float end,float size,Color tint) =>
                Quad(new(r.xMin,y-size),new(r.xMin,y+size),new(end,y+size),new(end,y-size),tint);
            void Stud(float size,Color tint) =>
                Quad(new(x-size,y),new(x,y+size),new(x+size,y),new(x,y-size),tint);
            Rail(r.xMax,h*.62f,Ink);
            Rail(r.xMax,h*.32f,new Color32(102,67,52,255));
            Rail(x,h*.36f,color);
            Stud(h*1.2f,Ink); Stud(h,Honey); Stud(h*.55f,Palette.Cream);
        }

        // One continuous leather backing. Cut corners and seams stay proportional to belt height.
        int beltSlots=4;
        internal void SetSlots(int count){beltSlots=count;SetVerticesDirty();}
        void Belt(VertexHelper vh, Rect r)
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
            Quad(-.074f*h,0,w+.074f*h,h,Ink,Ink,.067f*h);
            Quad(-.043f*h,0,w+.043f*h,.975f*h,welt,welt,.066f*h);
            Quad(-.011f*h,0,w+.011f*h,.925f*h,low,high,.055f*h);
            int stitches=Mathf.Max(1,Mathf.RoundToInt((w-.6f*h)/(.126f*h)));
            float step=(w-.6f*h)/stitches;
            for (int i=0;i<stitches;i++)
            {
                float x=.3f*h+i*step;
                Quad(x,h*.863f,x+step*.59f,h*.881f,thread,thread);
            }
            // Burnished rivets finish the ends of the stitched welt.
            for(int side=0;side<2;side++)
            {
                float x=side==0?.154f*h:w-.154f*h;
                void Rivet(float radius,Color tint,float offset=0)
                {
                    float y=.874f*h+offset*h;
                    int k=vh.currentVertCount;
                    vh.AddVert(new(r.xMin+x,r.yMin+y),tint,Vector2.zero);
                    for(int j=0;j<=12;j++)
                    {
                        float a=j*Mathf.PI/6;
                        vh.AddVert(new(r.xMin+x+h*radius*Mathf.Sin(a),r.yMin+y+h*radius*Mathf.Cos(a)),tint,Vector2.zero);
                        if(j>0)vh.AddTriangle(k,k+j,k+j+1);
                    }
                }
                Rivet(.057f,Ink);Rivet(.041f,Honey);Rivet(.023f,Palette.Cream,.015f);
            }
            for (int i=1;i<beltSlots;i++)
            {
                float x=w*i/beltSlots;
                Quad(x-.017f*h,.08f*h,x,.82f*h,Ink,Ink);
                Quad(x,.08f*h,x+.014f*h,.82f*h,welt,welt);
            }
        }

        // Notched brass tab tucked under the upper seam of the belt.
        static void Equipped(VertexHelper vh, Rect r)
        {
            void Band(float inset, Color low, Color high)
            {
                float x=r.xMin+inset,y=r.yMin+inset,w=r.width-2*inset,h=r.height-2*inset;
                float corner=h*.12f;
                int first=vh.currentVertCount;
                void Pair(float px,float cut)
                {
                    int k=vh.currentVertCount;
                    vh.AddVert(new Vector3(px,y+cut),low,Vector2.zero);
                    vh.AddVert(new Vector3(px,y+h-cut),high,Vector2.zero);
                    if (k==first) return;
                    vh.AddTriangle(k-2,k-1,k);
                    vh.AddTriangle(k,k-1,k+1);
                }
                Pair(x,corner); Pair(x+corner,0); Pair(x+w-corner,0); Pair(x+w,corner);
            }
            Band(0,Ink,Ink);
            Band(r.height*.025f,new Color32(156,79,24,255),new Color32(255,239,146,255));
            Band(r.height*.06f,new Color32(39,19,25,255),new Color32(107,54,29,255));
        }

        void Grain(VertexHelper vh,Rect r)
        {
            if(!leather || r.width<=0 || r.height<=0)return;
            // A single cut of hide between the piping and the upper stitching.
            float h=r.height;
            void Corner(float x,float y,float alpha)
            {
                vh.AddVert(new Vector3(r.xMin+x,r.yMin+y),new Color(1,.93f,.84f,alpha),
                    new Vector2(x/r.width,.19f+y/r.width));
            }
            Corner(0,0,.26f);
            Corner(.055f*h,h*.846f,.48f);
            Corner(r.width-.055f*h,h*.846f,.48f);
            Corner(r.width,0,.26f);
            vh.AddTriangle(0,1,2); vh.AddTriangle(0,2,3);
        }

        void KeyPlate(VertexHelper vh,Rect rect)
        {
            float h=Mathf.Min(rect.width,rect.height);
            void Face(float inset,float drop,Color lower,Color upper)
            {
                float l=rect.xMin+inset*h,r=rect.xMax-inset*h;
                float b=rect.yMin+(inset+drop)*h,t=rect.yMax-inset*h;
                float bevel=h*.135f;
                int first=vh.currentVertCount;
                void Pair(float x,float cut)
                {
                    int k=vh.currentVertCount;
                    vh.AddVert(new(x,b+cut),lower,Vector2.zero);
                    vh.AddVert(new(x,t-cut),upper,Vector2.zero);
                    if(k==first)return;
                    vh.AddTriangle(k-2,k-1,k);
                    vh.AddTriangle(k,k-1,k+1);
                }
                Pair(l,bevel);Pair(l+bevel,0);Pair(r-bevel,0);Pair(r,bevel);
            }
            Face(0,0,Ink,Ink);
            Face(.048f,0,new Color32(131,66,32,255),new Color32(245,187,89,255));
            Face(.091f,.053f,Color.Lerp(color,Ink,.13f),Color.Lerp(color,Color.white,.12f));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            if (_kind==-10)
            {
                // Fade into the scene on the three exposed sides of the roller readout.
                for(int i=0;i<=12;i++)
                for(int j=0;j<=10;j++)
                {
                    float u=i/12f,v=j/10f;
                    float fade=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.47f,1,u)))*
                        Mathf.SmoothStep(0,1,Mathf.Min(v,1-v)*4);
                    vh.AddVert(new Vector3(Mathf.Lerp(rect.xMin,rect.xMax,u),Mathf.Lerp(rect.yMin,rect.yMax,v)),
                        new Color(.056f,.032f,.071f,.69f*fade),Vector2.zero);
                    if(i==0||j==0)continue;
                    int k=i*11+j;
                    vh.AddTriangle(k-12,k-11,k);
                    vh.AddTriangle(k-12,k,k-1);
                }
                return;
            }
            if (_kind==-9) { KeyPlate(vh,rect); return; }
            if (_kind==-8) { Grain(vh,rect); return; }
            if (_kind==-7) { Timing(vh,rect); return; }
            if (_kind==-6) { DrawMeter(vh,rect); return; }
            if (_kind==-5) { Equipped(vh,rect); return; }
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
            if (_kind==-2 || _kind==-11)
            {
                // Keep contrast behind the readouts without tinting the centre of the sky.
                bool top=_kind==-2;
                const int cols=40;
                for(int row=0;row<=12;row++)
                for(int col=0;col<=cols;col++)
                {
                    float u=(float)col/cols,v=row/12f;
                    float edge=Mathf.Min(u,1-u);
                    float across=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(top?.15f:.145f,top?.39f:.33f,edge));
                    float height=top?1-v:v;
                    float alpha=(top?.72f:.84f)*across*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,1,height+.16f*(1-across))));
                    int k=vh.currentVertCount;
                    vh.AddVert(new(Mathf.Lerp(rect.xMin,rect.xMax,u),Mathf.Lerp(rect.yMin,rect.yMax,v)),
                        new Color(.073f,.046f,.081f,alpha),Vector2.zero);
                    if(row==0||col==0)continue;
                    vh.AddTriangle(k-cols-2,k-1,k);
                    vh.AddTriangle(k-cols-2,k,k-cols-1);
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
            float angle=_kind==6 ? _pulse*.39f : 0;
            float c0=Mathf.Cos(angle),s0=Mathf.Sin(angle);
            Vector3 P(float x,float y)
            {
                if(_kind==6)
                    return rect.center+new Vector2((x-50)*c0-(y-50)*s0,(x-50)*s0+(y-50)*c0)*scale;
                return rect.center+new Vector2(x-50,y-50)*scale;
            }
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
            // Two horizontal spans define a taper. Interpolate the paint across the face.
            void Taper(float x,float y,float bottom,float topY,float top,Color low,Color high)
            {
                int k=vh.currentVertCount;
                vh.AddVert(P(x-bottom,y),low,Vector2.zero);
                vh.AddVert(P(x-top,topY),high,Vector2.zero);
                vh.AddVert(P(x+top,topY),high,Vector2.zero);
                vh.AddVert(P(x+bottom,y),low,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
            }
            switch (_kind)
            {
                case 22:
                {
                    // Side hopper, paper reel and offset crank follow the bench in the barn.
                    Color teal=new Color32(14,102,94,255),bronze=new Color32(172,76,28,255);
                    Color paper=Palette.Cream;
                    float phase=turnStep/72f;
                    Taper(49,11,42,44,39,Ink,Ink);
                    Taper(49,16,38,42,35,teal,Water);
                    Taper(49,31,22,80,22,Ink,Ink);
                    Taper(50,32,16,76,16,new Color32(223,154,91,255),paper);
                    Tube(32,77,68,77,14,paper);
                    Disc(66,77,7,bronze);Disc(66,77,3,Ink);
                    for(int j=0;j<3;j++)
                    {
                        float height=69-8*(phase+j);
                        Stroke(38,height,59,height,1.8f,bronze);
                    }
                    Taper(20,38,10,89,17,Ink,Ink);
                    Taper(20,45,7,85,13,teal,Ink);
                    for(int j=0;j<hopperRows;j++)
                    {
                        float y=48+6*j;
                        Disc(17-j*.62f,y,4.8f,Palette.LeafLight);
                        Disc(23+j*.54f,y+.9f,4.5f,j%2==0?Palette.LeafLight:Palette.Gold);
                    }
                    Stroke(6,88,34,88,6,Honey);
                    Stroke(11,79,13,68,2.6f,Glass);
                    Tube(22,47,64,47,7,Honey);
                    Taper(46,12,23,39,20,Ink,Ink);
                    for(int j=0;j<readyPapers;j++)
                    {
                        Stroke(33,18+j*6,58,18+j*6,5,paper);
                        Stroke(54,18+j*6,58,18+j*6,5,Honey);
                    }
                    if(_rolling)
                    {
                        float y=43-10*phase;
                        Stroke(34,y,34+23*phase,y,5,paper);
                    }
                    Disc(77,40,22,Ink);Disc(77,40,18,Honey);Disc(77,40,14,teal);
                    for(int j=0;j<6;j++)
                    {
                        float a=wheelTick*(6.283185f/144)+j*1.0472f;
                        Stroke(77,40,77+14*Mathf.Cos(a),40+14*Mathf.Sin(a),3.1f,Honey);
                    }
                    Disc(77,40,7,Ink);Disc(77,40,4,Rust);
                    Disc(80,75,10,Ink);
                    Disc(80,75,6,_rolling?Palette.LeafLight:_selected?Honey:Rust);
                    Stroke(77,78,79,79,2.6f,paper);
                    Tube(9,11,91,11,6,Honey);
                    break;
                }
                case 20:
                    Disc(50,50,46,Ink);Disc(50,50,41,new Color32(175,213,63,255));
                    foreach(int sign in new[]{-1,1})
                    {
                        Stroke(50+sign*26,68,50+sign*12,61,5,Ink);
                        Stroke(50+sign*12,61,50+sign*25,56,5,Ink);
                        Disc(50+sign*26,46,6,new Color32(100,163,65,255));
                    }
                    for(int j=0;j<8;j++)Stroke(30+j*5,33+4*Mathf.Sin(j*1.3f),35+j*5,33+4*Mathf.Sin((j+1)*1.3f),5,Ink);
                    Taper(80,62,7,85,0,Glass,Palette.Sky);Disc(80,62,7,Glass);
                    break;
                case 19:
                    Tube(14,30,86,70,22,Palette.Gold);
                    for(int j=0;j<=6;j++)
                        Stroke(11+j*12,36+j*6.667f,14+j*12,30+j*6.667f-(j%2==0?5:0),3,Ink);
                    break;
                case 16:
                    Tube(50,23,50,55,41,Glass);
                    Taper(50,58,14,82,5,Palette.Cream,Palette.Cream);
                    Stroke(36,63,64,63,10,Rust);
                    Stroke(34,37,66,37,20,Palette.Cream);
                    Stroke(43,41,50,32,5,Rust); Stroke(50,32,57,41,5,Rust);
                    break;
                case 17:
                    for(int j=-1;j<=1;j++)
                    {
                        float u=50+j*23;
                        Stroke(u,57,u+j*9,78,9,new Color32(42,109,58,255));
                        Stroke(u,58,u-6,84,7,new Color32(94,151,42,255));
                        Taper(u,10+Mathf.Abs(j)*9,1,61,12,Rust,Palette.Orange);
                        Stroke(u-5,54,u,54,3,Palette.Gold);
                    }
                    Stroke(21,48,79,48,5,Palette.Cream);
                    break;
                case 18:
                    Disc(50,50,49,Ink); Disc(50,50,46,Palette.Gold); Disc(50,50,41,Palette.Cream);
                    for(int j=0;j<12;j++)
                    {
                        float a=j*Mathf.PI/6;
                        Disc(50+34*Mathf.Sin(a),50+34*Mathf.Cos(a),j%3==0?3:1.6f,Ink);
                    }
                    float hour=(_segments+DayNightWeather.StartHour*60)*Mathf.PI/360,minute=_segments*Mathf.PI/30;
                    Stroke(50,50,50+20*Mathf.Sin(hour),50+20*Mathf.Cos(hour),6,Ink);
                    Stroke(50,50,50+30*Mathf.Sin(minute),50+30*Mathf.Cos(minute),4,Rust);
                    Disc(50,50,5,Ink);
                    break;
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
                case 15: // Pickup tire
                    Disc(50,50,34,Ink);
                    Disc(50,50,23,Honey);
                    Disc(50,50,17,Water);
                    Disc(50,50,7,Ink);
                    for(int j=0;j<12;j++)
                    {
                        float a=j*Mathf.PI/6;
                        Stroke(50+26*Mathf.Cos(a),50+26*Mathf.Sin(a),
                            50+34*Mathf.Cos(a+.15f),50+34*Mathf.Sin(a+.15f),4,Glass);
                    }
                    break;
                case 14: // Automatic roller
                    Tube(23,43,77,43,37,Rust);
                    Tube(24,62,76,62,13,Glass);
                    Tube(24,46,76,46,13,Palette.Cream);
                    Disc(75,28,10,Ink); Disc(75,28,6,Honey);
                    Stroke(29,30,50,30,5,Honey);
                    break;
                case 6: // Pitchfork
                    if(_forkPoints<0)
                    {
                        Tube(41,44,83,78,20,Ink);
                        Stroke(41,44,83,78,11,Glass);
                        Tube(16,27,39,43,22,Ink);
                        Tube(32,36,47,46,28,Rust);
                        Stroke(35,48,27,66,7,Ink);
                        Disc(40,39,7,Honey);
                        break;
                    }
                    Tube(14,13,51,50,10,Honey);
                    Tube(14,13,28,27,12,Water);
                    for(int t=0;t<_forkPoints;t++)
                    {
                        float f=Mathf.Lerp(-18,18,t/(float)(_forkPoints-1));
                        Stroke(51+f,50-f,75+f,74-f,6,Ink);
                        Stroke(51+f,50-f,75+f,74-f,3,Glass);
                    }
                    Tube(33,68,69,32,8,Water);
                    Disc(51,49,10,Ink); Disc(51,49,7,Honey); Disc(51,49,4,Water);
                    break;
                case 7: // Tractor
                    Tube(29,37,77,37,22,Water);
                    Tube(31,38,31,75,7,Water);
                    Tube(55,41,47,75,7,Water);
                    Tube(19,77,55,77,7,Honey);
                    Stroke(40,54,39,68,9,Glass);
                    Tube(73,50,73,62,4,Ink);
                    if(_pulse>0)
                    {
                        Disc(73+7*_phase,65+22*_phase,7*_pulse,new Color32(83,67,55,154));
                        Disc(72,62+12*_phase,4*_pulse,new Color32(83,67,55,154));
                    }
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
                case 13: // Farm pickup
                    Tube(18,43,82,43,24,Water);
                    Tube(65,50,60,69,23,Water);
                    Stroke(18,51,45,51,5,Palette.Cream);
                    Stroke(56,64,68,64,10,Glass);
                    Stroke(51,76,70,76,6,Palette.Cream);
                    Disc(28,31,13,Ink); Disc(72,31,13,Ink);
                    Disc(28,31,6,Honey); Disc(72,31,6,Honey);
                    break;
                case 11: // Railway ticket
                    Tube(25,42,75,58,40,Honey);
                    Stroke(55,34,64,70,4,Ink);
                    Stroke(29,52,45,57,6,Rust);
                    Stroke(31,43,46,48,4,Ink);
                    Disc(71,57,6,Palette.Cream);
                    break;
                case 12: // Double chevron
                    Disc(50,50,36,Ink);
                    Disc(50,50,31,Water);
                    for(int j=0;j<2;j++)
                    {
                        Stroke(32,30+17*j,50,45+17*j,8,Palette.Cream);
                        Stroke(50,45+17*j,68,30+17*j,8,Palette.Cream);
                    }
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
                    Disc(50,50,3.6f,_selected?Palette.Gold:Palette.Cream);
                    if(_selected)
                    {
                        Tube(50,34,50,40,2,Palette.Gold);
                        Tube(50,60,50,66,2,Palette.Gold);
                    }
                    Tube(31,50,37,50,2,Palette.Cream);
                    Tube(63,50,69,50,2,Palette.Cream);
                    break;
                case 0:
                    Color leaf = _golden ? Honey : new Color32(224,210,177,255);
                    if (_rolling && _phase < .76f)
                    {
                        float fold = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.76f,_phase));
                        float lip = Mathf.Lerp(25,8,fold);
                        float wobble = 3*Mathf.Sin(_phase*26);
                        // Draw the paper in its own tilted frame so the open ends stay square.
                        void Sheet(float left,float right,float low,float high,Color tint)
                        {
                            Vector3 Corner(float x,float y) => P(50+x*.92f-y*.39f,43+wobble+x*.39f+y*.92f);
                            int k=vh.currentVertCount;
                            vh.AddVert(Corner(left,low),tint,Vector2.zero);
                            vh.AddVert(Corner(left,high),tint,Vector2.zero);
                            vh.AddVert(Corner(right,high),tint,Vector2.zero);
                            vh.AddVert(Corner(right,low),tint,Vector2.zero);
                            vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
                        }
                        Sheet(-41,41,-lip-3,lip+3,Ink);
                        Sheet(-38,38,-lip,lip,leaf);
                        Sheet(-38,38,0,lip-4,Palette.Cream);
                        for (int j=0; j<7 && fold<.92f; j++)
                        {
                            float y=32+wobble+j*3.6f;
                            Disc(23+j*8,y+(j%2)*3,(1-fold)*9,new Color32(53,116,58,255));
                            Disc(23+j*8,y+3,(1-fold)*5,Palette.LeafLight);
                        }
                        Sheet(-38,38,-lip,-lip*.26f,leaf);
                        Sheet(-38,38,-lip*.4f,-lip*.26f,Palette.Cream);
                        break;
                    }
                    if (!_rolling)
                    {
                        float curl = _phase<0 ? 0 : 6*Mathf.Sin(_phase*9);
                        Stroke(77,69,73-6*_pulse,81,4,Glass);
                        Stroke(73-6*_pulse,81,81+curl,92+5*_pulse,4,Glass);
                    }
                    Stroke(14,17,73,56,21,Ink);
                    Disc(73,56,15,Ink);
                    Stroke(15,17,71,55,14,leaf);
                    Stroke(35,30,71,55,18,leaf);
                    Stroke(31,31,69,58,10,_golden ? Palette.Gold : Palette.Cream);
                    Stroke(37,37,66,57,4,Color.white);
                    Stroke(15,17,32,29,13,_golden ? Honey : Palette.Cream);
                    Stroke(15,20,35,34,3,Color.white);
                    Disc(14,17,6,Palette.Cream);
                    Disc(14,17,4,Ink);
                    Stroke(11,17,13,19,1.6f,Palette.Cream);
                    Stroke(13,19,15,15,1.6f,Palette.Cream);
                    Stroke(15,15,17,17,1.6f,Palette.Cream);
                    if (_rolling) break;
                    Disc(74,56,12,Ink); Disc(75,57,8,Rust);
                    Disc(77,60,4+4*_pulse,Honey);
                    if (_phase >= 0)
                    {
                        for (int j=0;j<3;j++)
                        {
                            float drift=Mathf.Repeat(_phase*1.65f+j/3f,1);
                            float x=77+7*Mathf.Sin(drift*5+_phase*4);
                            Disc(x,63+31*drift,(3+5*drift)*_pulse,new Color(1,.94f,.8f,.95f*(1-drift)));
                        }
                    }
                    break;
                case 1:
                    // Wide, flat beaker with a tall straight neck and angled socket.
                    Taper(58,10,32,52,13,Ink,Ink);
                    Taper(58,49,13,89,13,Ink,Ink);
                    Taper(58,13,26,51,9,Water,Glass);
                    Taper(58,50,9,88,9,Glass,Glass);
                    Taper(58,14,25,30,18,new Color32(15,108,153,255),Water);
                    Stroke(40,30,75,30,3,Color.white);
                    Tube(31,10,85,10,4,Glass);
                    Tube(46,89,70,89,6,Glass);
                    Stroke(48,80,68,80,7,new Color32(8,101,91,255));
                    Stroke(48,84,68,84,2,Honey);
                    Stroke(48,76,68,76,2,Honey);
                    Stroke(53,75,53,51,4,Color.white);
                    Stroke(45,18,53,23,3,Glass);
                    Tube(42,36,23,56,9,Glass);
                    Stroke(39,34,60,16,4,Glass);
                    Tube(14,52,29,65,9,Honey);
                    Stroke(13,55,24,65,3,Palette.Cream);
                    if (_phase < 0)
                    {
                        Disc(68,21,4,Palette.Cream);
                        Disc(59,35,3,Color.white);
                    }
                    else for(int j=0;j<4;j++)
                    {
                        float t=Mathf.Repeat(_phase*2.8f+j*.25f,1);
                        float x=58+Mathf.Sin(t*9+j)*Mathf.Lerp(11,3,t);
                        Disc(x,19+t*56,4*Mathf.Sin(t*Mathf.PI),Color.white);
                    }
                    break;
                case 21:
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
                case 2:
                    float close=_phase<0?0:PocketPress.Travel(_phase);
                    float swing=Mathf.Lerp(.76f,.055f,close);
                    Vector2 End(float r)=>new(19+Mathf.Cos(swing)*r,39+Mathf.Sin(swing)*r);
                    Vector2 lid=End(44),grip=End(74);
                    Color vermilion=new Color32(236,83,43,255);
                    Tube(16,23,68,23,19,vermilion);
                    Stroke(28,33,63,33,6,Palette.Cream);
                    Tube(19,39,lid.x,lid.y,15,vermilion);
                    Stroke(20,43,lid.x,lid.y+4,3,Palette.Cream);
                    Tube(lid.x,lid.y,grip.x,grip.y,9,Honey);
                    Disc(18,33,10,Ink);
                    Disc(18,33,7,Honey);
                    Disc(18,33,3,Ink);
                    Stroke(31,23,57,23,9,Ink);
                    for(int led=0;led<4;led++)Disc(35+led*6,23,2.2f,close*4>led?Honey:Palette.Cream);
                    break;
                case 3:
                    Color violet=new Color32(182,143,252,255);
                    Color lilac=new Color32(230,216,255,255);
                    Tube(55,65,69,86,11,lilac);
                    Tube(65,91,77,80,7,violet);
                    Tube(42,41,31,46,7,Glass);
                    Tube(31,46,31,67,7,Glass);
                    Tube(31,67,17,67,7,Glass);
                    Tube(14,59,14,74,13,lilac);
                    Stroke(10,60,18,60,5,Rust);
                    Tube(7,87-6*_pulse,21,87-6*_pulse,4,Honey);
                    Disc(80,35,16,Ink); Disc(80,35,12,lilac); Disc(80,35,6,Ink);
                    Tube(38,10,75,10,7,violet);
                    Disc(56,31,23,Ink); Disc(56,31,19,lilac);
                    Taper(56,39,8,68,26,Ink,Ink);
                    Taper(56,41,5,64,19,violet,lilac);
                    Tube(38,67,74,67,5,violet);
                    Stroke(38,69,74,69,2,Honey);
                    Stroke(42,29,69,29,9,violet);
                    Stroke(46,23,65,23,8,violet);
                    Tube(44,40,67,59,6,Glass);
                    Disc(58,26+12*_pulse,4,Color.white);
                    if (_phase >= 0)
                    {
                        float orbit=_phase*4*Mathf.PI;
                        Disc(80+9*Mathf.Cos(orbit),35+9*Mathf.Sin(orbit),4,Color.white);
                        float heat=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.42f,_phase));
                        float remain=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.88f,_phase));
                        Stroke(14-5*heat,63,14+5*heat,63,(10-4*heat)*remain,Honey);
                        Disc(31,44+21*Mathf.Repeat(_phase*3,1),3*_pulse,Color.white);
                    }
                    Stroke(43,31,46,36,4,Color.white);
                    break;
            }
        }
    }
}
