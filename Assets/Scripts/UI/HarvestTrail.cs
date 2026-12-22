using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed class HarvestTrail : MaskableGraphic
    {
        readonly (Vector2 center,float scale,float age,bool gold,Vector2 start,Vector2 end)[] items=new (Vector2,float,float,bool,Vector2,Vector2)[10];
        int count;

        internal void Place(int i,Vector2 center,float scale,float age,bool gold,Vector2 start,Vector2 end)
            =>items[i]=(center,scale,age,gold,start,end);

        internal void Commit(int total)
        {
            if(total==0 && count==0)return;
            count=total;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for(int i=0;i<count;i++)
            {
                var (center,scale,age,gold,start,end)=items[i];
                float tilt=-.47f+age*1.56f;
                Color bright=gold?new Color32(255,225,88,255):new Color32(198,241,66,255);
                Color dark=gold?new Color32(237,130,25,255):new Color32(38,163,84,255);
                void V(Vector2 point,Color tint)=>vh.AddVert(center+scale*point,tint,Vector2.zero);
                void Diamond(Vector2 at,float size,Color tint)
                {
                    int k=vh.currentVertCount;
                    V(at+Vector2.left*size,tint);V(at+Vector2.up*size*1.6f,tint);
                    V(at+Vector2.right*size,tint);V(at+Vector2.down*size*1.6f,tint);
                    vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
                }
                // Sample the same curve as the pickup, independent of video frame rate.
                if(age>.24f)
                {
                    float height=rectTransform.rect.height;
                    float fade=Mathf.Sin(Mathf.InverseLerp(.24f,1,age)*Mathf.PI);
                    for(int j=1;j<=8;j++)
                    {
                        float t=age-.017f*j;
                        Vector2 at=(GameHUD.FlightPoint(start,end,height,t)-center)/scale;
                        float radius=(10-j)*.91f*fade;
                        Diamond(at,radius*1.28f,Palette.Ink);
                        Diamond(at,radius,Palette.Gold);
                    }
                }
                // Draw a dark silhouette underneath the two faces of each folded blade.
                Vector2 root=new(-6,-16);
                for(int pass=0;pass<2;pass++)
                for(int blade=-3;blade<=3;blade++)
                {
                    float a=tilt+blade*.524f;
                    Vector2 axis=new(Mathf.Sin(a),Mathf.Cos(a));
                    Vector2 side=new(axis.y,-axis.x);
                    float length=46-6*Mathf.Abs(blade);
                    float edge=pass==0?4:0;
                    int k=vh.currentVertCount;
                    Color left=pass==0?Palette.Ink:dark,right=pass==0?Palette.Ink:bright;
                    V(root-axis*edge,left);
                    V(root+axis*length*.45f-side*(5+edge),left);
                    V(root+axis*(length+edge*1.6f),left);
                    V(root-axis*edge,right);
                    V(root+axis*length*.45f+side*(5+edge),right);
                    V(root+axis*(length+edge*1.6f),right);
                    vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k+3,k+5,k+4);
                }
                Diamond(root,5,Palette.Ink);
                Diamond(root,3,Palette.Gold);
                float glint=Mathf.Sin(age*Mathf.PI);
                for(int j=0;j<4;j++)
                {
                    float a=j*1.62f+age*2;
                    Vector2 star=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(31+age*18);
                    Diamond(star,(j%2==0?5:3)*glint,Palette.Gold);
                }
            }
        }
    }
}
