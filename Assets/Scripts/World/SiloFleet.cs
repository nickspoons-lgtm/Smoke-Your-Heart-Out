using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class SiloFleet : MonoBehaviour
    {
        static readonly Vector3 Dock=new(-51.62f,0,-20.45f);
        public static bool Near(Vector3 p)=>(p-Dock).sqrMagnitude<7;
        public static int Capacity(int n)=>n switch {0=>0,1=>120,2=>840,3=>4200,4=>GameData.Goal/1000,5=>GameData.Goal/100,_=>GameData.Goal/10};
        public static int Load(int n)=>n switch {0=>0,1=>12,2=>36,3=>120,4=>420,5=>1400,_=>4200};
        public static int Speed(int n)=>n switch {0=>0,1=>8,2=>11,3=>15,4=>21,5=>30,_=>42};

        public static void Store(GameManager g)
        {
            var d=g.Data;
            int count=GameManager.Transfer(ref d.bud,ref d.goldenBud,ref d.siloBud,ref d.siloGold,Capacity(d.silo)-d.Stored);
            g.HUD.Toast(count>0?$"Stored {count:N0} bud":d.silo==0?"Press F to buy a silo bin.":
                d.Stored>=Capacity(d.silo)?"Silo full.":"No loose bud to store.");
            if(count>0)g.Notify();
        }

        public static void Collect(GameManager g)
        {
            var d=g.Data;
            int count=GameManager.Transfer(ref d.siloBud,ref d.siloGold,ref d.bud,ref d.goldenBud,g.HarvestCapacity-d.bud-d.goldenBud);
            g.HUD.Toast(count>0?$"Collected {count:N0} bud":d.silo==0?"Press F to buy a silo bin.":d.Stored==0?"Silo empty. Shift + E stores loose bud.":"Your crate is full.");
            g.Notify();
        }

        class Worker
        {
            public Transform body,head,hinge,sprig;
            public Arm[] arms=new Arm[2];
            public Ram[] lift=new Ram[2];
            public Transform[] lights=new Transform[6];
            public float open,cycle,unload;
            public Transform[] layers=new Transform[5];
            public Transform[] rollers=new Transform[6];
            public int target=-1,cursor;
            public bool returning,greeted;
            public float delay;
        }
        readonly Worker[] team=new Worker[6];
        Transform gauge;
        Material steel,paint,tread,iris,leaf,cream,signInk;
        readonly System.Collections.Generic.List<Mesh> parts=new();
        Mesh basket,lens;
        readonly Mesh[] buds=new Mesh[5];
        Mesh Keep(Mesh mesh){parts.Add(mesh);return mesh;}
        static Transform Child(Transform parent,string label,Vector3 p)
        {
            var part=new GameObject(label).transform;
            part.SetParent(parent,false);part.localPosition=p;
            return part;
        }

        void Start()
        {
            steel=FarmWorld.Mat(new Color(.18f,.24f,.27f),.55f);
            paint=Enamel();
            Fabricate();
            tread=FarmWorld.Mat(new Color(.035f,.029f,.052f));
            iris=FarmWorld.Mat(new Color(.04f,.81f,.94f));
            iris.EnableKeyword("_EMISSION");iris.SetColor("_EmissionColor",new Color(.02f,.85f,1.1f));
            leaf=FarmWorld.Mat(new Color(.25f,.68f,.09f));
            cream=FarmWorld.Mat(new Color(1,.78f,.49f));
            var station=Child(transform,"Silo dispatch",Dock);
            var box=station.gameObject.AddComponent<BoxCollider>();
            box.size=new(2.1f,1.9f,1.17f);box.center=new(0,.95f,-.26f);
            var casing=Child(station,"Cast housing",Vector3.zero);
            casing.localRotation=Quaternion.Euler(0,-90,0);
            Keep(Shell(casing,"Flared housing",paint,new(0,-.88f,.17f,.91f,.16f),new(.16f,-.9f,.24f,1.06f,.17f),
                new(.24f,-.9f,.22f,1.01f,.15f),new(1.76f,-.91f,.22f,1.01f,.15f),new(1.97f,-.8f,.19f,.94f,.19f),new(2.05f,-.73f,.11f,.81f,.21f)));
            var tubes=new FarmCraft();
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                tubes.Tube(30,t=>new(s*1.04f,.48f+.98f*t,.25f*Mathf.Sin(t*3.14159f)-.21f),.052f,Vector3.right);
                tubes.Tube(18,t=>new(s*.736f,.53f+.17f*t*t,.14f+.5f*t),.032f,Vector3.right);
            }
            tubes.Tube(30,t=>new(0,1.97f+.55f*Mathf.Sin(t*1.58f),-.31f-.94f*(1-Mathf.Cos(t*1.58f))),.21f,Vector3.right,24);
            FarmCraft.Mount(station,Keep(tubes.Bake("Feed pipe and rails")),steel,default);
            RoundedPart(station,"Hatch",new(0,1,.13f),new(1.38f,1.2f,.19f),steel);
            RoundedPart(station,"Chute",new(0,.48f,.34f),new(1.54f,.16f,.62f),cream);
            gauge=RoundedPart(station,"Stock",new(0,.74f,.24f),new(1,1,1),leaf);
            foreach(int side in new[]{-1,1})
            {
                RoundedPart(station,"Channel",new(side*.861f,.91f,.167f),new(.094f,1.45f,.094f),steel);
                for(int j=0;j<6;j++)RoundedPart(station,"Tick",new(side*.72f,.62f+j*.18f,.258f),new(.133f,.038f,.033f),cream);
            }
            var sign=Child(station,"Dispatch sign",new(0,1.82f,.25f));
            sign.localRotation=Quaternion.Euler(0,180,0);
            var label=sign.gameObject.AddComponent<TextMesh>();
            label.text="F   SILO & ROBOTS";label.anchor=TextAnchor.MiddleCenter;
            label.font=Resources.Load<Font>("Fonts/Rye-Regular");
            signInk=new Material(Shader.Find("UI/Default")){mainTexture=label.font.material.mainTexture};
            label.GetComponent<MeshRenderer>().sharedMaterial=signInk;
            label.fontSize=72;label.characterSize=.02f;label.color=new Color(.09f,.055f,.04f);
        }



        Worker Build(int i)
        {
            var paint=liveries[i]=Enamel(i,Patina[i]);
            var b=Child(transform,"Picker "+(i+1),Dock+new Vector3((i-2.5f)*1.45f,0,2));
            var head=Child(b,"Scanner",new(0,1.14f,.24f));
            var cast=Child(b,"Monocoque",default);
            cast.localRotation=Quaternion.Euler(0,-90,0);
            Keep(Shell(cast,"Enamel cowling",paint,new(.235f,-.73f,.41f,.289f,.117f),new(.39f,-.8f,.56f,.416f,.128f),
                new(.68f,-.79f,.57f,.47f,.122f),new(.81f,-.76f,.51f,.421f,.153f),new(.86f,-.71f,.435f,.374f,.16f)));
            RoundedPart(b,"Neck",new(0,.91f,.19f),new(.19f,.45f,.18f),steel);
            var hood=Child(head,"Optical pod",default);
            hood.localRotation=Quaternion.Euler(0,-90,0);
            Keep(Shell(hood,"Milled pod",paint,new(-.249f,-.13f,.165f,.303f,.121f),new(-.176f,-.23f,.211f,.393f,.135f),
                new(.04f,-.268f,.22f,.428f,.167f),new(.216f,-.213f,.238f,.399f,.135f),new(.271f,-.164f,.144f,.326f,.129f)));
            if(!lens)lens=Keep(ProceduralArt.BuildLatheMesh("Focus ring",new Vector2[]{new(.217f,0),new(.252f,.018f),
                new(.264f,.053f),new(.247f,.066f),new(.247f,.10f),new(.268f,.123f),new(.269f,.142f),new(.242f,.164f),new(.19f,.158f),new(.175f,.106f)},48));
            FarmCraft.Mount(head,lens,steel,new(0,0,.195f)).localRotation=Quaternion.Euler(90,0,0);
            Transform Disc(Transform t,Vector3 p,float size,Material m,float angle=90)
            {
                var part=PrimitivePart(t,PrimitiveType.Cylinder,"Housing",p,new(size,.067f,size),m);
                part.localRotation=Quaternion.Euler(angle,0,90-angle);return part;
            }

            Disc(head,new(0,0,.29f),.4f,tread);
            Disc(head,new(0,0,.33f),.30f,iris);
            Disc(head,new(.025f,0,.35f),.18f,tread);
            Disc(head,new(.06f,.062f,.36f),.06f,cream);
            RoundedPart(head,"Sunshade",new(0,.26f,.14f),new(.92f,.065f,.56f),steel);
            RoundedPart(head,"Brow",new(0,.29f,.16f),new(.932f,.042f,.573f),paint);
            RoundedPart(b,"Apron",new(0,.55f,.556f),new(.68f,.343f,.071f),steel);
            for(int n=-2;n<=2;n++)
                RoundedPart(b,"Louver",new(0,.55f+n*.056f,.603f),new(.57f,.022f,.055f),tread);
            RoundedPart(b,"Bumper",new(0,.342f,.6f),new(.91f,.111f,.143f),cream);
            RoundedPart(b,"Aerial",new(-.383f,1.226f,-.28f),new(.027f,.741f,.027f),steel);
            PrimitivePart(b,PrimitiveType.Sphere,"Beacon",new(-.383f,1.62f,-.28f),Vector3.one*.102f,iris);
            var robot=new Worker();
            for(int side=-1;side<=1;side+=2)
            {
                Disc(head,new(.405f*side,0,0),.31f,steel,0);
                Disc(head,new(.436f*side,0,0),.224f,cream,0);
                Disc(head,new(.456f*side,0,0),.113f,tread,0);
                Disc(b,new(.393f*side,.683f,.556f),.103f,iris);
                RoundedPart(b,"Mudguard",new(.553f*side,.616f,0),new(.314f,.076f,1.294f),paint);
                RoundedPart(b,"Rail",new(.562f*side,.66f,0),new(.124f,.049f,1.05f),steel);
                RoundedPart(b,"Track",new(.52f*side,.265f,0),new(.29f,.51f,1.28f),tread);
                for(int k=-1;k<=1;k++)
                {
                    var roller=Disc(b,new(.64f*side,.256f,.41f*k),.35f,steel,0);
                    robot.rollers[(side+1)*3/2+k+1]=roller;
                    RoundedPart(roller,"Axle",new(0,-side*1.02f,0),new(.46f,.29f,.46f),paint);
                    RoundedPart(roller,"Bolt",new(0,-side*1.23f,.24f),new(.14f,.16f,.13f),cream);
                }
                for(int j=0;j<5;j++)
                    RoundedPart(b,"Grip",new(.52f*side,.079f+j*.095f,.64f),new(.31f,.048f,.04f),steel);
                RoundedPart(b,"Lift",new(.288f*side,.81f,.46f),new(.099f,.12f,.1f),steel);
                for(int k=-3;k<=3;k++)RoundedPart(b,"Cleat",new(.52f*side,.5f,.17f*k),new(.31f,.065f,.09f),steel);
                RoundedPart(b,"Fork",new(.34f*side,.29f,.68f),new(.117f,.14f,.71f),paint);
            }
            if(!basket)
            {
                basket=Keep(FarmCraft.Basket());
                
                for(int k=0;k<5;k++)buds[k]=Keep(FarmCraft.Crop(k));
            }
            Vector3 seat=new(0,.853f,-.53f);
            FarmCraft.Mount(b,basket,chrome,seat);
            for(int k=0;k<5;k++)
            {
                robot.layers[k]=FarmCraft.Mount(b,buds[k],GetComponent<FarmWorld>().FlowerFinish,seat);
                robot.layers[k].gameObject.SetActive(false);
            }
            robot.body=b;robot.head=head;
            optics.Fit(head);
            FitTools(robot,paint);
            Pose(robot,0,0);
            return robot;
        }

        static void Fill(Worker bot,int stock,int capacity)
        {
            float layers=5f*stock/capacity;
            for(int k=0;k<5;k++)
            {
                var part=bot.layers[k];
                float f=Mathf.Clamp01(layers-k);
                if(part.gameObject.activeSelf!=(f>0))part.gameObject.SetActive(f>0);
                if(f==0)continue;
                float height=.37f+.63f*f;
                part.localScale=new(1,height*.84f,1);
                part.localPosition=new(0,.853f+.106f*k*(1-height)*.84f,-.53f);
            }
        }

        static Vector3 Plot(int id)=>new((id%FarmWorld.PlantsPerRow-(FarmWorld.PlantsPerRow-1)*.5f)*MillionPlantFieldRenderer.SpacingX,0,
            FarmWorld.RowStart+id/FarmWorld.PlantsPerRow*MillionPlantFieldRenderer.SpacingZ);

        bool Find(Worker bot,FarmWorld world,int i)
        {
            // Search 32-row strips outwards from each machine's home column.
            int width=FarmWorld.PlantsPerRow;
            for(int j=0;j<4096 && bot.cursor<GameData.Goal;j++)
            {
                int n=bot.cursor++;
                int strip=n/(32*width);
                int height=Mathf.Min(32,FarmWorld.CropRows-32*strip);
                int local=n%(32*width);
                int offset=local/height;
                int col=(width+width/2-59+i*8+(offset%2==0?offset/2:-(offset+1)/2))%width;
                int id=(32*strip+local%height)*width+col;
                if(world.IsHarvested(id))continue;
                bot.target=id;
                return true;
            }
            return false;
        }

        static float MaxCycle(float value,float step)=>value+step>=1?0:value+step;
        float nextChirp;
        internal void Recall()
        {
            for(int i=0;i<team.Length;i++)
            {
                var b=team[i]??=Build(i);
                b.body.position=Dock+new Vector3((i%3-1)*1.6f,0,1.65f+i/3*1.8f);
                b.body.rotation=Quaternion.identity;b.greeted=false;
                b.cycle=0;b.target=-1;b.cursor=0;b.returning=false;
                b.delay=Time.time+2.5f;
            }
            demoUntil=Time.time+3;
        }
        float demoUntil;
        internal void Watch(GameManager g)
        {
            var b=team[0]??=Build(0);
            b.body.position=new(-48,0,-10);b.body.rotation=Quaternion.identity;
            g.Player.PlaceForTesting(new(-47.2f,.15f,-7.7f),200);
            demoUntil=Time.time+14;
        }
        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Started || g.Paused || g.RaidActive || (g.Coop && !g.Coop.Ready))return;
            var d=g.Data;
            for(int k=0;k<6;k++)
                if(siloRings[k].gameObject.activeSelf!=(k<d.silo))siloRings[k].gameObject.SetActive(k<d.silo);
            float fill=d.Stored/(float)Mathf.Max(1,Capacity(d.silo));
            gauge.localScale=new(1.17f,.88f*fill,.04f);
            gauge.localPosition=new(0,.64f+.44f*fill,.24f);
            for(int i=0;i<d.fleet && i<team.Length;i++)
            {
                var b=team[i]??=Build(i);
                float distance=(g.Player.transform.position-b.body.position).sqrMagnitude;
                if(distance>36)b.greeted=false;
                if(distance<15 && !b.greeted && Time.time>=nextChirp && Vector3.Dot(g.Player.View.forward,b.head.position-g.Player.View.position)>0)
                {
                    b.greeted=true;nextChirp=Time.time+3.8f;
                    JuiceSystem.Instance.RobotChirp(i);
                    string greeting=i switch {0=>"Beep! Nice to see you.",1=>"Mind the treads!",2=>"Snip, snip!",3=>"On my way, boss.",4=>"Looking sharp!",_=>"Ready for another row."};
                    g.HUD.Speak(b.head,d.Stored>=Capacity(d.silo)?"Silo full! Need a hand.":b.returning?"Delivery coming through!":greeting,2.46f);
                }
                int stock=d.loads[i]+d.rareLoads[i];
                int room=Capacity(d.silo)-d.Stored;
                int limit=Load(d.fleet);
                for(int j=0;j<6;j++)
                    if(b.lights[j].gameObject.activeSelf!=(j<d.fleet))b.lights[j].gameObject.SetActive(j<d.fleet);
                if(g.Testing && Time.time<demoUntil)
                {
                    float t=Mathf.Repeat(Time.time*.32f+i*.174f,1);
                    Pose(b,Mathf.Clamp01(6*Mathf.Min(t,1-t)),t);
                    Fill(b,(int)(limit*Mathf.Repeat(t+.23f,1)),limit);
                    continue;
                }
                if(b.cycle>0)
                {
                    b.cycle=MaxCycle(b.cycle,Time.deltaTime*(1.24f+.155f*d.fleet));
                    Pose(b,b.open,b.cycle);
                    if(b.cycle>=.77f || b.cycle==0)Fill(b,stock,limit);
                    continue;
                }
                Fill(b,stock,limit);
                b.head.localRotation=Quaternion.Euler(6,19*Mathf.Sin(Time.time*3+i),0);
                if(stock>=Mathf.Min(room,limit) || (stock>0 && b.cursor>=GameData.Goal))b.returning=true;
                if(!b.returning && (b.target<0 || g.World.IsHarvested(b.target)))
                {
                    if(!Find(b,g.World,i))
                    {
                        if(b.cursor>=GameData.Goal)b.returning=true;
                        else continue;
                    }
                }
                Vector3 dest=b.returning?Dock+new Vector3((i%3-1)*1.43f,0,1.39f+(i/3)*1.67f):Plot(b.target);
                var delta=dest-b.body.position;
                bool atTarget=delta.sqrMagnitude<=.02f;
                bool needOpen=b.returning?atTarget && room>0 && stock>0:delta.sqrMagnitude<3.2f;
                b.open=Mathf.MoveTowards(b.open,needOpen?1:0,Time.deltaTime*3.5f);
                Pose(b,Mathf.SmoothStep(0,1,b.open),0);
                if(!atTarget)
                {
                    if(b.returning && b.open>0)continue;
                    b.body.rotation=Quaternion.RotateTowards(b.body.rotation,Quaternion.LookRotation(delta),Time.deltaTime*420);
                    foreach(var wheel in b.rollers)wheel.Rotate(0,Time.deltaTime*Speed(d.fleet)*318,0);
                    b.body.position=Vector3.MoveTowards(b.body.position,dest,Time.deltaTime*Speed(d.fleet));
                    continue;
                }
                if(b.returning)
                {
                    if(room<=0 || (stock>0 && b.open<1))continue;
                    if(stock>0 && (b.unload+=Time.deltaTime)<.19f)continue;
                    b.unload=0;
                    if(GameManager.Transfer(ref d.loads[i],ref d.rareLoads[i],ref d.siloBud,ref d.siloGold,room)>0)g.Notify();
                    if(d.loads[i]+d.rareLoads[i]==0 && b.cursor<GameData.Goal)b.returning=false;
                    continue;
                }
                if(b.open<1 || Time.time<b.delay)continue;
                int batch=Mathf.Min(Mathf.Min(limit,room)-stock,2*d.fleet*d.fleet);
                float reach=1.2f+d.fleet*.74f;
                if(FarmCoop.Guest)
                {
                    if(!g.Coop || g.Coop.Waiting)continue;
                    g.Coop.Request(dest,reach,batch,Vector3.zero,i);
                }
                else
                {
                    int count=g.World.HarvestBatch(dest,reach,batch,out _,out int rare,Vector3.zero);
                    d.harvested+=count;d.loads[i]+=count-rare;d.rareLoads[i]+=rare;
                    if(count>0)g.Notify();
                }
                b.cycle=.001f;
                b.delay=Time.time+.43f-.047f*d.fleet;
            }
        }

        void OnDestroy()
        {
            foreach(var coat in liveries)if(coat)Destroy(coat);
            foreach(var mesh in parts)Destroy(mesh);
            foreach(var mat in new[]{steel,paint,tread,iris,leaf,cream,chrome,signInk})if(mat)Destroy(mat);
        }
    }
}

