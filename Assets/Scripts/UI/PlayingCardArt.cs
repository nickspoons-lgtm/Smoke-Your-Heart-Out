using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // Vector pips stay sharp at the canvas resolution. A negative suit is the hole card.
    public sealed class PlayingCardArt : MaskableGraphic
    {
        public int suit,rank;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect=rectTransform.rect;
            float scale=Mathf.Min(rect.width,rect.height*.73f);
            float size=1;
            Vector2 offset=default;
            void Fan(Vector2 center,int steps,System.Func<float,Vector2> edge,Color tint)
            {
                int first=vh.currentVertCount;
                void Vertex(Vector2 p)=>vh.AddVert(rect.center+(offset+p*size)*scale,tint,Vector2.zero);
                Vertex(center);
                for(int j=0;j<=steps;j++)
                {
                    Vertex(edge(j/(float)steps));
                    if(j>0)vh.AddTriangle(first,first+j,first+j+1);
                }
            }
            void Disc(float x,float y,float r)
            {
                Vector2 p=new(x,y);
                Fan(p,32,t=>p+r*new Vector2(Mathf.Cos(t*6.283185f),Mathf.Sin(t*6.283185f)),color);
            }
            void Diamond(Vector2 c,float w,float h,Color tint)
            {
                Fan(c,4,t=>c+new Vector2(w*Mathf.Sin(t*6.283185f),h*Mathf.Cos(t*6.283185f)),tint);
            }
            if(suit<0)
            {
                for(int y=-5;y<=5;y++)
                for(int x=-3;x<=3;x++)
                    Diamond(new Vector2(x*.115f,y*.103f),.048f,.044f,new Color(.63f,.19f,.22f));
                Diamond(default,.31f,.38f,Palette.Cream);
                Diamond(default,.282f,.344f,Palette.BarnDark);
                return;
            }
            void Pip(float x,float y,float radius)
            {
                offset=new(x,y);
                size=radius*(y<0?-1:1);
                if(suit==1){Diamond(default,.219f,.302f,color);return;}
                if(suit==0 || suit==2)
                {
                    Fan(default,56,u=>{
                        float a=6.283185f*u;
                        float y=13*Mathf.Cos(a)-5*Mathf.Cos(2*a)-2*Mathf.Cos(3*a)-Mathf.Cos(4*a);
                        return new Vector2(.257f*Mathf.Pow(Mathf.Abs(Mathf.Sin(a)),3)*Mathf.Sign(Mathf.Sin(a)),
                            (suit==0?1:-1)*.016f*y+.018f);
                    },color);
                }
                if(suit==3){Disc(0,.147f,.127f);Disc(-.126f,-.039f,.127f);Disc(.126f,-.039f,.127f);}
                if(suit>=2)
                    Fan(new(0,-.193f),3,u=>u<.1f||u>.9f?new(0,.056f):new(u<.5f?-.106f:.106f,-.264f),color);
            }
            if(rank<=1){Pip(0,0,1.14f);return;}
            if(rank>10)
            {
                // Mirrored coronets on the picture cards.
                Color gilt=new(.79f,.467f,.061f);
                foreach(int sign in new[]{-1,1})
                {
                    size=sign;
                    offset=new(0,sign*.319f);
                    Fan(new(0,-.044f),6,t=>new Vector2((t-.5f)*.374f,
                        ((int)Mathf.Round(t*6)%2==0?.072f:-.016f)+.046f*Mathf.Sin(Mathf.PI*t)),gilt);
                    Diamond(new(0,-.057f),.192f,.027f,gilt);
                    Diamond(new(0,.007f),.031f,.041f,color);
                }
                Pip(0,0,.65f);
                return;
            }
            if(rank<=3)
            {
                Pip(0,.334f,.508f);Pip(0,-.334f,.508f);
                if(rank==3)Pip(0,0,.508f);
                return;
            }
            int rows=rank<=5?2:rank<=8?3:4;
            for(int row=0;row<rows;row++)
            {
                float y=.343f-.686f*row/(rows-1);
                Pip(-.187f,y,.321f);Pip(.187f,y,.321f);
            }
            if(rank==5 || rank==9)Pip(0,0,.321f);
            if(rank==7 || rank==8 || rank==10)Pip(0,.177f,.321f);
            if(rank==8 || rank==10)Pip(0,-.177f,.321f);
        }
    }
}
