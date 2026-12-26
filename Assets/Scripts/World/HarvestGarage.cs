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
        void OnDestroy(){foreach(var item in building)Destroy(item);Destroy(ink);Destroy(green);Destroy(brass);Destroy(pipeMesh);Destroy(trimMesh);}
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
            BuildCarriageHouse(bay,oak,cream);
            foreach(int side in new[]{-1,1})
            {
                Paint("SILO  \u2022  UNLOADING",new(0,6.53f,5.18f*side),7.42f,side>0);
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
        // Repeated boards and fittings share a mesh per finish, including both elevations.
        readonly System.Collections.Generic.List<Object> building=new();
        void BuildCarriageHouse(Transform bay,Material oak,Material cream)
        {
            var plank=new TimberBatch();var rib=new TimberBatch();var timber=new TimberBatch();
            var fascia=new TimberBatch();var roof=new TimberBatch();var iron=new TimberBatch();
            var pane=new TimberBatch{PaneUV=true};var glow=new TimberBatch();
            var bronze=new TimberBatch();var greenwork=new TimberBatch();var floor=new TimberBatch();
            void Mount(string name,TimberBatch batch,Material finish,bool own=false,bool collision=false)
            {
                var mesh=batch.Bake(name,collision);
                building.Add(mesh);
                if(own)building.Add(finish);
                var part=FarmCraft.Mount(bay,mesh,finish,default);
                if(collision)part.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
            void Block(Vector3 p,Vector3 size)
            {
                var hit=bay.gameObject.AddComponent<BoxCollider>();
                hit.center=p;hit.size=size;
            }
            // Exposed timber deck and a recessed, bolted receiving grate.
            for(int i=-23;i<=23;i++)
                floor.Timber(new(i*.30f,-.068f,0),new(.296f,.16f,9.2f));
            iron.Timber(new(0,.026f,0),new(5.42f,.034f,2.34f));
            for(int j=-17;j<=17;j++)
                bronze.Timber(new(j*.15f,.051f,0),new(.062f,.028f,2.09f));
            foreach(int side in new[]{-1,1})
            {
                bronze.Timber(new(side*2.7f,.03f,0),new(.095f,.023f,9.1f));
                for(int j=-6;j<=6;j++)
                    bronze.Timber(new(j*.39f,.056f,side*1.115f),new(.054f,.035f,.054f),0,0,45);
                for(int j=-4;j<=4;j++)
                    iron.Timber(new(side*4.91f,.018f,j),new(3.96f,.008f,.015f));
            }
            // Portal posts are outside the 11.84 m header, even at the jambs.
            foreach(int side in new[]{-1,1})
            {
                float x=side*7.15f;
                Block(new(x,3.07f,0),new(.52f,6.14f,9.39f));
                for(int j=-16;j<=16;j++)
                {
                    float z=j*.28f;
                    plank.Timber(new(x,3.06f,z),new(.156f,6.1f,.275f));
                    rib.Timber(new(x+side*.09f,3.06f,z+.14f),new(.074f,6.08f,.046f));
                }
                iron.Timber(new(x,.211f,0),new(.4f,.41f,9.36f));
                fascia.Timber(new(x,.49f,0),new(.42f,.123f,9.4f));
                for(int j=-2;j<=2;j++)
                {
                    float z=j*2.28f;
                    timber.Timber(new(x,3.12f,z),new(.4f,6.24f,.34f));
                    iron.Timber(new(x,.52f,z),new(.45f,1.04f,.4f));
                    bronze.Timber(new(x,1.02f,z),new(.475f,.085f,.42f));
                }
                // Paired interior and exterior sash windows, plus crossed lower wall braces.
                for(int j=0;j<4;j++)
                {
                    float z=(j-1.5f)*2.28f;
                    foreach(int face in new[]{-1,1})
                    {
                        float u=x+face*.164f;
                        pane.Timber(new(u,3.68f,z),new(.066f,2.04f,1.64f));
                        foreach(int k in new[]{-1,1})
                        {
                            fascia.Timber(new(u,3.68f,z+k*.85f),new(.127f,2.19f,.10f));
                            fascia.Timber(new(u,3.68f+k*1.067f,z),new(.17f,.112f,1.84f));
                            timber.Timber(new(u,1.52f,z),new(.091f,2.57f,.123f),0,k*45);
                            iron.Timber(new(u+face*.042f,3.68f+k*.342f,z),new(.042f,.049f,1.65f));
                        }
                        iron.Timber(new(u+face*.042f,3.68f,z),new(.042f,2.04f,.058f));
                    }
                }
                timber.Timber(new(x,5.67f,0),new(.45f,.33f,9.36f));
                fascia.Timber(new(x,5.94f,0),new(.52f,.14f,9.6f));
                // Folded tin roof with ridge caps and standing seams.
                void Slope(TimberBatch batch,float z,float h,float depth,float lift)
                {
                    var a=new Vector3(7.88f*side,5.94f+lift,z);
                    var b=new Vector3(5.48f*side,9.02f+lift,z);
                    var c=new Vector3(0,10.52f+lift,z);
                    batch.Beam(a,b,h,depth);
                    batch.Beam(b,c,h,depth);
                }
                Slope(roof,0,.16f,10.4f,0);
                for(int i=-10;i<=10;i++)Slope(iron,.50f*i,.055f,.043f,.104f);
                for(int i=-2;i<=2;i++)
                {
                    float z=i*2.28f;
                    Slope(timber,z,.19f,.18f,-.18f);
                    timber.Beam(new(6.99f*side,5.92f,z),new(3.95f*side,8.99f,z),.206f,.18f);
                    timber.Beam(new(4.36f*side,6,z),new(0,10.06f,z),.177f,.19f);
                    if(side==1)
                    {
                        timber.Timber(new(0,5.98f,z),new(14.3f,.32f,.26f));
                        timber.Timber(new(0,8,z),new(.18f,4.3f,.18f));
                        iron.Timber(new(0,6.01f,z),new(.34f,.43f,.305f));
                    }
                }
                Slope(fascia,side*5.22f,.269f,.163f,.01f);
            }
            iron.Timber(new(0,10.61f,0),new(.32f,.15f,10.7f));
            // Gable ends with framed clerestory, fan braces and brass sign hangers.
            foreach(int end in new[]{-1,1})
            {
                float z=end*4.64f;
                for(int i=-25;i<=25;i++)
                {
                    float x=i*.28f;
                    float top=Mathf.Min(10.43f-.274f*Mathf.Abs(x),15.89f-1.284f*Mathf.Abs(x));
                    plank.Timber(new(x,(top+5.61f)/2,z),new(.276f,top-5.61f,.15f));
                    rib.Timber(new(x,(top+5.61f)/2,z+end*.085f),new(.037f,top-5.61f,.052f));
                }
                Block(new(0,6.25f,z),new(14.26f,1.28f,.3f));
                fascia.Timber(new(0,5.68f,z+end*.104f),new(14.72f,.23f,.33f));
                iron.Timber(new(0,5.9f,z+end*.185f),new(14.35f,.12f,.13f));
                foreach(int s in new[]{-1,1})
                {
                    float front=z+end*.18f;
                    fascia.Timber(new(s*6.91f,2.93f,front),new(.334f,5.76f,.288f));
                    iron.Timber(new(s*6.91f,.51f,front),new(.38f,1.02f,.33f));
                    fascia.Beam(new(6.87f*s,4.78f,front),new(5.88f*s,5.68f,front),.21f,.21f);
                    fascia.Beam(new(6.74f*s,6.09f,front),new(2.29f*s,9.43f,front),.135f,.115f);
                    fascia.Timber(new(s*2.27f,7.81f,front),new(.138f,3.36f,.115f));
                    bronze.Timber(new(s*3.43f,6.69f,front),new(.11f,1.8f,.125f));
                    for(int i=0;i<3;i++)
                        bronze.Timber(new(s*6.91f,.21f+.28f*i,front+end*.173f),new(.085f,.085f,.034f),45);
                }
                float window=z+end*.15f;
                pane.Timber(new(0,8.38f,window),new(3.76f,1.55f,.07f));
                for(int i=-4;i<=4;i++)
                    fascia.Timber(new(i*.47f,8.38f,window+.077f*end),new(i%2==0?.084f:.043f,1.62f,.12f));
                for(int i=-1;i<=1;i++)
                    fascia.Timber(new(0,8.38f+.78f*i,window+.077f*end),new(3.92f,i==0?.045f:.124f,.14f));
                bronze.Timber(new(0,6.53f,end*5.005f),new(8.78f,1.40f,.165f));
                greenwork.Timber(new(0,6.53f,end*5.103f),new(8.63f,1.254f,.078f));
                foreach(int s in new[]{-1,1})
                {
                    bronze.Timber(new(0,6.53f+s*.536f,end*5.152f),new(8.43f,.028f,.025f));
                    bronze.Timber(new(s*4.02f,6.53f,end*5.157f),new(.19f,.19f,.046f),45);
                }
            }
            // Louvered ridge ventilator with a four-sided cap.
            fascia.Timber(new(0,10.75f,0),new(2.53f,.21f,2.53f));
            iron.Timber(new(0,11.36f,0),new(2.18f,1.33f,2.18f));
            foreach(int s in new[]{-1,1})
            {
                foreach(int k in new[]{-1,1})
                    fascia.Timber(new(s*1.07f,11.39f,k*1.07f),new(.18f,1.37f,.18f));
                for(int i=0;i<6;i++)
                {
                    float y=10.96f+i*.183f;
                    plank.Timber(new(0,y,s*1.13f),new(1.98f,.12f,.18f),0,s*32);
                    plank.Timber(new(s*1.13f,y,0),new(.18f,.12f,1.98f),-s*32);
                }
            }
            fascia.Timber(new(0,12.05f,0),new(2.65f,.17f,2.65f));
            for(int i=0;i<14;i++)
            {
                float w=2.93f-i*.2f;
                roof.Timber(new(0,12.19f+i*.058f,0),new(w,.078f,w));
            }
            bronze.Timber(new(0,13.23f,0),new(.106f,.71f,.106f));
            bronze.Timber(new(0,13.61f,0),new(.24f,.24f,.24f),45);
            Block(new(0,11.4f,0),new(2.37f,1.5f,2.37f));
            var lightFinish=FarmWorld.Mat(Palette.Gold);
            lightFinish.EnableKeyword("_EMISSION");
            lightFinish.SetColor("_EmissionColor",new Color(2.3f,1.14f,.32f));
            // Caged pendant lamps along both sides of the lane.
            foreach(int s in new[]{-1,1})
            foreach(int j in new[]{-1,0,1})
            {
                float x=4.88f*s,z=j*4.55f;
                iron.Timber(new(x,5.58f,z),new(.05f,.69f,.05f));
                glow.Timber(new(x,5.095f,z),new(.24f,.32f,.24f));
                for(int i=0;i<8;i++)
                {
                    float a=i*Mathf.PI/4;
                    iron.Timber(new(x+.18f*Mathf.Cos(a),5.1f,z+.18f*Mathf.Sin(a)),new(.027f,.4f,.027f));
                }
                foreach(float y in new[]{4.91f,5.28f})
                    iron.Timber(new(x,y,z),new(.405f,.056f,.405f));
                greenwork.Timber(new(x,5.34f,z),new(.55f,.091f,.55f));
                if(j==0)
                {
                    var bulb=new GameObject("Receiving lane light").AddComponent<Light>();
                    bulb.transform.SetParent(bay,false);bulb.transform.localPosition=new(x,4.71f,z);
                    bulb.color=new(1,.69f,.36f);bulb.intensity=2.7f;bulb.range=6.5f;
                    bulb.renderMode=LightRenderMode.ForceVertex;
                }
            }
            Mount("Weathered redwood",plank,FarmWorld.PbrMat(new(.98f,.54f,.52f),"barn_paint",0,.008f,Vector2.one),true,true);
            Mount("Board battens",rib,FarmWorld.PbrMat(new(.57f,.33f,.31f),"barn_paint",0,.008f,Vector2.one),true);
            Mount("Oak trusses",timber,oak);
            Mount("Painted cornice",fascia,cream);
            Mount("Galvanized gambrel",roof,FarmWorld.PbrMat(new(.48f,.62f,.72f),"corrugated_metal",.33f,.01f,Vector2.one),true,true);
            Mount("Wrought fittings",iron,FarmWorld.Mat(new Color(.112f,.092f,.084f),.42f),true);
            Mount("Sash lights",pane,new Material(Resources.Load<Shader>("LoftWindow")),true);
            Mount("Lamp glass",glow,lightFinish,true);
            Mount("Foundry brass",bronze,brass);
            Mount("Forest enamel",greenwork,green);
            Mount("Loading deck",floor,FarmWorld.PbrMat(new(.78f,.54f,.43f),"farm_wood",0,.008f,new(1,1)),true);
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
