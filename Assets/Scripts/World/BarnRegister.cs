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
            // Cedar tray inside a walnut case, hinged at the back of the counter.
            var walnut=new TimberBatch{PaneUV=true};
            var cedar=new TimberBatch{PaneUV=true};
            var wraps=new FarmCraft();
            var bands=new FarmCraft();
            var braid=new FarmCraft();
            Vector3 box=new(1.68f,1.138f,-.88f);
            var tilt=Quaternion.Euler(-17,0,0);
            Vector3 Lid(float u,float v,float w)=>box+new Vector3(0,.145f,-.244f)+tilt*new Vector3(u,v,w);
            walnut.Timber(box+Vector3.up*.026f,new(.84f,.052f,.52f));
            cedar.Timber(box+Vector3.up*.068f,new(.79f,.048f,.47f));
            walnut.Timber(Lid(0,.242f,0),new(.84f,.484f,.04f),0,-17);
            cedar.Timber(Lid(0,.24f,.022f),new(.762f,.406f,.009f),0,-17);
            walnut.Timber(Lid(0,.24f,.029f),new(.72f,.364f,.009f),0,-17);
            var mark=Label("CIGARS",Lid(0,.241f,.036f),.525f);
            mark.transform.localRotation=tilt*Quaternion.Euler(0,180,0);
            for(int s=-1;s<=1;s+=2)
            {
                walnut.Timber(box+new Vector3(s*.405f,.092f,0),new(.03f,.106f,.52f));
                walnut.Timber(box+new Vector3(0,.092f,s*.245f),new(.79f,.106f,.03f));
                cedar.Timber(box+new Vector3(0,.061f,s*.261f),new(.838f,.007f,.004f));
                cedar.Timber(Lid(0,.24f+s*.105f,.036f),new(.346f,.006f,.003f),0,-17);
                hardware.Tube(1,t=>Lid(.28f*s+.092f*(t-.5f),0,.015f),.016f,Vector3.up);
                hardware.Tube(1,t=>box+new Vector3(.39f*s,.121f,.26f+t*.007f),.011f,Vector3.up);
            }
            walnut.Timber(box+new Vector3(0,.108f,.265f),new(.115f,.075f,.013f));
            hardware.Tube(1,t=>box+new Vector3(0,.11f,.27f+t*.012f),.025f,Vector3.up);
            for(int i=-4;i<=4;i++)
            {
                Vector3 origin=box+new Vector3(.085f*i,.132f,.008f*Sin(i*2));
                Vector3 Leaf(float a,float z,float r)=>origin+new Vector3(r*Cos(a),r*Sin(a),z);
                wraps.Skin(24,18,(u,v)=>{
                    float t=Clamp01((v-.886f)/.114f)*PI*.5f;
                    return Leaf(u*2*PI,-.211f+.401f*Min(v/.886f,1)+.022f*Sin(t),
                        .04f*Cos(t)*(1+.018f*Sin(17*v+i+u*PI*4)));
                });
                wraps.Skin(24,1,(u,v)=>Leaf(u*2*PI,-.211f,.04f*v));
                for(int j=0;j<2;j++)
                    braid.Skin(24,1,(u,v)=>Leaf(2*PI*u,.071f+j*.057f+.008f*v,.042f));
                bands.Skin(24,1,(u,v)=>Leaf(2*PI*u,.075f+.056f*v,.0415f));
                braid.Skin(18,1,(u,v)=>Leaf(PI*.5f+.35f*v*Cos(2*PI*u),.103f+.017f*v*Sin(2*PI*u),.0425f));
                hardware.Tube(46,t=>Leaf(PI*(t*7+i),-.19f+.25f*t,.0402f),.00076f,Vector3.forward,5);
            }
            Bake(walnut,"Walnut humidor",FarmWorld.PbrMat(new(.45f,.233f,.124f),"farm_wood",.27f,0,new(1,.4f)));
            Bake(cedar,"Cedar inlay",FarmWorld.PbrMat(new(.94f,.58f,.31f),"farm_wood",.14f,0,new(1,.4f)));
            Finish(wraps,"Maduro leaf",new(.51f,.235f,.11f),.1f,"SaddleLeather");
            Finish(bands,"Claret bands",new(.55f,.041f,.039f),.12f,"LedgerPaper");
            Finish(braid,"Ivory edging",new(.98f,.81f,.53f),.23f,"LedgerPaper");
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
            Finish(iron,"Iron drawer pulls",new(.17f,.153f,.138f),.47f,"HammerScale");
            tillCrank=Finish(handle,"Till crank",new(.23f,.125f,.051f),.17f,"CedarGrain",pivot);
        }
    }
}
