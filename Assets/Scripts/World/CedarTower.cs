using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed class CedarTower : YardMesh
    {
        static readonly Color Pine=new(.61f,.39f,.21f,.4f),Oak=new(.99f,.71f,.39f,.4f),
            Bronze=new(.59f,.29f,.059f),Iron=new(.052f,.09f,.105f),Teal=new(.032f,.36f,.34f),
            Red=new(.69f,.042f,.012f),Cream=new(.91f,.74f,.42f),Stone=new(.29f,.25f,.21f,.7f);
        Transform vane;
        static Vector3 Radial(float a)=>new(Cos(a),0,Sin(a));
        internal void Build()
        {
            finish=new Material(Resources.Load<Shader>("WagonFinish"));
            finish.SetTexture("_Wood",Resources.Load<Texture2D>("Textures/Generated/CedarGrain"));
            StartBatch("Cedar water tower",new(31,0,-22),-12);
            Supports();
            Tank();
            Service();
            FarmLadder.Fit(root.transform,new(0,0,2.7f),7.87f);
            Beam(new(0,7.81f,2.38f),new(1.22f,.11f,.84f),Oak);
            Solid(new(0,7.81f,2.38f),new(1.22f,.11f,.84f));
            var frame=root.transform;
            Flush();
            // The tank, roof and braces share a static mesh. Preserve the open
            // space between the legs for walking underneath.
            root.AddComponent<MeshCollider>().sharedMesh=root.GetComponent<MeshFilter>().sharedMesh;
            StartBatch("Copper wind arrow",Vector3.zero,0);
            vane=root.transform;
            vane.SetParent(frame,false);
            vane.localPosition=Y*11.48f;
            Rod(-X*.92f,X*.9f,.033f,Bronze);
            Frustum(X*.74f,X*1.15f,.174f,.008f,Cream,8);
            for(int i=0;i<3;i++)
                for(int s=-1;s<=1;s+=2)
                    Beam(new(-.53f-.19f*i,.098f*s,0),new(.15f,.26f,.044f),Red,Quaternion.Euler(0,0,s*34));
            Rod(-Y*.1f,Y*.1f,.104f,Bronze);
            Solid(new(.06f,0,0),new(2.22f,.27f,.105f));
            Flush();
            ReleaseBuffers();
        }
        void Update()
        {
            if(vane) vane.localRotation=Quaternion.Euler(0,19+21*Sin(Time.time*.46f)+4*Sin(Time.time*1.36f),0);
        }

        void Solid(Vector3 c,Vector3 size)
        {
            var b=root.AddComponent<BoxCollider>();
            b.center=c; b.size=size;
        }
        void Rod(Vector3 a,Vector3 b,float r,Color tint,int n=12)=>Frustum(a,b,r,r,tint,n);
        void Frustum(Vector3 a,Vector3 b,float r,float end,Color tint,int n)
        {
            var q=Quaternion.FromToRotation(Y,b-a);
            int first=vertices.Count;
            for(int i=0;i<=n;i++)
            {
                float t=(float)i/n;
                Vector3 v=q*Radial(2*PI*t);
                Point(a+v*r,tint,t,0); Point(b+v*end,tint,t,1);
                int j=first+2*i;
                if(i>0) Quad(j-2,j-1,j+1,j);
                if(i>1)
                {
                    indices.Add(first);indices.Add(j-2);indices.Add(j);
                    indices.Add(first+1);indices.Add(j+1);indices.Add(j-1);
                }
            }
        }
        void Timber(Vector3 a,Vector3 b,float w,Color color)
        {
            Beam((a+b)*.5f,new(w,w,(a-b).magnitude),color,Quaternion.LookRotation(b-a,X));
        }
        void Supports()
        {
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,i*90,0);
                var v=q*(X+Z);
                var foot=v*1.61f;
                var head=v*1.33f+Y*6.85f;
                Beam(foot+Y*.17f,new(.66f,.4f,.66f),Stone);
                Beam(foot+Y*.425f,new(.49f,.14f,.49f),Iron);
                Timber(foot+Y*.42f,head,.33f,Pine);
                Solid(foot+Y*.21f,new(.66f,.44f,.66f));
                Solid(v*1.5f+Y*3.54f,new(.51f,6.38f,.51f));
                for(int j=0;j<3;j++)
                {
                    var center=Vector3.Lerp(foot,head,.105f+.398f*j);
                    Beam(center,new(.405f,.16f,.405f),Iron);
                    Rod(center+q*Z*.19f,center+q*Z*.243f,.056f,Bronze,8);
                    Rod(center+q*X*.19f,center+q*X*.243f,.056f,Bronze,8);
                }
                Beam(q*new Vector3(0,3.45f,1.47f),new(2.92f,.19f,.18f),Pine,q);
                Beam(q*new Vector3(0,6.68f,1.38f),new(3.91f,.29f,.28f),Pine,q);
                for(int s=-1;s<=1;s+=2)
                {
                    Timber(q*new Vector3(s*1.46f,3.51f,1.46f),q*new Vector3(-s*1.32f,6.57f,1.34f),.092f,Iron);
                    Timber(q*new Vector3(s*1.4f,5.57f,1.38f),q*new Vector3(s*.47f,6.56f,1.38f),.15f,Oak);
                }
                Rod(q*new Vector3(0,5,1.32f),q*new Vector3(0,5,1.53f),.105f,Bronze);
            }
            for(int i=-9;i<=9;i++)
                Beam(new(i*.22f,6.89f,0),new(.216f,.15f,4.18f),Shade(Oak,.83f+.14f*Sin(i*45)));
            Solid(Y*6.89f,new(4.18f,.15f,4.18f));
        }
        void Tank()
        {
            Rod(Y*6.96f,Y*9.94f,1.61f,Iron,64);
            for(int i=0;i<52;i++)
            {
                float a=i*360f/52;
                var q=Quaternion.Euler(0,a,0);
                Beam(q*Z*1.65f+Y*8.46f,new(.197f,.128f,2.98f),Shade(Oak,.83f+.16f*Sin(i*47)),q*Quaternion.Euler(90,0,0));
            }
            foreach(float h in new[]{7.08f,7.56f,8.08f,9.22f,9.84f})
            {
                Rod(Y*(h-.059f),Y*(h+.059f),1.744f,Iron,64);
                for(int i=0;i<16;i++)
                {
                    var v=Radial(PI*i/8);
                    Rod(Y*h+v*1.73f,Y*h+v*1.788f,.034f,Bronze,8);
                }
            }
            // Enamel sunrise badges on the four compass faces.
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,90*i,0);
                Vector3 c=Y*8.65f+q*Z*1.74f, x=q*X, z=q*Z;
                Rod(c-z*.09f,c,.536f,Bronze,48);
                Rod(c,c+z*.02f,.502f,Cream,48);
                Rod(c+z*.02f,c+z*.03f,.458f,Teal,48);
                c+=z*.04f;
                Rod(c-z*.016f,c,.19f,Cream,36);
                for(int j=0;j<=8;j++)
                {
                    var v=q*new Vector3(Cos(j*PI/8),Sin(j*PI/8),0);
                    Rod(c+v*.24f,c+v*(j%2==0?.39f:.33f),.022f,Cream,8);
                }
                for(int j=0;j<3;j++)
                {
                    var line=c+z*.01f-Y*(.09f+j*.105f);
                    var width=x*(.38f-.061f*j);
                    Rod(line-width,line+width,.032f,Cream,8);
                }
            }
            Rod(Y*9.96f,Y*10.08f,2.04f,Bronze,64);
            Frustum(Y*10.08f,Y*10.99f,2.03f,.16f,Teal,64);
            for(int i=0;i<24;i++)
            {
                var v=Radial(PI*i/12);
                Rod(v*2.03f+Y*10.09f,v*.16f+Y*11,.026f,Shade(Teal,1.5f),8);
            }
            Frustum(Y*10.9f,Y*11.14f,.38f,.096f,Bronze,32);
            Rod(Y*11.11f,Y*11.72f,.046f,Iron);
            Frustum(Y*11.71f,Y*11.83f,.09f,0,Cream,12);
            // Twin rails leave an opening for the ladder on the approach side.
            for(int i=0;i<4;i++)
            {
                var q=Quaternion.Euler(0,90*i,0);
                Rod(q*new Vector3(1.96f,6.92f,1.96f),q*new Vector3(1.96f,7.85f,1.96f),.052f,Iron);
                foreach(float h in new[]{7.35f,7.81f})
                    for(int s=-1;s<=1;s+=2)
                        Rod(q*new Vector3(s*1.96f,h,1.96f),q*new Vector3(s*(i==0?.39f:0),h,1.96f),.032f,Bronze);
            }
        }
        void Service()
        {
            for(int s=-1;s<=1;s+=2)
            {
                Rod(new(s*.39f,.02f,2.16f),new(s*.39f,7.86f,2.16f),.054f,Iron);
                Rod(new(s*.39f,-.025f,2.16f),new(s*.39f,.12f,2.16f),.1f,Bronze);
                foreach(float h in new[]{6.9f,7.35f,7.81f})
                    Rod(new(s*.39f,h,1.96f),new(s*.39f,h,2.16f),.044f,Iron);
            }
            for(int i=0;i<20;i++)
            {
                float y=.32f+i*.343f;
                Rod(new(-.41f,y,2.16f),new(.41f,y,2.16f),.032f,Bronze);
            }
            Solid(new(0,3.9f,2.16f),new(.86f,7.8f,.1f));
            Vector3 p=new(1.28f,0,-.53f);
            Rod(p,p+Y*6.89f,.156f,Teal,24);
            Solid(p+Y*3.45f,new(.41f,6.9f,.41f));
            foreach(float h in new[]{.17f,.96f,1.61f,3.46f,5.82f,6.71f})
                Rod(p+Y*(h-.052f),p+Y*(h+.052f),.211f,Bronze,24);
            p+=Y*1.29f;
            Rod(p,p+X*.53f,.085f,Iron);
            Solid(p+X*.34f,new(.52f,.58f,.56f));
            for(int i=0;i<24;i++)
            {
                var a=Quaternion.Euler(0,0,90)*Radial(i*PI/12);
                var b=Quaternion.Euler(0,0,90)*Radial((i+1)*PI/12);
                Vector3 c=p+X*.45f;
                Rod(c+a*.256f,c+b*.256f,.034f,Red);
                if(i%6==0) Rod(c,c+a*.25f,.023f,Red);
            }
            Rod(p+X*.48f,p+X*.56f,.059f,Cream,6);
        }
    }
}
