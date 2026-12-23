using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class Hayloft
    {
        Transform pointer;
        float velocity;

        void LateUpdate()
        {
            if(!pointer)return;
            float yaw=SmoothDampAngle(pointer.localEulerAngles.y,DayNightWeather.WindHeading-90,
                ref velocity,.48f,90,Time.deltaTime);
            pointer.localRotation=Quaternion.Euler(0,yaw,0);
        }

        void BuildVane()
        {
            var post=new FarmCraft();
            var arrow=new FarmCraft();
            var copper=new FarmCraft();
            var foil=new FarmCraft();
            // Cupola timbers are offset toward the yard from the barn origin.
            var mount=new GameObject("Cupola weather vane").transform;
            mount.SetParent(transform,false);
            mount.localPosition=tin.offset;
            pointer=new GameObject("Wind bearing").transform;
            pointer.SetParent(mount,false);
            pointer.localPosition=new(0,14.08f,0);
            pointer.localRotation=Quaternion.Euler(0,DayNightWeather.WindHeading-90,0);
            void Rod(FarmCraft part,Vector3 a,Vector3 b,float r)
            {
                var guide=Abs((b-a).normalized.z)>.85f?Vector3.up:Vector3.forward;
                part.Tube(1,t=>Vector3.Lerp(a,b,t),r,guide,12);
            }
            void Globe(FarmCraft part,Vector3 center,float r)
            {
                part.Skin(20,12,(u,v)=>{
                    float a=u*PI*2,l=PI*(v-.5f);
                    return center+r*new Vector3(Cos(l)*Sin(a),Sin(l),Cos(l)*Cos(a));
                });
            }
            Rod(post,new(0,12.55f,0),new(0,14.15f,0),.049f);
            Globe(post,new(0,12.91f,0),.185f);
            Globe(post,new(0,13.57f,0),.106f);
            Globe(copper,Vector3.zero,.128f);
            // Bent iron compass letters stay fixed when the bearing turns.
            void Letter(Vector3 axis,params Vector2[] path)
            {
                Vector3 origin=Vector3.up*13.23f+axis*1.05f;
                Vector3 tangent=axis.z==0?Vector3.left:Vector3.forward;
                Rod(post,Vector3.up*13.23f,origin,.03f);
                Vector3 At(Vector2 p)=>origin+tangent*p.x+Vector3.up*p.y;
                for(int i=1;i<path.Length;i++)Rod(post,At(path[i-1]),At(path[i]),.027f);
            }
            Letter(Vector3.left,new(-.2f,.38f),new(-.1f,0),new(0,.21f),new(.1f,0),new(.2f,.38f));
            Letter(Vector3.right,new(.14f,0),new(-.13f,0),new(-.13f,.19f),new(.08f,.19f),
                new(-.13f,.19f),new(-.13f,.38f),new(.14f,.38f));
            Letter(Vector3.forward,new(-.14f,0),new(-.14f,.38f),new(.14f,0),new(.14f,.38f));
            Letter(Vector3.back,new(.12f,.35f),new(-.06f,.38f),new(-.14f,.31f),new(-.11f,.23f),
                new(.114f,.16f),new(.134f,.074f),new(.05f,0),new(-.12f,.03f));
            Rod(arrow,new(-1.58f,0,0),new(1.54f,0,0),.038f);
            for(int s=-1;s<=1;s+=2)
            {
                Rod(arrow,new(-1.62f,0,0),new(-1.15f,.203f*s,0),.047f);
                Rod(arrow,new(1.04f,0,0),new(1.49f,.222f*s,0),.064f);
                Rod(arrow,new(.83f,0,0),new(1.28f,.222f*s,0),.045f);
            }
            // Seven folded, saw-toothed blades with a raised copper midrib.
            Vector3 basePoint=new(.15f,.38f,0);
            Rod(copper,Vector3.zero,basePoint,.038f);
            for(int j=-3;j<=3;j++)
            {
                float a=j*.504f;
                Vector3 axis=new(Sin(a),Cos(a),0),side=new(Cos(a),-Sin(a),0);
                float length=1.56f-.091f*j*j;
                Vector3 Rib(float t)=>basePoint+axis*(t*length)+Vector3.up*(.105f*t*(1-t));
                copper.Tube(12,Rib,.016f,Vector3.forward);
                for(int face=-1;face<=1;face+=2)
                {
                    foil.Skin(4,48,(u,t)=>{
                        float w=u*2-1;
                        float spread=Pow(Max(0,Sin(PI*t)),.83f);
                        float tooth=Repeat(t*12,1);
                        float width=(.168f-.015f*Abs(j))*spread*(.79f+.27f*tooth);
                        return Rib(t)+side*(w*width)+Vector3.forward*(face*(.005f+.041f*spread*(1-Abs(w))));
                    },face<0);
                }
            }
            void Add(FarmCraft part,string name,Color color,float metal,Transform parent)
            {
                var m=FarmWorld.Mat(color,metal,Resources.Load<Texture2D>("Textures/Generated/HammerScale"));
                var mesh=part.Bake(name);
                FarmCraft.Mount(parent,mesh,m,default);
                meshes.Add(mesh);finishes.Add(m);
            }
            Add(post,"Compass iron",new(.31f,.306f,.32f),.31f,mount);
            Add(arrow,"Forged arrow",new(.33f,.29f,.256f),.38f,pointer);
            Add(copper,"Copper veins",new(1,.61f,.294f),.42f,pointer);
            Add(foil,"Verdigris leaf",new(.34f,.83f,.5f),.14f,pointer);
        }
    }
}
