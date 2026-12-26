using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class HarvestGarage : MonoBehaviour
    {
        internal const float DockZ=-11.5f, BendZ=-17, Radius=7.6f;
        internal static Vector3 Bend(float angle)=>new(Radius*(1-Mathf.Cos(angle)),0,BendZ-Radius*Mathf.Sin(angle));
        static readonly Vector3 Centre=new(0,0,DockZ);
        public static bool Near(Vector3 p)=>Mathf.Abs(p.x)<7.5f && Mathf.Abs(p.z-DockZ)<5.6f && p.y<3;
        internal static bool Parked(Vector3 p)=>Mathf.Abs(p.x)<5.4f && Mathf.Abs(p.z-DockZ)<3.6f && p.y<2;

        TractorController owner;
        readonly int[] previousLoad=new int[3];
        readonly float[] credit=new float[3],rate=new float[3];
        internal bool Busy=>owner && owner.isActiveAndEnabled;
        static bool InLoop(Vector3 p)=>p.z<-.5f && p.z>-32 &&
            (p.z<BendZ?p.x>-8 && p.x<23:Mathf.Abs(p.x)<7.8f || Mathf.Abs(p.x-2*Radius)<7.8f);
        internal bool Reserved(Vector3 next,Vector3 previous)=>
            owner && owner.isActiveAndEnabled && InLoop(next) && !InLoop(previous);
        internal bool Enter(TractorController machine,GameManager g)
        {
            if(owner && owner.isActiveAndEnabled)return owner==machine;
            if(g.Data.truck>0 && InLoop(g.World.Pickup.transform.position))return false;
            owner=machine;
            return true;
        }
        internal void Leave(TractorController machine)
        {
            if(owner==machine)owner=null;
        }
        internal void Unload(GameManager game,int id,float seconds)
        {
            var data=game.Data;
            var tank=data.Tank(id);
            if(tank.bud<=0){credit[id]=rate[id]=0;return;}
            int room=SiloFleet.Capacity(data.silo)-data.Stored;
            if(room<=0)return;
            if(rate[id]<=0 || tank.bud!=previousLoad[id])
            {
                credit[id]=0;
                previousLoad[id]=tank.bud;
                rate[id]=tank.bud/Mathf.Lerp(1.5f,6f,(float)tank.bud/tank.Capacity);
            }
            credit[id]+=rate[id]*seconds;
            int allowance=Mathf.FloorToInt(credit[id]);
            if(allowance<1)return;
            credit[id]-=allowance;
            int sent=tank.Transfer(ref data.siloBud,ref data.siloLot,Mathf.Min(room,allowance));
            previousLoad[id]=tank.bud;
            if(tank.bud==0)credit[id]=rate[id]=0;
            if(sent>0)game.Notify();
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
            var pickup=g.World.Pickup;
            if(Parked(pickup.transform.position) && pickup.Kmh<=1 && (!owner || !owner.isActiveAndEnabled))
                Unload(g,0,Time.deltaTime);
            else credit[0]=rate[0]=0;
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
            Part("Receiving floor",new(0,-.105f,0),new(14.25f,.22f,8.3f),dark);
            Part("Grate",new(0,.028f,0),new(5,.035f,2),steel);
            for(int j=-10;j<=10;j++)Part("Drain",new(j*.22f,.05f,0),new(.11f,.02f,1.91f),dark);
            foreach(int side in new[]{-1,1})Part("Bay marking",new(side*2.65f,.022f,0),new(.15f,.028f,7.85f),brass);
            foreach(int side in new[]{-1,1})
            {
                Part("Kick wall",new(side*7.1f,.53f,0),new(.24f,1.3f,8),red,true);
                foreach(int z in new[]{-4,0,4})
                {
                    Part("Cedar column",new(7.1f*side,2.55f,z),new(.34f,5.34f,.35f),oak,true);
                    Part("Iron shoe",new(7.1f*side,.32f,z),new(.39f,.75f,.39f),steel);
                    Part("Brace",new(6.6f*side,4.53f,z),new(.18f,1.62f,.21f),oak,false,-side*45);
                }
                Part("Roof",new(3.78f*side,5.83f,0),new(7.81f,.18f,9.15f),red,true,-side*12);
                for(int k=-8;k<=8;k++)Part("Standing seam",new(side*3.80f,5.92f,k*.55f),new(7.81f,.05f,.065f),steel,false,-side*12);
                Part("Crossbeam",new(0,5.07f,4*side),new(14.5f,.32f,.32f),oak,true);
                Part("Brass frame",new(0,5.37f,4.65f*side),new(7.36f,1.08f,.16f),brass);
                Part("Enamel sign",new(0,5.37f,4.75f*side),new(7.24f,.96f,.09f),green);
                Paint("SILO  •  UNLOADING",new(0,5.38f,4.81f*side),6.85f,side>0);
                for(int k=-1;k<=1;k+=2)
                    Part("Fascia",new(k*3.78f,5.83f,4.59f*side),new(7.81f,.22f,.11f),cream,false,-k*12);
                for(int j=0;j<3;j++)
                for(int k=-1;k<=1;k+=2)
                {
                    var stripe=Part("Drive in",new(.55f*k,.034f,side*(2.4f+j*1.42f)),new(1.39f,.018f,.24f),brass);
                    stripe.localRotation=Quaternion.Euler(0,-k*32,0);
                }
            }
            ConnectSilo(dark);
            for(int i=0;i<10;i++)
            {
                float a=Mathf.Min(1,(i+.5f)/6)*Mathf.PI;
                var point=i<6?Bend(a):new Vector3(2*Radius,0,BendZ+2+(i-6)*4);
                foreach(int k in new[]{-1,1})
                {
                    var arrow=Part("Return to field",point-Centre+new Vector3(.42f*k*Mathf.Cos(a),.024f,.42f*k*Mathf.Sin(a)),new(1.07f,.024f,.18f),brass);
                    arrow.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg-k*32,0);
                }
            }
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
            Pipe(new(-7.74f,-.6f,-8.2f),new(-7.74f,1.53f,-8.2f),
                 new(-7.74f,1.53f,-17.15f),new(-10.21f,1.53f,-17.15f),
                 new(-10.21f,-1.4f,-17.15f),new(-48.48f,-1.4f,-27.35f),
                 new(-48.48f,1.53f,-27.35f),new(-48.48f,1.53f,-24.57f));
            foreach(float x in new[]{-7.74f,-10.21f,-48.48f})
            {
                float z=x>-8?-8.2f:x<-40?-27.35f:-17.15f;
                RoundedPart(run,"Ground sleeve",new(x,.06f,z),new(.86f,.19f,.86f),iron);
                Joint(new(x,.21f,z),Vector3.up);
                Joint(new(x,1.16f,z),Vector3.up);
            }
            foreach(float z in new[]{-8.75f,-11.5f,-15f,-16.65f})
            {
                RoundedPart(run,"Pipe saddle",new(-7.74f,.7f,z),new(.21f,1.4f,.21f),iron);
                Joint(new(-7.74f,1.53f,z),Vector3.forward);
            }
            foreach(float x in new[]{-8.23f,-9.77f})
                Joint(new(x,1.53f,-17.15f),Vector3.right);
            foreach(float z in new[]{-26.92f,-25.05f})Joint(new(-48.48f,1.53f,z),Vector3.forward);
            pipeMesh=tubes.Bake("Green receiving line");
            trimMesh=collars.Bake("Brass collars");
            FarmCraft.Mount(run,pipeMesh,green,default).gameObject.AddComponent<MeshCollider>().sharedMesh=pipeMesh;
            FarmCraft.Mount(run,trimMesh,brass,default);
        }
    }
}
