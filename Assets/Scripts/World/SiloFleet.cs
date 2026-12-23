using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class SiloFleet : MonoBehaviour
    {
        static readonly Vector3 Dock=new(-53.12f,0,-20.45f);
        public static bool Near(Vector3 p)=>(p-Dock).sqrMagnitude<7;
        public static int Capacity(int n)=>n switch {0=>0,1=>120,2=>420,3=>1400,4=>GameData.Goal/1000,5=>GameData.Goal/100,_=>GameData.Goal/10};
        public static int Load(int n)=>n switch {0=>0,1=>12,2=>36,3=>72,4=>140,5=>240,_=>420};
        public const float Speed=3.2f;
        static Vector3 Berth(int lane)=>Dock+new Vector3((lane%2==0?-1:1)*(1.85f+lane%4/2*1.75f),0,1.35f+lane/4*2.65f);

        public static void Collect(GameManager g)
        {
            var d=g.Data;
            int count=GameManager.Transfer(ref d.siloBud,ref d.siloGold,ref d.bud,ref d.goldenBud,g.HarvestCapacity-d.bud-d.goldenBud);
            int pickup=Mathf.Min(d.exchangeBud,Mathf.Max(0,g.HarvestCapacity-d.bud-d.goldenBud));
            d.exchangeBud-=pickup;
            d.bud+=pickup;
            count+=pickup;
            g.HUD.Toast(count>0?$"Collected {count:N0} bud":d.silo==0?"Press F to buy a silo bin.":d.Stored+d.exchangeBud==0?"Silo empty. Robots deliver their harvest here.":"Your crate is full.");
            g.Notify();
        }

        readonly string[] greetings={
            "Nice boots. Do they come in tracks?", "My other arm is a bottle opener.",
            "One eye on the job. That's all I have.", "Psst. I found another plant.",
            "I named this row Kevin.", "Got a minute? I need an oil change.",
            "Snip happens.", "Did you hear that? My good knee!",
            "I'm saving up for a second eye.", "Fresh rust. Just polished it.",
            "I dream in straight lines.", "You smell like my basket.",
            "I counted the leaves. Lost count.", "You take five. I'll take six.",
            "Beep twice if you need a lift.", "Watch your toes. I only brake for frogs.",
            "Should've been a lawn mower.", "Nice sunset. Mind if I save it?",
            "The scarecrow winked first.", "I'm on my third set of scissors.",
            "That cloud looks like a wrench.", "Want to race to the silo?",
            "Tell the tractor I said beep.", "My warranty ran out on Tuesday.",
            "I left you the tall one."
        };
        readonly System.Random chatter=new();
        int remainingLines;
        string NextGreeting()
        {
            bool restart=remainingLines==0;
            if(restart)remainingLines=greetings.Length;
            // The last line of the previous shuffle is at index zero.
            int index=chatter.Next(restart?1:0,remainingLines);
            int last=--remainingLines;
            (greetings[index],greetings[last])=(greetings[last],greetings[index]);
            return greetings[last];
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
            public MeshFilter[] belts=new MeshFilter[2];
            public float[] travel=new float[2];
            public int target=-1;
            public bool returning,greeted;
            public float delay,velocity;
        }
        Worker[] team=new Worker[6];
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
            RoundedPart(station,"Hatch",new(0,1.085f,.236f),new(1.38f,1.2f,.19f),steel);
            RoundedPart(station,"Chute",new(0,.48f,.455f),new(1.54f,.16f,.62f),cream);
            gauge=RoundedPart(station,"Stock",new(0,.74f,.371f),new(1,1,1),leaf);
            foreach(int side in new[]{-1,1})
            {
                RoundedPart(station,"Channel",new(side*.861f,.91f,.245f),new(.094f,1.45f,.094f),steel);
                for(int j=0;j<6;j++)RoundedPart(station,"Tick",new(side*.72f,.62f+j*.18f,.36f),new(.133f,.038f,.033f),cream);
            }
            RoundedPart(station,"Porcelain plate",new(0,1.84f,.25f),new(1.84f,.28f,.09f),cream);
            var sign=Child(station,"Dispatch sign",new(0,1.84f,.312f));
            sign.localRotation=Quaternion.Euler(0,180,0);
            var label=sign.gameObject.AddComponent<TextMesh>();
            label.text="F   SILO & ROBOTS";label.anchor=TextAnchor.MiddleCenter;
            label.font=Resources.Load<Font>("Fonts/Rye-Regular");
            signInk=new Material(Shader.Find("UI/Default")){mainTexture=label.font.material.mainTexture};
            label.GetComponent<MeshRenderer>().sharedMaterial=signInk;
            label.fontSize=72;label.characterSize=.02f;label.color=new Color(.09f,.055f,.04f);
        }



        // Share belt poses across the entire fleet. The larger grouser on
        // every third shoe makes the motion readable even at cruising speed.
        const float radius=.226f, span=.82f, arc=Mathf.PI*radius, pitch=(2*span+2*arc)/18;
        readonly Mesh[] links=new Mesh[60];
        Mesh Shoes(int phase)
        {
            if(links[phase])return links[phase];
            var batch=new TimberBatch();
            for(int j=0;j<18;j++)
            {
                float s=(j+phase*3f/links.Length)*pitch;
                float a,z,y;
                if(s<span){a=0;z=s-span/2;y=radius;}
                else if(s<span+arc)
                {
                    a=(s-span)/radius;
                    y=Mathf.Cos(a)*radius;z=span/2+Mathf.Sin(a)*radius;
                }
                else if(s<2*span+arc){a=Mathf.PI;y=-radius;z=span/2-(s-span-arc);}
                else
                {
                    a=Mathf.PI+(s-2*span-arc)/radius;
                    y=Mathf.Cos(a)*radius;z=-span/2+Mathf.Sin(a)*radius;
                }
                Vector3 center=new(0,y,z);
                float angle=a*Mathf.Rad2Deg;
                batch.Timber(center,new(.322f,.042f,.138f),0,angle);
                if(j%3==0)batch.Timber(center+new Vector3(0,Mathf.Cos(a),Mathf.Sin(a))*.03f,new(.346f,.026f,.052f),0,angle);
            }
            return links[phase]=Keep(batch.Bake("Steel track shoes"));
        }
        void DriveTracks(Worker bot,float step,float turn)
        {
            for(int side=0;side<2;side++)
            {
                float run=step+(side==0?.52f:-.52f)*turn;
                float distance=bot.travel[side]=Mathf.Repeat(bot.travel[side]+run,pitch*3);
                bot.belts[side].sharedMesh=Shoes(Mathf.FloorToInt(distance*links.Length/(pitch*3))%links.Length);
                for(int k=0;k<3;k++)bot.rollers[side*3+k].Rotate(0,run/.175f*Mathf.Rad2Deg,0);
            }
        }

        Worker Build(int i)
        {
            int style=i%liveries.Length;
            var paint=liveries[style]??=Enamel(style,Patina[style]);
            paint.SetFloat("_Antique",1);
            var b=Child(transform,"Picker "+(i+1),Berth(i%4));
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
                var axle=new Vector3(.52f*side,.27f,0);
                RoundedPart(b,"Track",axle,new(.282f,.416f,span),tread);
                for(int end=-1;end<=1;end+=2)
                {
                    var rim=Disc(b,axle+Vector3.forward*(end*span/2),.416f,tread,0);
                    rim.localScale=new(.416f,.141f,.416f);
                }
                robot.belts[(side+1)/2]=FarmCraft.Mount(b,Shoes(0),steel,axle).GetComponent<MeshFilter>();
                for(int k=-1;k<=1;k++)
                {
                    var roller=Disc(b,new(.64f*side,.27f,.41f*k),.35f,steel,0);
                    robot.rollers[(side+1)*3/2+k+1]=roller;
                    RoundedPart(roller,"Axle",new(0,-side*1.02f,0),new(.46f,.29f,.46f),paint);
                    RoundedPart(roller,"Bolt",new(0,-side*1.23f,.24f),new(.14f,.16f,.13f),cream);
                }
                RoundedPart(b,"Lift",new(.288f*side,.81f,.46f),new(.099f,.12f,.1f),steel);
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

        readonly System.Collections.Generic.HashSet<int> reservations=new();
        void Release(Worker bot)
        {
            if(bot.target>=0)reservations.Remove(bot.target);
            bot.target=-1;
        }

        static float MaxCycle(float value,float step)=>value+step>=1?0:value+step;
        float nextChirp,nextDeparture;
        internal void Recall()
        {
            for(int i=0;i<6;i++)
            {
                var b=team[i]??=Build(i);
                b.body.position=Berth(i);
                b.body.rotation=Quaternion.identity;b.greeted=false;
                b.cycle=0;Release(b);b.returning=false;
                b.delay=Time.time+2.5f;
            }
            demoUntil=Time.time+3;
        }
        float demoUntil;
        internal void Watch(GameManager g)
        {
            var b=team[0]??=Build(0);
            Release(b);b.cycle=0;b.returning=false;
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
            gauge.gameObject.SetActive(fill>0);
            gauge.localScale=new(1.17f,Mathf.Max(.01f,.88f*fill),.04f);
            gauge.localPosition=new(0,.64f+.44f*fill,.371f);
            d.EnsureCargo();
            if(team.Length<d.fleet)System.Array.Resize(ref team,d.fleet);
            int tier=Mathf.Clamp(d.silo,1,6);
            int waiting=0;
            for(int i=0;i<d.fleet;i++)
            {
                if(team[i]==null)
                {
                    if(Time.time<nextDeparture)break;
                    team[i]=Build(i);
                    nextDeparture=Time.time+.39f;
                }
                var b=team[i];
                float distance=(g.Player.transform.position-b.body.position).sqrMagnitude;
                bool visible=distance<110*110;
                if(b.body.gameObject.activeSelf!=visible)b.body.gameObject.SetActive(visible);
                if(distance>36)b.greeted=false;
                if(distance<15 && !b.greeted && Time.time>=nextChirp && Vector3.Dot(g.Player.View.forward,b.head.position-g.Player.View.position)>0)
                {
                    b.greeted=true;nextChirp=Time.time+3.8f;
                    JuiceSystem.Instance.RobotChirp(i%6);
                    g.HUD.Speak(b.head,d.Stored>=Capacity(d.silo)?"Silo full! Need a hand.":b.returning?"Delivery coming through!":NextGreeting(),2.85f);
                }
                int stock=d.loads[i]+d.rareLoads[i];
                int room=Capacity(d.silo)-d.Stored;
                int limit=Load(tier);
                for(int j=0;j<6;j++)
                    if(b.lights[j].gameObject.activeSelf!=(j<tier))b.lights[j].gameObject.SetActive(j<tier);
                if(g.Testing && Time.time<demoUntil)
                {
                    float t=Mathf.Repeat(Time.time*.235f+i*.174f,1);
                    Pose(b,Mathf.Clamp01(6*Mathf.Min(t,1-t)),t);
                    Fill(b,(int)(limit*Mathf.Repeat(t+.23f,1)),limit);
                    continue;
                }
                if(b.cycle>0)
                {
                    b.cycle=MaxCycle(b.cycle,Time.deltaTime*(.76f+.048f*tier));
                    b.head.localRotation=Quaternion.Slerp(b.head.localRotation,Quaternion.Euler(18-15*Mathf.Sin(b.cycle*Mathf.PI),0,0),1-Mathf.Exp(-5*Time.deltaTime));
                    Pose(b,b.open,b.cycle);
                    if(b.cycle>=.77f || b.cycle==0)Fill(b,stock,limit);
                    continue;
                }
                Fill(b,stock,limit);
                // Heavy scanner follows the next cut and settles while travelling.
                float sweep=7*Mathf.Sin(Time.time*.82f+i*2.31f);
                b.head.localRotation=Quaternion.Slerp(b.head.localRotation,
                    Quaternion.Euler(4+14*b.open,sweep*(1-b.open),0),1-Mathf.Exp(-3*Time.deltaTime));
                if(stock>=Mathf.Min(room,limit))b.returning=true;
                else if(b.returning && stock==0 && g.World.Survey.Remaining>reservations.Count)b.returning=false;
                if(b.returning || (b.target>=0 && g.World.IsHarvested(b.target)))Release(b);
                if(b.target<0 && g.World.Survey.Remaining<=reservations.Count)b.returning=true;
                if(!b.returning && b.target<0)
                {
                    b.target=g.World.Survey.NearestAvailable(b.body.position,reservations);
                    if(b.target>=0)reservations.Add(b.target);
                    else b.returning=true;
                }
                Vector3 dest=b.returning?Berth(room<=0?waiting++:i%4):Plot(b.target);
                var delta=dest-b.body.position;
                bool atTarget=delta.sqrMagnitude<=.02f;
                bool needOpen=b.returning?atTarget && room>0 && stock>0:delta.sqrMagnitude<3.2f;
                b.open=Mathf.MoveTowards(b.open,needOpen?1:0,Time.deltaTime*1.7f);
                if(visible)Pose(b,Mathf.SmoothStep(0,1,b.open),0);
                if(!atTarget)
                {
                    if(b.returning && b.open>0)continue;
                    float yaw=b.body.eulerAngles.y;
                    b.body.rotation=Quaternion.RotateTowards(b.body.rotation,Quaternion.LookRotation(delta),Time.deltaTime*128);
                    float pace=Speed*Mathf.Clamp01(Vector3.Dot(b.body.forward,delta.normalized));
                    b.velocity=Mathf.MoveTowards(b.velocity,pace,Time.deltaTime*5f);
                    float step=Mathf.Min(delta.magnitude,Time.deltaTime*b.velocity);
                    if(visible)DriveTracks(b,step,Mathf.DeltaAngle(yaw,b.body.eulerAngles.y)*Mathf.Deg2Rad);
                    b.body.position=Vector3.MoveTowards(b.body.position,dest,step);
                    continue;
                }
                b.velocity=0;
                if(b.returning)
                {
                    if(room<=0 || (stock>0 && b.open<1))continue;
                    if(stock>0 && (b.unload+=Time.deltaTime)<.19f)continue;
                    b.unload=0;
                    if(GameManager.Transfer(ref d.loads[i],ref d.rareLoads[i],ref d.siloBud,ref d.siloGold,room)>0)g.Notify();
                    if(d.loads[i]+d.rareLoads[i]==0 && g.World.Survey.Remaining>reservations.Count)b.returning=false;
                    continue;
                }
                if(b.open<1 || Time.time<b.delay)continue;
                int batch=Mathf.Min(Mathf.Min(limit,room)-stock,3*tier*tier);
                float reach=1.2f+tier*.95f;
                if(FarmCoop.Guest)
                {
                    if(!g.Coop || g.Coop.Waiting)continue;
                    g.Coop.Request(dest,reach,batch,Vector3.zero,i);
                }
                else
                {
                    int count=g.World.HarvestBatch(dest,reach,batch,out _,out int rare,Vector3.zero);
                    g.CreditStrain(g.World.HarvestBonus);
                    d.harvested+=count;d.loads[i]+=count-rare;d.rareLoads[i]+=rare;
                    if(count>0)g.Notify();
                }
                b.cycle=.001f;
                b.delay=Time.time+.43f-.047f*tier;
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

