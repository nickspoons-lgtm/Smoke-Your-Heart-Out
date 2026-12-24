using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        const float BranchX=10.45f,RunLength=4.30f,Radius=.37f;
        const float BendStart=RunLength-Radius,BendEnd=BendStart+Radius*Mathf.PI*.5f;
        const float EndOfLift=BendEnd+1.095f;
        // Distance along the pipe, in the sight glass local coordinates.
        static Vector3 StoreRoute(float s)
        {
            if(s<=BendStart)return new(BranchX,0,s);
            if(s<BendEnd)
            {
                float a=(s-BendStart)/Radius;
                return new(BranchX,Radius*(1-Mathf.Cos(a)),BendStart+Radius*Mathf.Sin(a));
            }
            return new(BranchX,Radius+s-BendEnd,RunLength);
        }

        void BuildStoreFeed(Transform run,FarmCraft pipe,FarmCraft rims,Material iron,Material brass)
        {
            var start=new Vector3(0,.92f,-60.8f);
            Vector3 Point(float s)=>start+StoreRoute(s);
            var cap=new FarmCraft();
            void Cuff(Vector3 p,Vector3 axis,Vector3 guide,float radius=.253f)
            {
                Vector3 side=Vector3.Cross(axis,guide);
                Vector3 Radial(float a)=>guide*Mathf.Cos(a)+side*Mathf.Sin(a);
                rims.Tube(1,u=>p+axis*(u-.5f)*.094f,radius,guide,36);
                foreach(int sign in new[]{-1,1})
                {
                    rims.Skin(36,1,(u,v)=>p+axis*(.047f*sign)+Radial(sign*u*6.283185f)*Mathf.Lerp(radius,.176f,v));
                    cap.Tube(1,u=>p+axis*sign*(.047f+.023f*u),.212f,guide,36);
                    for(int i=0;i<8;i++)
                    {
                        Vector3 anchor=p+Radial(i*Mathf.PI*.25f)*(radius-.024f);
                        cap.Tube(1,u=>anchor+axis*sign*(.046f+u*.026f),.016f,guide,6);
                    }
                }
            }
            // In plan the straight outlet serves the resin shelf. Whole flower turns
            // toward the shop front before it rises to the upper intake.
            pipe.Tube(1,u=>Point(.59f*u),.203f,Vector3.right,36);
            Cuff(Point(.301f),Vector3.forward,Vector3.right);
            pipe.Tube(1,u=>Point(Mathf.Lerp(3.76f,BendStart,u)),.203f,Vector3.right,36);
            pipe.Tube(24,u=>Point(Mathf.Lerp(BendStart,BendEnd,u)),.203f,Vector3.right,36);
            pipe.Tube(1,u=>Point(BendEnd+.118f*u),.203f,Vector3.right,36);
            var tangent=new Vector3(.60f,0,-.65f).normalized;
            var upper=start+new Vector3(BranchX,1.74f-Radius,RunLength);
            pipe.Tube(1,u=>upper-Vector3.up*(.139f*u),.203f,Vector3.right,36);
            pipe.Tube(24,u=>{
                float a=u*Mathf.PI*.5f;
                return upper+Radius*(Vector3.up*Mathf.Sin(a)+tangent*(1-Mathf.Cos(a)));
            },.203f,Vector3.Cross(tangent,Vector3.up),36);
            var corner=upper+Vector3.up*Radius;
            pipe.Tube(1,u=>corner+tangent*Mathf.Lerp(Radius,.94f,u),.203f,Vector3.up,36);
            Cuff(corner+tangent*.444f,tangent,Vector3.up);
            // Back plates sit flush with the weatherboards even at the angled penetration.
            foreach(var socket in new Vector3[]{new(11.025f,.92f,-60.8f),new(11.025f,2.66f,-57.15f)})
            {
                RoundedPart(run,"Cast wall socket",socket,new(.16f,.804f,.951f),iron);
                foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                    PrimitivePart(run,PrimitiveType.Cylinder,"Anchor",socket+new Vector3(-.089f,y*.321f,z*.39f),
                        new(.071f,.021f,.071f),brass).localRotation=Quaternion.Euler(0,0,90);
            }
            void Window(float from,float to,Vector3 axis)
            {
                Vector3 left=Point(from),right=Point(to);
                var glass=new FarmCraft();
                glass.Tube(1,u=>Vector3.Lerp(left,right,u),.203f,Vector3.right,40);
                FarmCraft.Mount(run,Remember(glass.Bake("Borosilicate intake")),jarGlass,default);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 end=sign<0?left:right;
                    Cuff(end,axis,Vector3.right);
                    // A short recessed bore hides the one-sided elbow from oblique views.
                    cap.Skin(40,6,(u,v)=>{
                        float a=sign*6.283185f*u;
                        Vector3 radial=Vector3.right*Mathf.Cos(a)+Vector3.Cross(axis,Vector3.right)*Mathf.Sin(a);
                        float aperture=.178f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,v)));
                        return end+axis*sign*(v*.28f-.05f)+radial*aperture;
                    },true);
                }
                Vector3 cross=Vector3.Cross(axis,Vector3.right);
                // Keep the shop wall out of the line of sight behind the moving crop.
                cap.Skin(24,1,(u,v)=>{
                    float a=(.5f-u)*2.82f;
                    return Vector3.Lerp(left,right,v)+.186f*(Vector3.right*Mathf.Cos(a)+cross*Mathf.Sin(a));
                });
                foreach(int sign in new[]{-1,1})
                    rims.Tube(1,u=>Vector3.Lerp(left,right,u)+cross*(sign*.228f),.011f,Vector3.right,10);
            }
            Window(.59f,3.76f,Vector3.forward);
            Window(BendEnd+.118f,BendEnd+.861f,Vector3.up);
            FarmCraft.Mount(run,Remember(cap.Bake("Intake seals")),iron,default);
        }
    }
}
