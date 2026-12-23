using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class RollingBench
    {
        float crank;
        // Turn a closed profile about the shaft, giving the lip a rolled highlight.
        void Rim(Vector3 center,float radius,float depth,float bead,Color color)
        {
            int first=vertices.Count;
            const int facets=12;
            for(int i=0;i<=64;i++)
            for(int j=0;j<=facets;j++)
            {
                float u=i/64f,v=j/(float)facets;
                var spoke=new Vector3(Cos(2*PI*u),Sin(2*PI*u),0);
                Point(center+spoke*(radius+bead*Cos(2*PI*v))+Z*(depth*Sin(2*PI*v)),color,u,v);
                if(i==0 || j==0)continue;
                int k=first+i*(facets+1)+j;
                Quad(k-facets-2,k-1,k,k-facets-1);
            }
        }

        void Flywheel()
        {
            Rim(default,.201f,.036f,.021f,Brass);
            Rim(Z*.028f,.201f,.011f,.014f,Jade);
            Rim(Z*.038f,.201f,.004f,.004f,Ivory);
            for(int i=0;i<6;i++)
            {
                float angle=i*60;
                int first=vertices.Count;
                for(int j=0;j<=18;j++)
                {
                    float v=j/18f;
                    var turn=Quaternion.Euler(0,0,angle+26*Sin(PI*v)*v);
                    var center=turn*Y*Lerp(.037f,.201f,v);
                    float radius=.012f+.013f*Pow(Abs(2*v-1),3);
                    for(int k=0;k<=12;k++)
                    {
                        float u=k/12f;
                        Point(center+turn*X*(radius*Cos(2*PI*u))+Z*(.017f*Sin(2*PI*u)),Brass,u,v);
                        if(j==0 || k==0)continue;
                        int n=first+j*13+k;
                        Quad(n-14,n-1,n,n-13);
                    }
                }
                var stud=Quaternion.Euler(0,0,angle)*Y*.202f;
                Wheel(stud+Z*.043f,.009f,.012f,Nickel);
            }
            Wheel(default,.064f,.094f,Red);
            Rim(.048f*Z,.048f,.007f,.007f,Brass);
            Axis(.046f*Z,.068f*Z,.035f,Brass,6);
            Wheel(.069f*Z,.016f,.006f,Dark);
            var pin=Y*.18f;
            Wheel(pin+Z*.051f,.029f,.057f,Brass);
            Axis(pin+.074f*Z,pin+.16f*Z,.019f,Rubber,24,.024f);
            Rim(pin+.155f*Z,.02f,.006f,.006f,Brass);
            Wheel(pin+.164f*Z,.017f,.007f,Nickel);
        }

        // The continuous web follows the spool tangent and curls over the feed drum.
        void ThreadPaper()
        {
            var cotton=new Color(.972f,.93f,.79f,.17f);
            int start=vertices.Count;
            for(int i=0;i<=40;i++)
            {
                float t=i/40f;
                Vector3 top=new(.061f,1.735f,-.057f);
                Vector3 guide=new(.061f,1.542f,.134f);
                Vector3 end=new(.061f,1.361f,.178f);
                Vector3 p=Vector3.Lerp(Vector3.Lerp(top,guide,t),Vector3.Lerp(guide,end,t),t);
                for(int j=0;j<2;j++)Point(p+X*((j-.5f)*.591f),cotton,j,t);
                if(i==0)continue;
                int k=start+2*i;
                Quad(k-2,k,k+1,k-1);
            }
        }

        void Trim()
        {
            for(int s=-1;s<=1;s+=2)
            {
                float x=.083f+.335f*s;
                Wheel(new(x,1.337f,.304f),.032f,.018f,Dark);
                Rim(new(x,1.337f,.315f),.026f,.004f,.004f,Brass);
                Wheel(new(x,1.337f,.32f),.012f,.013f,Nickel);
                Beam(new(x,1.185f,.308f),new(.012f,.163f,.012f),Ivory);
                Wheel(new(s*.64f,.667f,.46f),.017f,.014f,Brass);
                Wheel(new(s*.64f,.667f,.469f),.007f,.009f,Dark);
                Beam(new(.083f,1.073f+s*.017f,.537f),new(.648f,.005f,.005f),Dark);
                Beam(new(s*.711f,.966f,.361f),new(.021f,.069f,.024f),Brass);
                Wheel(new(s*.711f,.968f,.375f),.007f,.01f,Nickel);
                Axis(new(s*.668f,.925f,.279f),new(s*.668f,.961f,.279f),.06f,Rubber);
            }
            Beam(new(0,.96f,.369f),new(1.38f,.008f,.008f),Brass);
            for(int i=0;i<5;i++)
                Rim(new(.572f,1.245f,.15f+i*.022f),.149f,.005f,.007f,Dark);
            for(int j=0;j<2;j++)
                Rim(new(-.515f,1.25f,.06f+j*.113f),.185f,.012f,.006f,Brass);
        }
    }
}
