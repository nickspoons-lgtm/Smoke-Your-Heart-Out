using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class BarnStore
    {
        TextMesh priceFlag;
        Transform tillCrank;
        float saleTime=-1, idleType;
        int pendingCost;

        internal void RingSale(int cost)
        {
            if(cost>0)pendingCost=cost;
        }

        void AdvanceRegister(GameManager game)
        {
            if(!tillCrank || game.Paused || game.HUD.ShopOpen)return;
            if(pendingCost>0)
            {
                priceFlag.text=pendingCost.ToString("N0");
                priceFlag.characterSize=idleType;
                priceFlag.characterSize*=Min(1,.415f/Max(.01f,priceFlag.GetComponent<Renderer>().localBounds.size.x));
                pendingCost=0;
                saleTime=0;
            }
            if(saleTime<0)return;
            saleTime+=Time.deltaTime;
            float turn=SmoothStep(0,1,saleTime/.89f);
            tillCrank.localRotation=Quaternion.Euler(-360*turn,0,0);
            float lift=SmoothStep(0,1,saleTime/.23f)*(1-SmoothStep(0,1,(saleTime-3)/.23f));
            priceFlag.transform.localScale=new(1,lift,1);
            if(saleTime>=3.23f)
            {
                priceFlag.characterSize=idleType;
                priceFlag.text="VIBES";
                priceFlag.transform.localScale=Vector3.one;
                saleTime=-1;
            }
        }

        void BuildRegister()
        {
            const float x=-1.75f;
            FarmCraft green=new(),hardware=new(),black=new(),iron=new(),handle=new();
            var lip=new FarmCraft();
            lip.Skin(1,20,(u,v)=>{
                float angle=PI*(v-.5f);
                return new(5.64f*(u-.5f),1.065f+.073f*Sin(angle),-.405f+.053f*Cos(angle));
            });
            for(int side=-1;side<=1;side+=2)
                lip.Skin(1,20,(u,v)=>{
                    float angle=PI*(v-.5f);
                    return new(2.82f*side,1.065f+.073f*Sin(angle),-.405f+.053f*Cos(angle)*u);
                },side>0);
            var edge=lip.Bake("Bullnose counter edge");
            var oak=FarmWorld.PbrMat(new(.85f,.63f,.46f),"farm_wood",.14f,0,new(3.48f,.16f));
            oak.shader=Resources.Load<Shader>("BarnLight");
            FarmCraft.Mount(transform,edge,oak,default);
            owned.Add(oak);owned.Add(edge);
            // Horizontal rings define the continuous cast shell. Duplicate narrow
            // shoulders around each bead to keep the flat faces out of the bevel.
            void Cast(FarmCraft part,float z,params Vector3[] profile)
            {
                part.Skin(64,profile.Length-1,(u,v)=>{
                    Vector3 ring=profile[RoundToInt(v*(profile.Length-1))];
                    float angle=u*PI*2;
                    float Round(float t)=>Sign(t)*Pow(Abs(t),.27f);
                    return new(x+ring.x*Round(Sin(angle)),ring.y,z-ring.z*Round(Cos(angle)));
                },true);
            }
            Cast(black,-.96f,new(.395f,1.138f,.395f),new(.427f,1.154f,.413f),
                new(.426f,1.18f,.412f),new(.41f,1.19f,.399f));
            Cast(hardware,-.96f,new(.418f,1.177f,.407f),new(.428f,1.19f,.417f),
                new(.426f,1.202f,.415f),new(.401f,1.216f,.39f));
            Cast(green,-.96f,new(.402f,1.209f,.39f),new(.4f,1.22f,.389f),
                new(.4f,1.314f,.389f),new(.40f,1.325f,.389f));
            Cast(hardware,-.96f,new(.402f,1.308f,.39f),new(.414f,1.32f,.4f),
                new(.413f,1.337f,.399f),new(.4f,1.346f,.385f),new(0,1.346f,0));
            Cast(green,-.816f,new(.389f,1.34f,.254f),new(.37f,1.37f,.234f),
                new(.359f,1.415f,.225f),new(.356f,1.556f,.221f),
                new(.341f,1.614f,.212f),new(.313f,1.653f,.183f),
                new(.266f,1.679f,.157f),new(0,1.683f,0));
            Cast(hardware,-.816f,new(.37f,1.369f,.234f),new(.378f,1.38f,.238f),new(.365f,1.392f,.23f));
            Cast(hardware,-.816f,new(.354f,1.57f,.22f),new(.358f,1.581f,.224f),new(.35f,1.591f,.218f));
            Cast(hardware,-.8f,new(.263f,1.648f,.109f),new(.302f,1.667f,.119f),
                new(.297f,1.689f,.115f),new(.29f,1.811f,.113f),
                new(.275f,1.844f,.092f),new(.212f,1.864f,.075f),new(0,1.874f,0));
            Cast(black,-.8f,new(.264f,1.687f,.112f),new(.269f,1.698f,.122f),
                new(.268f,1.804f,.121f),new(.253f,1.815f,.114f));
            priceFlag=Label("VIBES",new(x,1.75f,-.67f),.368f);
            idleType=priceFlag.characterSize;
            // Key stems and porcelain buttons face the clerk.
            ink.Timber(new(x,1.39f,-1.166f),new(.666f,.068f,.36f),0,-22);
            for(int i=0;i<8;i++)for(int j=0;j<3;j++)
            {
                Vector3 key=new(x-.27f+i*.077f,1.421f+j*.039f,-1.278f+j*.094f);
                hardware.Tube(1,t=>key+Vector3.up*(t*.047f-.012f),.014f,Vector3.forward);
                cream.Timber(key+Vector3.up*.04f,new(.054f,.022f,.054f),0,-22);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<5;i++)
                {
                    float k=x+s*(.125f+i*.037f);
                    black.Tube(3,t=>new(k,1.472f+(t-.5f)*(.132f-.012f*i),-.593f-.0013f*i),.009f,Vector3.forward);
                }
                hardware.Tube(3,t=>new(x+s*(.332f+.069f*t),1.49f,-.825f),.063f,Vector3.up,24);
                hardware.Tube(12,t=>new(x+s*.19f,1.231f+.06f*t,-.564f),.007f,Vector3.forward);
            }
            Vector3 pivot=new(x-.405f,1.49f,-.825f);
            handle.Tube(12,t=>new(-.018f*t,.129f*t,.05f*Sin(t*PI)),.014f,Vector3.right);
            handle.Tube(14,t=>new(-.018f-.117f*t,.129f,0),.022f,Vector3.up,16);
            for(int i=-3;i<=3;i++)if(Abs(i)>1)
            {
                float center=i*.758f;
                iron.Tube(16,t=>new(center+(t-.5f)*.207f,.663f-.063f*Sin(t*PI),-.384f+.083f*Sin(t*PI)),.013f,Vector3.up);
                for(int s=-1;s<=1;s+=2)
                    iron.Tube(1,t=>new(center+s*.1035f,.663f,-.384f+.022f*t),.031f,Vector3.up,16);
            }
            // Painted wheat sprig on the pressed steel front.
            cream.Timber(new(x,1.464f,-.588f),new(.005f,.121f,.004f));
            for(int j=0;j<3;j++)for(int s=-1;s<=1;s+=2)
                cream.Timber(new(x+s*.018f,1.45f+.032f*j,-.586f),new(.014f,.041f,.006f),-s*49);
            cream.Timber(new(x,1.539f,-.586f),new(.014f,.034f,.006f));
            // Close the bindings around the page blocks and wrap the gilding
            // over the spine so the bands stay continuous from either aisle.
            var covers=new TimberBatch{PaneUV=true};
            var bindings=new FarmCraft();
            for(int i=0;i<4;i++)
            {
                float yaw=9*Sin(i*1.7f)+3;
                var turn=Quaternion.Euler(0,yaw,0);
                Vector3 Book(float a,float b,float c)=>new Vector3(1.68f+.023f*Sin(i*4),1.192f+i*.108f,-.872f)
                    +turn*new Vector3(a,b,c);
                Vector3 Spine(float a,float t,float r)=>Book(a,-r*Cos(t*PI),.172f+r*Sin(t*PI));
                page.Timber(Book(0,0,-.012f),new(.555f,.078f,.356f),0,0,yaw);
                for(int s=-1;s<=1;s+=2)
                {
                    covers.Timber(Book(0,.046f*s,-.019f),new(.59f,.016f,.389f),0,0,yaw);
                    for(int j=0;j<2;j++)
                    {
                        float a=s*(.198f+j*.041f);
                        hardware.Skin(1,14,(u,v)=>Spine(a+.013f*u,v,.056f));
                    }
                    gold.Timber(Book(s*.251f,.055f,-.019f),new(.003f,.003f,.314f),0,0,yaw);
                    gold.Timber(Book(0,.055f,-.019f+s*.156f),new(.504f,.003f,.003f),0,0,yaw);
                }
                bindings.Skin(1,16,(u,v)=>Spine(.59f*(u-.5f),v,.054f));
                black.Skin(1,8,(u,v)=>Spine(.28f*(u-.5f),.31f+.38f*v,.055f));
                for(int j=0;j<2;j++)
                    hardware.Skin(1,1,(u,v)=>Spine((.186f-j*.067f)*(u-.5f),.406f+j*.123f+.03f*v,.056f));
                if(i==3)gold.Timber(Book(0,.057f,-.019f),new(.087f,.003f,.087f),0,0,yaw+45);
            }
            Bake(covers,"Bound account books",FarmWorld.Mat(new(.55f,.267f,.15f),.09f,
                Resources.Load<Texture2D>("Textures/Generated/SaddleLeather"),null,Vector2.one));
            Transform Finish(FarmCraft part,string name,Color tint,float polish,string texture,Vector3 pos=default)
            {
                var m=FarmWorld.Mat(tint,polish,Resources.Load<Texture2D>("Textures/Generated/"+texture),null,Vector2.one);
                m.shader=Resources.Load<Shader>("BarnLight");
                m.SetFloat("_Stock",part==green?2:1);
                if(part==green)
                {
                    m.mainTextureScale=new(.62f,.88f);
                    m.mainTextureOffset=new(.36f,.016f);
                }
                var mesh=part.Bake(name);
                owned.Add(mesh);owned.Add(m);
                return FarmCraft.Mount(transform,mesh,m,pos);
            }
            Finish(green,"Worn sage enamel",new(.78f,.85f,.74f),.12f,"SageEnamel");
            Finish(hardware,"Blackened hardware",new(.188f,.16f,.135f),.34f,"HammerScale");
            Finish(black,"Japanned iron",new(.073f,.047f,.04f),.105f,"HammerScale");
            Finish(bindings,"Calfskin spines",new(.31f,.088f,.046f),.09f,"SaddleLeather");
            Finish(iron,"Iron drawer pulls",new(.17f,.153f,.138f),.47f,"HammerScale");
            tillCrank=Finish(handle,"Till crank",new(.23f,.125f,.051f),.17f,"CedarGrain",pivot);
        }
    }
}
