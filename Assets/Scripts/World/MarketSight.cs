using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        const float SightStart=7.36f,SightEnd=10.05f;
        // At most one bypass shipment per second. The tail clears in under two.
        sealed class Shipment
        {
            public float elapsed=-1;
            public bool whole;
            public readonly Transform[] buds=new Transform[3],resin=new Transform[3];
            public Transform[] Cargo=>whole?buds:resin;
        }
        readonly Shipment[] shipments={new(),new(),new()};

        void BuildSight(Transform run,Material iron,Material brass)
        {
            var spool=Group(run,"Delivery sight glass");
            spool.localPosition=new(0,.92f,-60.8f);
            var shell=new FarmCraft();
            var gasket=new FarmCraft();
            var fittings=new FarmCraft();
            Vector3 At(float x,float r,float angle)=>new(x,r*Mathf.Cos(angle),r*Mathf.Sin(angle));
            void Band(FarmCraft mesh,float left,float right,float radius)
                =>mesh.Skin(48,1,(u,v)=>At(Mathf.Lerp(left,right,v),radius,u*2*Mathf.PI));
            Band(shell,SightStart,SightEnd,.202f);
            // Recessed enamel channel behind the glass, with an open top for overhead views.
            gasket.Skin(32,1,(u,v)=>At(Mathf.Lerp(SightStart,SightEnd,v),.187f,5.56f-u*2.76f));
            foreach(float x in new[]{SightStart,SightEnd})
            {
                float sign=x==SightStart?1:-1;
                // Continue the bore into the opaque pipe when viewed along the line.
                gasket.Skin(48,6,(u,v)=>At(x+sign*(.06f-.38f*v),
                    .181f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.71f,1,v))),sign*u*2*Mathf.PI));
                Band(gasket,x-.09f,x+.09f,.212f);
                Band(fittings,x-.057f,x+.057f,.247f);
                foreach(int side in new[]{-1,1})
                {
                    fittings.Skin(48,1,(u,v)=>At(x+.057f*side,Mathf.Lerp(.247f,.155f,v),side*u*2*Mathf.PI));
                    fittings.Tube(48,u=>At(x+.074f*side,.213f,6.283185f*u),.006f,Vector3.right,8);
                }
                for(int i=0;i<8;i++)
                {
                    Vector3 stud=At(x,.228f,i*Mathf.PI/4);
                    gasket.Tube(1,v=>stud+Vector3.right*(.055f+.025f*v)*sign,.016f,Vector3.up,6);
                    fittings.Tube(1,v=>stud+Vector3.right*(.079f+.004f*v)*sign,.011f,Vector3.up,12);
                }
            }
            foreach(float angle in new[]{.13f,3.01f,4.71f})
                fittings.Tube(2,v=>At(Mathf.Lerp(SightStart,SightEnd,v),.228f,angle),.013f,Vector3.up,12);
            FarmCraft.Mount(spool,Remember(shell.Bake("Borosilicate")),jarGlass,default);
            FarmCraft.Mount(spool,Remember(gasket.Bake("Cradle and seals")),iron,default);
            FarmCraft.Mount(spool,Remember(fittings.Bake("Tie rods and unions")),brass,default);
            var hit=spool.gameObject.AddComponent<BoxCollider>();
            hit.center=Vector3.right*((SightStart+SightEnd)*.5f);
            hit.size=new(SightEnd-SightStart,.49f,.44f);
            var mesh=flowers[0].GetComponent<MeshFilter>().sharedMesh;
            var honey=Keep(AmberFinish.Create(.55f));
            // A rounded leading edge and a viscous tail riding low in the bore.
            var bead=new FarmCraft();
            bead.Skin(28,28,(u,v)=>{
                float x=-Mathf.Cos(v*Mathf.PI);
                float r=.49f*Mathf.Sin(v*Mathf.PI)*(.89f+.31f*x);
                Vector3 q=At(.5f*x,r,6.283185f*u);
                q.y-=.43f-r;
                q.z+=.043f*Mathf.Sin(x*4);
                return q;
            });
            var dropMesh=Remember(bead.Bake("Amber flow"));
            foreach(var load in shipments)
                for(int i=0;i<3;i++)
                {
                    load.buds[i]=FarmCraft.Mount(spool,mesh,freshFlower,default);
                    load.resin[i]=FarmCraft.Mount(spool,dropMesh,honey,default);
                    load.buds[i].gameObject.SetActive(false);
                    load.resin[i].gameObject.SetActive(false);
                }
        }

        void SendThroughSight(bool whole)
        {
            foreach(var load in shipments)
                if(load.elapsed<0)
                {
                    load.whole=whole;
                    load.elapsed=0;
                    return;
                }
        }

        void TickSight(float dt)
        {
            foreach(var load in shipments)
            {
                if(load.elapsed<0)continue;
                load.elapsed+=dt;
                for(int i=0;i<3;i++)
                {
                    var item=load.Cargo[i];
                    float t=load.elapsed-i*(load.whole?.155f:.16f);
                    float x=SightStart-.255f+2.32f*t;
                    bool visible=t>=0 && x<SightEnd+.255f;
                    if(item.gameObject.activeSelf!=visible)item.gameObject.SetActive(visible);
                    if(!visible)continue;
                    float phase=t*12+i*2.4f;
                    if(load.whole)
                    {
                        item.localPosition=new(x,-.025f+.035f*Mathf.Sin(phase),.023f*Mathf.Cos(phase));
                        item.localRotation=Quaternion.Euler(t*194+i*60,12*Mathf.Sin(phase),90+t*42);
                        item.localScale=Vector3.one*(1.22f-.09f*i);
                    }
                    else
                    {
                        float size=i==0?.24f:i==1?.14f:.074f;
                        float swell=1+.08f*Mathf.Sin(phase);
                        item.localPosition=new(x,-.17f+size*.5f*swell,.012f*Mathf.Cos(phase));
                        item.localScale=new(size*1.88f/swell,size*swell,size);
                    }
                }
                if(load.elapsed>=1.8f)load.elapsed=-1;
            }
        }
    }
}
