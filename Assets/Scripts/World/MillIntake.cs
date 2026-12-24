using UnityEngine;
using static UnityEngine.Mathf;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        readonly Transform[] incoming=new Transform[3];
        const float Lead=1.1f;
        float leadLeft;
        static Vector3 Spine(float u)
        {
            float bend=SmoothStep(0,1,InverseLerp(.06f,.82f,u));
            return new(-3.15f+2.27f*u,.92f+.535f*bend,.478f*bend);
        }
        static Vector3 Axis(float u)=>(Spine(u+.001f)-Spine(u-.001f)).normalized;

        // Every ring, mounting rod and load follows the same centreline.
        static Vector3 Wall(float u,float angle,float r)
        {
            var side=Vector3.Cross(Axis(u),Vector3.up).normalized;
            var up=Vector3.Cross(side,Axis(u));
            return Spine(u)+r*(up*Cos(angle)+side*Sin(angle));
        }

        void BuildIntake(Material green,Material iron,Material brass)
        {
            const float first=.085f,last=.804f;
            var frame=Group(inlinePress,"Intake sight");
            var shell=new FarmCraft();
            var ends=new FarmCraft();
            var seats=new FarmCraft();
            var cage=new FarmCraft();
            shell.Tube(56,u=>Spine(Lerp(first,last,u)),.203f,Vector3.up,40);
            ends.Tube(8,u=>Spine(first*u),.203f,Vector3.up,32);
            ends.Tube(12,u=>Spine(Lerp(last,1,u)),.203f,Vector3.up,32);
            for(int sign=-1;sign<=1;sign+=2)
            {
                float edge=sign<0?first:last;
                Vector3 center=Spine(edge),normal=Axis(edge)*sign;
                seats.Tube(3,v=>center+normal*(v-.5f)*.155f,.217f,Vector3.up,40);
                seats.Skin(40,1,(u,v)=>Wall(edge,-sign*u*2*PI,Lerp(.219f,.168f,v))-normal*.075f);
                seats.Skin(40,8,(u,v)=>Wall(edge,-sign*u*2*PI,.168f*(1-Pow(v,6)))+normal*(v*.231f-.076f));
                seats.Skin(40,1,(u,v)=>Wall(edge,sign*u*2*PI,Lerp(.217f,.196f,v))+normal*.077f);
                seats.Tube(40,u=>Wall(edge,2*PI*u,.174f)-normal*.076f,.007f,normal,12);
                cage.Tube(2,v=>center+normal*(v-.5f)*.083f,.252f,Vector3.up,40);
                for(int k=-1;k<=1;k+=2)
                {
                    int face=k;
                    cage.Skin(40,1,(u,v)=>Wall(edge,sign*face*u*2*PI,Lerp(.253f,.216f,v))+normal*(face*.041f));
                    cage.Tube(40,u=>Wall(edge,2*PI*u,.221f)+normal*(face*.065f),.0065f,normal);
                }
                for(int i=0;i<8;i++)
                {
                    var point=Wall(edge,i*PI*.25f,.231f);
                    seats.Tube(1,v=>point+normal*(v-.5f)*.12f,.017f,Vector3.up,6);
                    cage.Tube(1,v=>point+normal*(v-.5f)*.125f,.011f,Vector3.up,10);
                    seats.Skin(6,1,(u,v)=>point-normal*.059f+.017f*(v-1)*(Wall(edge,-sign*u*2*PI,1)-center));
                }
            }
            // An enamel guard protects the rear arc. The clear front still shows
            // the distant landscape at the shoulders of the bend.
            float Along(float v)=>Lerp(first,last,v);
            const float opening=1.18f;
            seats.Skin(24,48,(u,v)=>Wall(Along(v),1.5f*PI+(1-2*u)*opening,.211f));
            ends.Skin(24,48,(u,v)=>Wall(Along(v),1.5f*PI+(2*u-1)*opening,.22f));
            foreach(float side in new[]{-1f,1f})
            {
                float edge=1.5f*PI+side*opening;
                cage.Tube(48,v=>Wall(Along(v),edge,.215f),.012f,Vector3.up,10);
                for(int j=0;j<3;j++)
                {
                    float a=edge-side*(.16f+j*.078f);
                    seats.Tube(48,v=>Wall(Along(v),a,.207f),.0055f,Vector3.up);
                }
            }
            foreach(float angle in new[]{.095f,PI-.095f,1.5f*PI})
                cage.Tube(50,u=>Wall(Lerp(first,last,u),angle,.231f),.0135f,Vector3.up,10);
            FarmCraft.Mount(frame,Remember(shell.Bake("Curved inspection glass")),jarGlass,default);
            FarmCraft.Mount(frame,Remember(ends.Bake("Intake enamel")),green,default);
            FarmCraft.Mount(frame,Remember(seats.Bake("Flange seats")),iron,default);
            FarmCraft.Mount(frame,Remember(cage.Bake("Brass cage")),brass,default);
            var solid=new FarmCraft();
            solid.Tube(24,Spine,.216f,Vector3.up,16);
            frame.gameObject.AddComponent<MeshCollider>().sharedMesh=Remember(solid.Bake("Intake collision"));
            var mesh=flowers[0].GetComponent<MeshFilter>().sharedMesh;
            for(int j=0;j<incoming.Length;j++)
            {
                var item=FarmCraft.Mount(frame,mesh,freshFlower,default);
                item.localScale=Vector3.one*(1.24f-.084f*j);
                incoming[j]=item;
                item.gameObject.SetActive(false);
            }
        }

        void FeedIntake()
        {
            for(int i=0;i<incoming.Length;i++)
            {
                var item=incoming[i];
                float u=(Lead-leadLeft)*1.144f-.063f-i*.155f;
                bool visible=u>0 && u<.91f;
                if(item.gameObject.activeSelf!=visible)item.gameObject.SetActive(visible);
                if(!visible)continue;
                float spin=u*9+i*2.18f;
                item.localPosition=Wall(u,spin,.029f+.012f*Sin(1.58f*spin));
                item.localRotation=Quaternion.FromToRotation(Vector3.right,Axis(u))*Quaternion.Euler(spin*18,30*Sin(spin),90-u*226);
            }
        }
    }
}
