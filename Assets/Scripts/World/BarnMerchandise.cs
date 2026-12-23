using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class BarnStore
    {
        // Keep every surface in shop coordinates for the pendant lighting shader.
        sealed class Fixtures
        {
            readonly FarmCraft enamel=new(), brass=new(), opal=new(), porcelain=new(),
                lining=new(), blue=new(), leaf=new(), roots=new(), lacquer=new();

            static void Spin(FarmCraft batch,Vector3 center,params Vector2[] profile)
            {
                batch.Skin(28,profile.Length-1,(u,v)=>{
                    var ring=profile[RoundToInt(v*(profile.Length-1))];
                    float angle=u*PI*2;
                    return center+new Vector3(ring.y*Sin(angle),ring.x,-ring.y*Cos(angle));
                },true);
            }

            public void Pendant(Vector3 c)
            {
                Spin(enamel,c,new(0,.456f),new(.036f,.451f),new(.068f,.414f),new(.145f,.245f),
                    new(.216f,.188f),new(.249f,.119f),new(.25f,.068f),new(.329f,.066f),new(.34f,0));
                Spin(brass,c,new(-.014f,.435f),new(-.01f,.468f),new(.005f,.472f),new(.021f,.455f));
                Spin(brass,c,new(.261f,.064f),new(.27f,.08f),new(.295f,.08f),new(.304f,.066f));
                Spin(opal,c,new(-.175f,0),new(-.16f,.119f),new(-.11f,.19f),new(-.028f,.225f),
                    new(-.012f,.25f),new(-.006f,.451f));
            }

            public void Pail(Vector3 c)
            {
                Spin(enamel,c,new(0,.172f),new(.029f,.183f),new(.389f,.226f),new(.39f,.212f));
                Spin(lining,c,new(.39f,.212f),
                    new(.029f,.17f),new(.028f,0));
                Spin(brass,c,new(.365f,.221f),new(.379f,.237f),new(.397f,.235f),new(.403f,.211f),new(.375f,.211f));
                Spin(brass,c,new(.012f,.17f),new(.018f,.194f),new(.045f,.194f),new(.05f,.18f));
                Vector3 Bail(float t)=>c+new Vector3(.23f*Cos(PI*t),.32f+.236f*Sin(PI*t),.069f*Sin(PI*t));
                brass.Tube(24,Bail,.009f,Vector3.forward);
                lacquer.Tube(8,t=>Bail(.39f+.22f*t),.024f,Vector3.forward);
            }

            public void Tin(Vector3 c)
            {
                for(int i=0;i<3;i++)
                    brass.Skin(8,1,(u,v)=>{
                        float angle=(i-1)*.265f+.23f*(v-.5f)+.127f*(u-.5f);
                        return c+new Vector3(.152f*Sin(angle),.032f+v*.066f,.152f*Cos(angle));
                    });
                Spin(lacquer,c,new(0,.14f),new(.012f,.15f),new(.129f,.15f),new(.145f,.146f));
                Spin(brass,c,new(.117f,.149f),new(.122f,.159f),new(.155f,.159f),new(.164f,.146f),new(.165f,0));
                Spin(brass,c,new(0,.146f),new(.004f,.153f),new(.015f,.153f),new(.017f,.147f));
            }

            public void Canister(Vector3 c,float h,bool teal)
            {
                Spin(teal?enamel:lacquer,c,new(0,.137f),new(.018f,.151f),new(h-.076f,.151f),
                    new(h-.052f,.145f),new(h-.033f,.113f),new(h-.02f,.109f));
                Spin(brass,c,new(h-.039f,.109f),new(h-.034f,.121f),new(h,.121f),new(h+.008f,.113f),new(h+.009f,0));
                Spin(brass,c,new(.008f,.148f),new(.012f,.155f),new(.023f,.155f),new(.027f,.15f));
                porcelain.Skin(10,1,(u,v)=>{
                    float a=(u-.5f)*1.32f;
                    return c+new Vector3(.153f*Sin(a),.45f*h+(v-.5f)*.112f,.153f*Cos(a));
                });
                for(int i=-1;i<=1;i++)
                    lining.Skin(8,1,(u,v)=>{
                        float a=(u-.5f)*(i==0?.92f:.57f);
                        return c+new Vector3(.155f*Sin(a),.45f*h+i*.026f+(v-.5f)*.011f,.155f*Cos(a));
                    });
            }

            public void Drops(Vector3 c)
            {
                Spin(porcelain,c,new(0,.096f),new(.022f,.115f),new(.257f,.115f),new(.3f,.108f),
                    new(.34f,.06f),new(.379f,.058f));
                porcelain.Skin(8,14,(u,v)=>{
                    float a=(2*u-1)*.32f*Sin(PI*Pow(v,.68f));
                    return c+new Vector3(.118f*Sin(a),.073f+.098f*v,.118f*Cos(a));
                });
                Spin(blue,c,new(.051f,.116f),new(.189f,.116f));
                Spin(blue,c,new(.346f,.066f),new(.364f,.08f),new(.414f,.08f),new(.426f,.053f),
                    new(.5f,.032f),new(.515f,0));
                for(int i=0;i<14;i++)
                {
                    float a=i*PI/7;
                    blue.Tube(1,t=>c+new Vector3(.08f*Sin(a),.367f+.045f*t,.08f*Cos(a)),.005f,Vector3.forward,5);
                }
            }

            public void Carrot(Vector3 c,float tilt,float phase)
            {
                var q=Quaternion.Euler(phase*5,0,tilt);
                roots.Skin(16,15,(u,v)=>{
                    float r=.069f*Pow(v,.62f)*(1-.98f*SmoothStep(0,1,Max(0,v-.84f)*6.25f));
                    r*=1+.048f*Sin(49*v+phase+2*Sin(2*PI*u));
                    return c+q*new Vector3(r*Sin(2*PI*u)+.019f*Sin(PI*v),v*(.461f+.035f*Sin(phase*6)),-r*Cos(2*PI*u));
                },true);
                for(int i=0;i<5;i++)
                {
                    float a=phase+i*2.4f;
                    Vector3 dir=new(Cos(a),0,Sin(a));
                    leaf.Skin(4,8,(u,v)=>{
                        float span=.046f*Sin(PI*v)*(1+.33f*Cos(24*v));
                        return c+q*(Vector3.up*(.436f+.035f*Sin(phase*6)+v*(.26f-.024f*i)-.06f*v*v)
                            +dir*(.13f*v*v+.02f*Sin(PI*u))+Vector3.Cross(dir,Vector3.up)*((2*u-1)*span));
                    });
                }
            }

            public void Mount(BarnStore store)
            {
                void Add(FarmCraft part,string name,Color color,float shine=0)
                {
                    var texture=part==enamel || part==lacquer ? "HarvestEnamel" : "LedgerPaper";
                    var mat=FarmWorld.Mat(color,shine,Resources.Load<Texture2D>("Textures/Generated/"+texture));
                    if(part!=opal)
                    {
                        mat.shader=Resources.Load<Shader>("BarnLight");
                        mat.SetFloat("_Stock",1);
                    }
                    else {mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",new Color(2,1,.35f));}
                    var mesh=part.Bake(name);
                    FarmCraft.Mount(store.transform,mesh,mat,default);
                    store.owned.Add(mesh);store.owned.Add(mat);
                }
                Add(enamel,"Spun enamel",new(.068f,.368f,.344f),.33f);
                Add(lining,"Pail interior",new(.044f,.145f,.126f));
                Add(brass,"Rolled brass",new(.79f,.47f,.15f),.6f);
                Add(opal,"Pendant diffusers",Palette.Gold);
                Add(porcelain,"Milk glass",new(.9f,.926f,.93f),.08f);
                Add(blue,"Cobalt caps",new(.055f,.295f,.72f),.21f);
                Add(roots,"Carrot bunches",new(.93f,.285f,.043f));
                Add(leaf,"Carrot tops",new(.21f,.59f,.085f));
                Add(lacquer,"Tobacco tins",new(.61f,.107f,.055f),.22f);
            }
        }

        void Stock(float x,Fixtures fixtures)
        {
            const float top=1.462f,bottom=.552f;
            for(int row=0;row<2;row++)
            {
                float y=row==1?top:bottom;
                dark.Timber(new(x,y-.032f,-.49f),new(3.51f,.063f,.81f));
                gold.Timber(new(x,y-.018f,-.072f),new(3.51f,.026f,.03f));
                for(int j=-1;j<=1;j++)
                {
                    float u=x+j*1.1f;
                    if(row==1)
                    {
                        string title=j==0?"VISINE":j<0?"RUSH TOBACCO":"CARROTS";
                        gold.Timber(new(u,y-.07f,-.051f),new(.922f,.186f,.027f));
                        pine.Timber(new(u,y-.07f,-.032f),new(.898f,.158f,.023f));
                        Label(title,new(u,y-.07f,-.015f),title.Length*.062f);
                    }
                    if(row==1 && j<0)
                    {
                        for(int i=-1;i<=1;i++)
                            for(int k=0;k<4-Abs(i);k++)
                                fixtures.Tin(new(u+i*.331f,y+k*.166f,-.366f-.034f*Sin(i+k)));
                    }
                    else if(row==1 && j==0)
                    {
                        wood.Timber(new(u,y+.065f,-.678f),new(.97f,.13f,.32f));
                        for(int i=-1;i<=1;i++)
                        {
                            fixtures.Drops(new(u+i*.298f+.085f,y+.13f,-.674f));
                            fixtures.Drops(new(u+i*.298f-.058f,y,-.333f));
                        }
                    }
                    else if(row==0 && j!=0)
                    {
                        for(int k=-1;k<=1;k+=2)fixtures.Pail(new(u+k*.257f,y,-.414f+k*.064f));
                    }
                    else
                    {
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            wood.Timber(new(u+sign*.47f,y+.149f,-.49f),new(.044f,.298f,.695f));
                            for(int k=0;k<2;k++)
                                wood.Timber(new(u,y+.072f+k*.133f,-.49f+sign*.349f),new(.995f,.105f,.032f));
                            dark.Timber(new(u+sign*.419f,y+.151f,-.114f),new(.056f,.302f,.032f));
                            for(int k=0;k<2;k++)
                                gold.Timber(new(u+sign*.419f,y+.072f+k*.133f,-.093f),new(.022f,.022f,.012f),45);
                        }
                        for(int a=-2;a<=2;a++)for(int b=-1;b<=1;b++)
                            fixtures.Carrot(new(u+a*.132f,y+.045f,-.48f+b*.143f),-a*9+4*Sin(a+b),a*.54f+b);
                    }
                }
            }

        }
    }
}
