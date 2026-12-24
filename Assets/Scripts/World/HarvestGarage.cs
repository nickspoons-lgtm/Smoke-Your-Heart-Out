using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class HarvestGarage : MonoBehaviour
    {
        static readonly Vector3 Centre=new(0,0,-17.2f);
        public static bool Near(Vector3 p)=>Mathf.Abs(p.x-Centre.x)<5 && Mathf.Abs(p.z-Centre.z)<5.6f && p.y<3;
        internal static bool Parked(Vector3 p)=>Mathf.Abs(p.x-Centre.x)<2.85f && Mathf.Abs(p.z-Centre.z)<3.6f && p.y<2;
        internal static Vector3 Pad(int id)=>Centre+Vector3.right*(id==0?0:id==1?-7:8);
        internal static int Empty(GameData d,int id)
        {
            return d.Tank(id).Transfer(ref d.siloBud,ref d.siloLot,SiloFleet.Capacity(d.silo)-d.Stored);
        }
        internal static void Take(GameManager g,int id)
        {
            var d=g.Data;
            int n=d.Tank(id).Transfer(ref d.bud,ref d.bagLot,g.HarvestCapacity-d.bud-d.goldenBud);
            if(n>0){g.Notify();g.SavePurchase();}
            g.HUD.Toast(n>0?$"Collected {n:N0} bud":d.Tank(id).bud==0?"Truck tank empty":"No room in your bag");
        }
        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Started || g.RaidActive || g.Paused || !g.World.Pickup || g.Data.truck<=0)return;
            if(Parked(g.World.Pickup.transform.position) && Empty(g.Data,0)>0)g.Notify();
        }
        Material ink,green,brass;
        Mesh pipeMesh,trimMesh;
        void OnDestroy(){Destroy(ink);Destroy(green);Destroy(brass);Destroy(pipeMesh);Destroy(trimMesh);}
        internal void Build(Material oak,Material red,Material steel,Material cream,Material dark)
        {
            var bay=new GameObject("Silo receiving garage").transform;
            bay.SetParent(transform,false);bay.localPosition=Centre;
            Transform Part(string name,Vector3 p,Vector3 size,Material mat,bool solid=false,float angle=0)
            {
                var t=PrimitivePart(bay,PrimitiveType.Cube,name,p,size,mat);
                t.localRotation=Quaternion.Euler(0,0,angle);
                if(solid)t.gameObject.AddComponent<BoxCollider>();
                return t;
            }
            green=BackMarket.PipeEnamel();
            brass=BackMarket.PipeBrass();
            void Paint(string words,Vector3 p,float w,bool front)
            {
                var label=new GameObject(words).AddComponent<TextMesh>();
                label.transform.SetParent(bay,false);label.transform.localPosition=p;
                label.transform.localRotation=Quaternion.Euler(0,front?180:0,0);
                label.font=Resources.Load<Font>("Fonts/Rye-Regular");label.fontSize=88;
                label.text=words;label.anchor=TextAnchor.MiddleCenter;label.color=Palette.Cream;
                var r=label.GetComponent<MeshRenderer>();if(!ink)ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture};
                r.sharedMaterial=ink;
                label.characterSize=w/r.localBounds.size.x;
            }
            Part("Concrete apron",new(.5f,-.105f,0),new(23,.22f,8.3f),dark);
            for(int i=0;i<3;i++)
            {
                float x=Pad(i).x-Centre.x;
                Part("Grate",new(x,.028f,0),new(4,.035f,2),steel);
                for(int j=-8;j<=8;j++)Part("Drain",new(x+j*.22f,.05f,0),new(.11f,.02f,1.91f),dark);
                foreach(int side in new[]{-1,1})Part("Bay marking",new(x+side*2.23f,.015f,0),new(.15f,.028f,7.85f),i==0?brass:cream);
            }
            foreach(int side in new[]{-1,1})
            {
                Part("Kick wall",new(side*3.37f,.53f,0),new(.24f,1.3f,8),red,true);
                foreach(int z in new[]{-4,0,4})
                {
                    Part("Cedar column",new(3.37f*side,2.3f,z),new(.34f,4.84f,.35f),oak,true);
                    Part("Iron shoe",new(3.37f*side,.32f,z),new(.39f,.75f,.39f),steel);
                    Part("Brace",new(2.84f*side,3.94f,z),new(.18f,1.62f,.21f),oak,false,-side*45);
                }
                Part("Roof",new(1.9f*side,5.17f,0),new(4.08f,.18f,9.15f),red,true,-side*20);
                for(int k=-8;k<=8;k++)Part("Standing seam",new(side*1.95f,5.26f,k*.55f),new(4.05f,.05f,.065f),steel,false,-side*20);
                Part("Crossbeam",new(0,4.57f,4*side),new(7.3f,.32f,.32f),oak,true);
                Part("Brass frame",new(0,4.78f,4.65f*side),new(7.36f,1.08f,.16f),brass);
                Part("Enamel sign",new(0,4.78f,4.75f*side),new(7.24f,.96f,.09f),green);
                Paint("SILO  •  UNLOADING",new(0,4.79f,4.81f*side),6.85f,side>0);
                for(int k=-1;k<=1;k+=2)
                    Part("Fascia",new(k*1.9f,5.17f,4.59f*side),new(4.1f,.22f,.11f),cream,false,-k*20);
                for(int j=0;j<3;j++)
                for(int k=-1;k<=1;k+=2)
                {
                    var stripe=Part("Drive in",new(.55f*k,.034f,side*(2.4f+j*1.42f)),new(1.39f,.018f,.24f),brass);
                    stripe.localRotation=Quaternion.Euler(0,-side*k*32,0);
                }
            }
            ConnectSilo(dark);
        }
        void ConnectSilo(Material iron)
        {
            var run=new GameObject("Garage to grain silo").transform;
            run.SetParent(transform,false);
            var tubes=new FarmCraft();
            var collars=new FarmCraft();
            void Joint(Vector3 p,Vector3 axis)
            {
                var guide=Mathf.Abs(axis.y)>.8f?Vector3.right:Vector3.up;
                collars.Tube(2,t=>p+axis*((t-.5f)*.14f),.269f,guide,24);
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    Vector3 point=p+.235f*(guide*Mathf.Cos(a)+Vector3.Cross(axis,guide)*Mathf.Sin(a));
                    PrimitivePart(run,PrimitiveType.Cylinder,"Stud",point,new(.048f,.098f,.048f),iron).up=axis;
                }
            }
            void Pipe(params Vector3[] points)
            {
                for(int i=1;i<points.Length;i++)
                {
                    var a=points[i-1];var b=points[i];var dir=(b-a).normalized;
                    tubes.Tube(2,t=>Vector3.Lerp(a,b,t),.203f,Mathf.Abs(dir.y)>.8f?Vector3.right:Vector3.up,24);
                    if(i<points.Length-1 && b.y>0)
                        PrimitivePart(run,PrimitiveType.Sphere,"Brass elbow",b,Vector3.one*.49f,brass);
                }
            }
            // The feed rises beside the truck lane, follows the west wall and
            // dives below the equipment yard and barn before reaching the bin.
            Pipe(new(-3.83f,-.6f,-13.9f),new(-3.83f,1.53f,-13.9f),
                 new(-3.83f,1.53f,-22.85f),new(-6.3f,1.53f,-22.85f),
                 new(-6.3f,-1.4f,-22.85f),new(-48.48f,-1.4f,-27.35f),
                 new(-48.48f,1.53f,-27.35f),new(-48.48f,1.53f,-24.57f));
            foreach(float x in new[]{-3.83f,-6.3f,-48.48f})
            {
                float z=x>-4?-13.9f:x<-40?-27.35f:-22.85f;
                RoundedPart(run,"Ground sleeve",new(x,.06f,z),new(.86f,.19f,.86f),iron);
                Joint(new(x,.21f,z),Vector3.up);
                Joint(new(x,1.16f,z),Vector3.up);
            }
            foreach(float z in new[]{-14.45f,-17.2f,-20.7f,-22.35f})
            {
                RoundedPart(run,"Pipe saddle",new(-3.83f,.7f,z),new(.21f,1.4f,.21f),iron);
                Joint(new(-3.83f,1.53f,z),Vector3.forward);
            }
            foreach(float x in new[]{-4.32f,-5.86f})
                Joint(new(x,1.53f,-22.85f),Vector3.right);
            foreach(float z in new[]{-26.92f,-25.05f})Joint(new(-48.48f,1.53f,z),Vector3.forward);
            pipeMesh=tubes.Bake("Green receiving line");
            trimMesh=collars.Bake("Brass collars");
            FarmCraft.Mount(run,pipeMesh,green,default).gameObject.AddComponent<MeshCollider>().sharedMesh=pipeMesh;
            FarmCraft.Mount(run,trimMesh,brass,default);
        }
    }
}
