using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        const float SightStart=7.36f,SightEnd=10.05f;
        // Whole flower can arrive once a second. A press stroke lasts 3.25 s,
        // so its continuous resin stream clears the window before the next stroke.
        const float BudSpeed=2.32f;
        const float FlowLength=1.14f,FlowSpeed=1.92f;
        Material flowingAmber,deliveryGlass;
        float wakeFront=-1;
        static readonly int FrontId=Shader.PropertyToID("_Front");
        Transform ribbon;
        float travel=-1;
        sealed class Shipment
        {
            public float elapsed=-1;
            public readonly Transform[] buds=new Transform[3];
        }
        // Four seconds of travel at one dispatch per second plus a spare for the last bud.
        readonly Shipment[] shipments={new(),new(),new(),new(),new()};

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
            deliveryGlass=Keep(new Material(Resources.Load<Shader>("MillWindow")));
            FarmCraft.Mount(spool,Remember(shell.Bake("Borosilicate")),deliveryGlass,default);
            FarmCraft.Mount(spool,Remember(gasket.Bake("Cradle and seals")),iron,default);
            FarmCraft.Mount(spool,Remember(fittings.Bake("Tie rods and unions")),brass,default);
            var hit=spool.gameObject.AddComponent<BoxCollider>();
            hit.center=Vector3.right*((SightStart+SightEnd)*.5f);
            hit.size=new(SightEnd-SightStart,.49f,.44f);
            var mesh=flowers[0].GetComponent<MeshFilter>().sharedMesh;
            // UV.x goes around the pipe, UV.y from the trailing film to the leading cap.
            // The mesh bounds include the shader displacement, including the tail.
            flowingAmber=Keep(new Material(Resources.Load<Shader>("MillFlow")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/AmberResin")
            });
            flowingAmber.SetFloat("_Length",FlowLength);
            var tube=new FarmCraft();
            tube.Skin(36,96,(u,v)=>At(FlowLength*(v-1),.184f,u*2*Mathf.PI));
            ribbon=FarmCraft.Mount(spool,Remember(tube.Bake("Flowing resin")),flowingAmber,default);
            ribbon.gameObject.SetActive(false);
            foreach(var load in shipments)
                for(int i=0;i<3;i++)
                {
                    load.buds[i]=FarmCraft.Mount(spool,mesh,freshFlower,default);
                    load.buds[i].gameObject.SetActive(false);
                }
        }

        StrainLot directLot;
        int directCount;
        MaterialPropertyBlock flowerInk;
        void ShadeFlower(Transform item,int grade)
        {
            flowerInk??=new MaterialPropertyBlock();
            flowerInk.SetColor("_StrainInk",StrainLot.Color(grade));
            item.GetComponent<Renderer>().SetPropertyBlock(flowerInk);
        }
        void SendThroughSight(bool whole)
        {
            if(!whole)
            {
                var tint=StrainLot.Color(loadGrade);
                flowingAmber.SetColor("_StrainInk",tint);
                deliveryGlass.SetColor("_StrainInk",tint);
                travel=0;
                return;
            }
            foreach(var load in shipments)
                if(load.elapsed<0)
                {
                    for(int i=0;i<load.buds.Length;i++)
                        ShadeFlower(load.buds[i],directCount>0?directLot.At(i*(directCount-1)/2):loadGrade);
                    load.elapsed=0;
                    break;
                }
            directCount=0;
        }

        void TickSight(float dt)
        {
            if(travel>=0)
            {
                travel+=dt*FlowSpeed;
                float front=SightStart-.15f+travel;
                wakeFront=front;
                bool visible=front<SightEnd+FlowLength+.13f;
                if(ribbon.gameObject.activeSelf!=visible)ribbon.gameObject.SetActive(visible);
                if(!visible)travel=-1;
                else
                {
                    ribbon.localPosition=Vector3.right*front;
                    flowingAmber.SetFloat("_Travel",travel);
                }
            }
            else if(wakeFront>=0)wakeFront+=dt*FlowSpeed;
            if(wakeFront>=0)
            {
                if(wakeFront>SightEnd+2.5f)wakeFront=-1;
                deliveryGlass.SetFloat(FrontId,wakeFront);
            }
            foreach(var load in shipments)
            {
                if(load.elapsed<0)continue;
                load.elapsed+=dt;
                for(int i=0;i<3;i++)
                {
                    var item=load.buds[i];
                    float t=load.elapsed-i*.155f;
                    float x=SightStart-.255f+BudSpeed*t;
                    float along=x-BranchX;
                    bool visible=t>=0 && along<EndOfLift;
                    if(item.gameObject.activeSelf!=visible)item.gameObject.SetActive(visible);
                    if(!visible)continue;
                    float phase=t*12+i*2.4f;
                    Vector3 path=along<0 ? Vector3.right*x : StoreRoute(along);
                    item.localPosition=path+new Vector3(.014f*Mathf.Sin(phase*.8f),-.025f+.035f*Mathf.Sin(phase),.023f*Mathf.Cos(phase));
                    item.localRotation=Quaternion.Euler(t*194+i*60,12*Mathf.Sin(phase),90+t*42);
                    item.localScale=Vector3.one*(1.22f-.09f*i);
                }
                if((load.elapsed-.31f)*BudSpeed+SightStart-.255f>=BranchX+EndOfLift)load.elapsed=-1;
            }
        }
    }
}
