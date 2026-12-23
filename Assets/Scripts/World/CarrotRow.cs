using UnityEngine;

namespace SmokeYourHeartOut
{
    // A separate front furrow preserves the harvest IDs and all 4.2 million crops.
    public sealed class CarrotRow : YardMesh
    {
        readonly System.Random random=new(704);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        static Vector3 Radial(float a)=>new(Mathf.Sin(a),0,Mathf.Cos(a));

        internal void ShowRow(bool visible){if(root)root.SetActive(visible);}
        public void Plant()
        {
            finish=new Material(Resources.Load<Shader>("Orchard")){mainTexture=Texture2D.whiteTexture};
            StartBatch("Carrots along the front row",new(-15,0,FarmWorld.RowStart-FarmWorld.RowSpacing),0);
            for(int j=-63;j<=63;j++)
            {
                var c=X*(j*.421f+R(-.048f,.048f))+Z*R(-.068f,.068f);
                var earth=new Color(.087f,.048f,.036f);
                Crown(c-Y*.09f,.32f,.156f,earth);
                float height=R(.32f,.42f),radius=R(.091f,.114f);
                Crown(c-Y*.014f,radius,height,new Color(1,.38f,.025f),true);
                for(int mark=1;mark<4;mark++)
                {
                    float t=mark*.18f+.15f;
                    var p=c+Y*(height*t-.014f)-Z*(radius*(.44f+t*.70f));
                    Face(p,X*R(.017f,.048f),Y*.005f,new Color(.65f,.149f,.018f));
                }
                for(int n=0;n<5;n++)
                {
                    float a=n*1.257f+R(-.22f,.22f);
                    var dir=Radial(a);
                    var side=Vector3.Cross(Y,dir);
                    var stem=c+Y*(height*.903f);
                    var tip=Y*R(.24f,.49f)+dir*R(.08f,.245f);
                    var leaf=Color.Lerp(new Color(.056f,.34f,.036f),new Color(.51f,.81f,.068f),R(0,1));
                    Face(stem+tip*.5f,side*.011f,tip*.5f,leaf);
                    for(int k=1;k<=4;k++)
                    {
                        var p=stem+tip*(.25f+k*.153f);
                        foreach(int sign in new[]{-1,1})
                        {
                            var lobe=side*sign*(.138f-.019f*k)+tip*.22f;
                            int i=vertices.Count;
                            Point(p,leaf,0,0); Point(p+lobe*.49f+Y*.032f,leaf,0,1);
                            Point(p+lobe,Shade(leaf,1.19f),1,1);Point(p+lobe*.54f-Y*.025f,leaf,1,0);
                            Quad(i,i+1,i+2,i+3);
                        }
                    }
                }
            }
            Flush();
            ReleaseBuffers();
        }

        void Crown(Vector3 c,float radius,float height,Color tint,bool carrot=false)
        {
            int start=vertices.Count;
            for(int ring=0;ring<=5;ring++)
            {
                float t=ring*.2f;
                if(carrot && ring==4)t=.853f;
                float width=ring switch {0=>.38f,1=>.74f,2=>.9f,3=>1f,4=>.89f,_=>.015f};
                if(carrot)width=ring switch {0=>.29f,1=>.51f,2=>.72f,3=>.87f,4=>1f,_=>.24f};
                for(int j=0;j<12;j++)
                {
                    var p=c+Y*(t*height)+Radial(j*Mathf.PI/6)*width*radius;
                    Point(p,Shade(tint,(.63f+.47f*t)*R(.93f,1.05f)),0,0);
                    if(ring==0)continue;
                    int a=start+ring*12+j,b=start+ring*12+(j+1)%12;
                    Quad(a-12,b-12,b,a);
                }
            }
        }
    }
}
