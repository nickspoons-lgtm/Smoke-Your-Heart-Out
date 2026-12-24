using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Light millLamp,deliveryLamp;
        Material lampGlass,apron;
        void BuildMillLighting(Material iron,Material brass,Material green,Material bed)
        {
            BuildApron();
            lampGlass=Keep(FarmWorld.Mat(new Color(1,.84f,.59f)));
            lampGlass.EnableKeyword("_EMISSION");
            var equipment=Group(inlinePress,"Working platform");
            // The pasture is 13 cm below the nominal yard elevation.
            RoundedPart(equipment,"Machine plinth",new(0,-.074f,0),new(2.86f,.192f,1.98f),bed);
            RoundedPart(equipment,"Isolation pad",new(0,.021f,0),new(2.29f,.058f,1.61f),iron);
            var footing=inlinePress.gameObject.AddComponent<BoxCollider>();
            footing.center=new(0,-.074f,0);footing.size=new(2.86f,.192f,1.98f);
            for(int side=-1;side<=1;side+=2)
            for(int end=-1;end<=1;end+=2)
            {
                var point=new Vector3(side*1.23f,.027f,end*.774f);
                PrimitivePart(equipment,PrimitiveType.Cylinder,"Anchor washer",point,new(.134f,.008f,.134f),iron);
                PrimitivePart(equipment,PrimitiveType.Cylinder,"Anchor bolt",point+Vector3.up*.02f,new(.076f,.019f,.076f),brass);
            }
            for(int j=-12;j<=12;j++)
                RoundedPart(equipment,"Drain slot",new(.087f*j,.024f,.874f),new(.049f,.009f,.108f),iron);
            var shade=Remember(ProceduralArt.BuildLatheMesh("Enamel reflector",new Vector2[]{
                new(.064f,.122f),new(.086f,.119f),new(.11f,.088f),new(.176f,.042f),
                new(.231f,.014f),new(.252f,.008f),new(.252f,-.01f),new(.242f,-.016f),
                new(.226f,-.004f),new(.138f,.048f),new(.083f,.069f),new(0,.07f)},56));
            var lip=new FarmCraft();
            lip.Tube(48,u=>new(.249f*Mathf.Cos(u*6.283185f),-.007f,.249f*Mathf.Sin(u*6.283185f)),.009f,Vector3.up);
            var rolled=Remember(lip.Bake("Rolled shade rim"));
            Light Sconce(Transform parent,Vector3 at,Quaternion yaw,float size)
            {
                var fixture=Group(parent,"Swan neck");
                fixture.localPosition=at;fixture.localRotation=yaw;fixture.localScale=Vector3.one*size;
                var arm=new FarmCraft();
                arm.Tube(36,u=>new(0,.117f+.407f*Mathf.Sin(Mathf.PI*u)-.28f*u,-.588f+.588f*Mathf.Cos(u*Mathf.PI)),.027f,Vector3.right,16);
                FarmCraft.Mount(fixture,Remember(arm.Bake("Bent conduit")),iron,default);
                PrimitivePart(fixture,PrimitiveType.Cylinder,"Ferrule",new(0,.134f,0),new(.106f,.065f,.106f),brass);
                PrimitivePart(fixture,PrimitiveType.Cylinder,"Rose",new(0,-.149f,-1.176f),new(.19f,.04f,.19f),iron);
                FarmCraft.Mount(fixture,shade,green,default);
                FarmCraft.Mount(fixture,rolled,brass,default);
                for(int i=0;i<5;i++)
                    PrimitivePart(fixture,PrimitiveType.Cylinder,"Threaded socket",new(0,.033f-i*.014f,0),new(.093f,.008f,.093f),i%2==0?brass:iron);
                var globe=Remember(ProceduralArt.BuildLatheMesh("Tungsten pear",new Vector2[]{
                    new(.038f,-.019f),new(.039f,-.058f),new(.047f,-.079f),new(.071f,-.104f),
                    new(.083f,-.132f),new(.084f,-.16f),new(.077f,-.187f),new(.061f,-.206f),
                    new(.037f,-.22f),new(.012f,-.225f),new(0,-.229f)},40));
                FarmCraft.Mount(fixture,globe,lampGlass,default);
                var beam=Group(parent,"Work light").gameObject.AddComponent<Light>();
                beam.transform.localPosition=at-Vector3.up*.095f;
                beam.transform.localRotation=yaw*Quaternion.LookRotation(new(0,-1,-.18f));
                beam.type=LightType.Spot;beam.spotAngle=99;beam.innerSpotAngle=57;
                beam.color=new(1,.731f,.445f);beam.range=4.85f;
                beam.shadows=LightShadows.None;
                return beam;
            }
            millLamp=Sconce(equipment,new(0,2.8f,1.19f),Quaternion.identity,1);
            var wall=Group(pipeLine,"Loading bay");
            deliveryLamp=Sconce(wall,new(-43.15f,2.989f,-59.02f),Quaternion.Euler(0,-90,0),.92f);
            // Batch only the fixed mesh parts. The light transforms are separate from their renderers.
            BatchDisplay(equipment);
            BatchDisplay(wall);
        }

        void BuildApron()
        {
            // Match the three pipe runs. Bare rock feathers into the existing pasture.
            var ground=Group(pipeLine,"Gravel service bed");
            ground.localPosition=new(-47.6f,-.119f,-60.8f);
            apron=Keep(new Material(Resources.Load<Shader>("MillApron")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/farm_soil/farm_soil_basecolor")
            });
            apron.SetTexture("_Height",Resources.Load<Texture2D>("Textures/Generated/farm_soil/farm_soil_height"));
            var surface=new FarmCraft();
            surface.Skin(1,1,(u,v)=>new(Mathf.Lerp(5.59f,-7.45f,u),0,Mathf.Lerp(-2.7f,4.8f,v)));
            surface.Skin(1,1,(u,v)=>new(Mathf.Lerp(-3.88f,-7.45f,u),0,Mathf.Lerp(4.8f,13.54f,v)));
            var bed=FarmCraft.Mount(ground,Remember(surface.Bake("Shaded gravel")),apron,default);
            bed.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var stone=new FarmCraft();
            var grain=new System.Random(389);
            float Rand()=> (float)grain.NextDouble();
            // Irregular split stones follow the edge of the swept path. One combined mesh.
            for(int j=0;j<168;j++)
            {
                float x=Rand()*10.6f-5.45f;
                float z=(Rand()>.5f?1:-1)*(.61f+.68f*Rand()+.69f*Mathf.Clamp01(2.18f-Mathf.Abs(x)));
                if(j%3==0){x=-5.52f+(Rand()>.5f?1:-1)*(.51f+.44f*Rand());z=1.05f+11.24f*Rand();}
                float width=.018f+Rand()*.062f,skew=Rand()*.52f;
                stone.Skin(7,3,(u,v)=>{
                    float a=6.283185f*u+x;
                    float r=width*(1-v*v)*(.91f+.16f*Mathf.Cos(a*3+z));
                    return new(x+r*Mathf.Cos(a),width*(v*.64f-.09f)+r*.084f*Mathf.Sin(a),z+r*(.7f*Mathf.Sin(a)+skew*Mathf.Cos(a)));
                },true);
            }
            var rock=Keep(FarmWorld.Mat(new Color(.343f,.294f,.257f),.04f));
            FarmCraft.Mount(ground,Remember(stone.Bake("Slate chips")),rock,default);
        }

        void LightMill(int tier)
        {
            apron.SetFloat("_HasMill",tier==2?1:0);
            var game=GameManager.Instance;
            float night=DayNightWeather.Night;
            var delta=game.Player.transform.position-inlinePress.position;
            float distance=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,38,delta.magnitude));
            float warmth=1.6f+.48f*night;
            bool running=tier==2 && pressMotion>0;
            millLamp.enabled=tier==2 && distance>0;
            deliveryLamp.enabled=tier>=1 && distance>0;
            millLamp.intensity=(1.04f+1.95f*night+(running?.5f:0))*distance;
            deliveryLamp.intensity=(.63f+2.1f*night)*distance;
            lampGlass.SetColor("_EmissionColor",new Color(2.45f,1.03f,.21f)*warmth);
        }
    }
}
