using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class SiloFleet : MonoBehaviour
    {
        static readonly Vector3 Dock=new(-53.12f,0,-20.45f);
        public static bool Near(Vector3 p)=>(p-Dock).sqrMagnitude<7;
        public static int Capacity(int n)=>n switch {0=>12,1=>120,2=>420,3=>1400,4=>GameData.Goal/1000,5=>GameData.Goal/100,_=>GameData.Goal/10};
        public static int Load(int n)=>n switch {0=>0,1=>12,2=>36,3=>72,4=>140,5=>240,_=>420};
        public const float Speed=3.2f;
        static Vector3 Berth(int lane)=>Dock+new Vector3((lane%2==0?-1:1)*(1.5f+lane%4/2*1.8f),0,5.35f+lane/4*2.65f);

        // Run after shop shipments so the backpack never starves the inline press.
        void LateUpdate()
        {
            var g=GameManager.Instance;
            if(!g || !g.Started || g.Paused || g.RaidActive || (g.Coop && !g.Coop.Ready))return;
            var d=g.Data;
            if(!d.directDelivery || d.Stored+d.exchangeBud==0 || d.bud+d.goldenBud>=g.HarvestCapacity)return;
            Collect(g,true);
        }

        public static void Collect(GameManager g,bool automatic=false)
        {
            var d=g.Data;
            int room=g.HarvestCapacity-d.bud-d.goldenBud;
            // Leave the next shop shipment in the silo while shelves need filling.
            if(automatic && d.pipeline>0 && d.marketOwned)
                room=Mathf.Min(room,d.siloGold+Mathf.Max(0,d.siloBud-Mathf.Min(42,BackMarket.FreeShelves(d))));
            int count=GameManager.MoveStock(ref d.siloLot,ref d.bagLot,ref d.siloBud,ref d.siloGold,ref d.bud,ref d.goldenBud,room);
            int pickup=Mathf.Min(d.exchangeBud,Mathf.Max(0,g.HarvestCapacity-d.bud-d.goldenBud));
            d.exchangeBud-=pickup;
            d.bud+=pickup;
            count+=pickup;
            if(count==0 && automatic)return;
            if(!automatic)g.HUD.Toast(count>0?$"Collected {count:N0} bud":d.silo==0 && d.fleet==0?"Buy a robot or a silo bin.":d.Stored+d.exchangeBud==0?"Silo empty. Robots deliver their harvest here.":"Your crate is full.");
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
            "I left you the tall one.",
            "Did you hear that click?",
            "I meant to do that.",
            "I keep finding bolts. I hope they're not mine.",
            "Spare a washer?",
            "That's my good side.",
            "Watch the antenna.",
            "I squeak in B flat.",
            "That rattle has a name.",
            "Just checked my brakes. Still squeaky.",
            "Found my missing nut!",
            "Torque looks good on me.",
            "The dent came standard.",
            "Vintage? I'll take it.",
            "Paint's still wet. Probably.",
            "I was blue once.",
            "Can you buff this out?",
            "Check out my pinstripes.",
            "This scratch tells a story.",
            "Rust is my winter coat.",
            "My hinges need a spa day.",
            "Hand me the short wrench.",
            "Lefty loosey ,right?",
            "I misplaced my manual.",
            "Service light's just festive.",
            "Don't tell the mechanic.",
            "I closed my shutter. What'd I miss?",
            "Smile for the lens.",
            "You're a little blurry.",
            "My iris just rebooted.",
            "Is that a new hat?",
            "I spy a tall one.",
            "Zooming in on lunch.",
            "I can see my reflection!",
            "Lens check. Hold still.",
            "You look taller up close.",
            "Anyone seen my monocle?",
            "I only need one contact.",
            "Stop moving the horizon.",
            "I can see pollen on your sleeve.",
            "Did you polish my glass?",
            "Caught you looking.",
            "My focus is impeccable.",
            "There's pollen on my face.",
            "Try my wide angle.",
            "Got a cloth handy?",
            "Is that a speck or a bird?",
            "Night vision costs extra.",
            "I'm saving that picture.",
            "Say cheese. Or compost.",
            "You fill my viewfinder.",
            "Mind the little wheels.",
            "Tracks freshly combed.",
            "Nice stride ,two legs.",
            "Got room for a U-turn?",
            "Skipping leg day again.",
            "I love the feel of mud under my tracks.",
            "Gravel tickles my treads.",
            "Look at the grooves my tracks leave!",
            "That pebble's coming along.",
            "I can turn on a dime.",
            "Lost a race to a snail.",
            "Tread lightly ,they said.",
            "Caution ,wide little load.",
            "No ankles ,no problems.",
            "Want to see a donut?",
            "I'm breaking in new rubber.",
            "You walk. I rumble.",
            "I take corners personally.",
            "That hill owes me a rematch.",
            "Which way's downhill?",
            "I left tracks for you.",
            "Do footprints come in pairs?",
            "I prefer the scenic rut.",
            "This lane smells familiar.",
            "Slow is a safety feature.",
            "Fresh cut coming up.",
            "Snip before you slip.",
            "These blades sing together.",
            "Scissors beat paper. Always.",
            "Clippings for everyone!",
            "My shears need a trim.",
            "Got a stubborn stem here.",
            "That's a clean cut.",
            "Grab first. Think later.",
            "I call this move the pinch.",
            "Watch my follow-through.",
            "My claw has manners.",
            "I give excellent high threes.",
            "No handshakes during harvest.",
            "These fingers never tire.",
            "Rubber grips are a luxury.",
            "Is this your glove?",
            "Hydraulics feel springy.",
            "Maximum squeeze achieved.",
            "One tiny snip for me.",
            "My claw's left-handed.",
            "My arms disagree sometimes.",
            "I can juggle two leaves.",
            "That's precision gardening.",
            "Bet you can't cut like this.",
            "Basket check!",
            "Nothing up my sleeve.",
            "That lid shuts with authority.",
            "Smells green in there.",
            "Cargo's riding first class.",
            "I packed the corners too.",
            "Just a little more room.",
            "No loose leaves allowed.",
            "I can hear the leaves settling.",
            "There's a leaf stuck under my basket.",
            "Guess my payload.",
            "Stand clear of the latch.",
            "It fits if I wiggle.",
            "I pack the big buds first.",
            "Bottom layer's the best.",
            "No peeking under the lid.",
            "That clunk means secure.",
            "I deliver in bulk.",
            "Another leaf for the pile.",
            "My back feels expensive.",
            "This basket was a gift.",
            "Everything's tucked in.",
            "How's my packing?",
            "I stack the stems sideways.",
            "Don't sit on the cargo.",
            "The silo echoes beautifully.",
            "Meet me by the tanks.",
            "That bin knows my name.",
            "I count trips for fun.",
            "Yellow means home.",
            "The ladder's just for you.",
            "Nice rivets on that tower.",
            "I dream of bigger bins.",
            "I know the way by smell.",
            "That's my favorite dispenser.",
            "I wave at the pipe.",
            "Gravity handles unloading.",
            "This farm needs a slide.",
            "I hear the press working.",
            "That bend looks new.",
            "I'm friends with the valves.",
            "Pipes get all the shortcuts.",
            "I voted for a conveyor.",
            "Send my regards to storage.",
            "The gauge winked at me.",
            "I could live in that silo.",
            "Think it holds soup?",
            "That tank has great posture.",
            "Another round trip awaits.",
            "See you at the dock.",
            "Who planted all this?",
            "Row sweet row.",
            "Found another green one.",
            "That's a lot of leaves.",
            "This one's taller than me.",
            "I named this patch Tuesday.",
            "I think they grow at lunch.",
            "We could use a map.",
            "Just me and the stems.",
            "Does the field ever end?",
            "I measured it in beeps.",
            "These rows have secrets.",
            "Look at that canopy.",
            "My favorite color is harvest.",
            "A little shade at last.",
            "I like the orange ones.",
            "Purple looks good out here.",
            "Red means ripe ,maybe.",
            "Somebody ordered extra green.",
            "This one's waving at me.",
            "I can smell the next row.",
            "That's a fine little sprout.",
            "The roots can stay.",
            "Plants love my humming.",
            "Call me the leaf inspector.",
            "Forecast says more dirt.",
            "Rain on tin. My favorite.",
            "Did you hear that thunder?",
            "I brought my own umbrella.",
            "My seals are holding.",
            "Puddles have a speed limit.",
            "I'm waterproof-ish.",
            "The clouds look heavy.",
            "Wind's got the leaves dancing.",
            "Who turned on the sprinkler?",
            "That loose bolt isn't mine. I checked.",
            "Lightning took my picture!",
            "I charge extra in storms.",
            "Clouds need a tune-up.",
            "Fog makes me mysterious.",
            "I like the smell after rain.",
            "A rainbow would be nice.",
            "There's a cloud in my eye.",
            "I can taste the humidity.",
            "Fresh mud ,fresh opportunities.",
            "Solar panel's on vacation.",
            "Rain makes my paint pop.",
            "Keep the wiring dry.",
            "Thunder's got good bass.",
            "Dew keeps misting up my lens.",
            "Pretty sky today.",
            "That sunset's showing off.",
            "The moon's missing a piece.",
            "Stars look like tiny screws.",
            "Who painted the horizon?",
            "I like the pink bit.",
            "Sky's humming again.",
            "First star's mine.",
            "I wished for bearings.",
            "Evening suits this field.",
            "Do stars have batteries?",
            "Is that a satellite?",
            "The sky's waving ribbons.",
            "That's a very thin moon.",
            "I could watch this forever.",
            "I glow a little too.",
            "Night shift reporting in.",
            "My shadow got longer.",
            "The sun needs a nap.",
            "I miss the fireflies.",
            "Have you seen the sky from this row?",
            "Do you think that cloud looks like a tractor?",
            "I count stars between cuts.",
            "Pretty light on the brass.",
            "Save me a sunset.",
            "You again! Excellent.",
            "Hi ,tall friend.",
            "There goes my supervisor.",
            "You smell like fresh-cut grass.",
            "I'm glad you stopped by.",
            "Do you speak beep?",
            "That's a nice walking speed.",
            "Want to trade jobs?",
            "I've heard good things.",
            "How's the human business?",
            "Your pockets look busy.",
            "I like your confidence.",
            "Is today a big day?",
            "You're my favorite landmark.",
            "Quick ,act productive.",
            "Fancy meeting you here.",
            "I'll keep your secret.",
            "Wave if you need me.",
            "I recognize those footsteps.",
            "You have excellent balance.",
            "Thanks for checking in.",
            "I saved you a spot.",
            "Lead the way ,boss.",
            "How's your day rolling?",
            "A pleasure as usual.",
            "Beep in a minor key.",
            "Bloop was my first word.",
            "I tune my own horn.",
            "That squeal was harmony.",
            "Testing ,one two beep.",
            "My ringtone is a tractor.",
            "I know three chords.",
            "Hear that little shuffle?",
            "Music helps the gears.",
            "My tracks keep time when I hum.",
            "Request a song!",
            "I can whistle in reverse.",
            "This field has great acoustics.",
            "I prefer mellow rock.",
            "Who needs a metronome?",
            "My motor keeps the beat.",
            "I sing to the seedlings.",
            "That's my happy beep.",
            "Did I miss my solo?",
            "I play the oil drum.",
            "You take the chorus.",
            "I can do a decent cow.",
            "Beep once for yes.",
            "My volume knob's missing.",
            "Was that you humming?",
            "The tractor calls me junior.",
            "Truck looks sharp today.",
            "That combine eats a lot.",
            "Big wheels ,small talk.",
            "I let the truck win.",
            "Do tractors get birthdays?",
            "I fit under most bumpers.",
            "That horn sounds familiar.",
            "Tell the driver I waved.",
            "I like the red paint.",
            "Parking's easy at my size.",
            "Sorry, no passenger seat.",
            "Wish I had headlights.",
            "Chrome makes me blush.",
            "The combine snores loudly.",
            "Is that engine purring?",
            "I know a shortcut home.",
            "I want a little trailer.",
            "Who washed the pickup?",
            "I brake for pitchforks.",
            "That tire's taller than me.",
            "I could use a cup holder.",
            "Shotgun! Just kidding.",
            "I dream in diesel.",
            "Watch for reversing robots.",
            "I named a worm Gerald.",
            "That bee owes me rent.",
            "A beetle hitched a ride.",
            "Birds keep inspecting me.",
            "I met a very polite moth.",
            "A rabbit beat my record.",
            "Those crows know something.",
            "I once saw a fox near that barn.",
            "Ladybug on my shoulder!",
            "The ants have a solid plan.",
            "Do frogs ever clock out?",
            "I follow butterfly traffic.",
            "A sparrow stole my seat.",
            "Snails are just slow tanks.",
            "I respect the earthworms.",
            "A spider wired my basket.",
            "Crickets on the night shift.",
            "My pen pal's a pigeon.",
            "Watch out for the little guy.",
            "That cricket's out of tune.",
            "I fed a duck by accident.",
            "Squirrels have better storage.",
            "My horn sounds just like a goose.",
            "My best friend has wings.",
            "The bees voted me loudest.",
            "What's for lunch?",
            "I brought spare batteries.",
            "Coffee makes my teeth buzz.",
            "Do you eat the wrapper?",
            "I could go for a recharge.",
            "Oil with a twist ,please.",
            "I miss the breakfast bell.",
            "My fuel gauge is optimistic.",
            "I'm running on compliments.",
            "Snack break in six rows.",
            "I pack a mean lunchbox.",
            "Got any spare volts?",
            "I like my toast conductive.",
            "Can I smell that coffee?",
            "Power nap scheduled.",
            "I run best after brunch.",
            "Save me a drop of oil.",
            "I tried salad once.",
            "Does anyone deliver here?",
            "I'm still on my first charge today.",
            "My charger misses me.",
            "Just a sip of coolant.",
            "Energy levels look tasty.",
            "Can batteries get hungry?",
            "I could eat a whole watt.",
            "I like the barn lights.",
            "Who swept the porch?",
            "The fence looks straighter.",
            "I know that creaky board.",
            "Is the shop open yet?",
            "I watch the cars roll in.",
            "That clerk remembers me.",
            "He charged me for looking.",
            "I like the little jars.",
            "Any discounts for staff?",
            "The path needs tiny signs.",
            "I got lost by the house.",
            "That chimney looks cozy.",
            "I sleep near the tools.",
            "Who moved the wheelbarrow?",
            "There's a bucket in my spot.",
            "I helped build that fence.",
            "That door needs grease.",
            "I like the sound of gravel.",
            "The counter's a bit high.",
            "I saw a light upstairs.",
            "The tire rack's impressive.",
            "That tunnel looks exciting.",
            "Wave to the next customer.",
            "I know where the broom is.",
            "I calculated a hunch.",
            "My memory smells like toast.",
            "Rebooting my enthusiasm.",
            "I'm learning sarcasm.",
            "Confidence at ninety percent.",
            "My clock runs on sunshine.",
            "I dream in little squares.",
            "Do you remember yesterday?",
            "I forgot my password again.",
            "Thinking makes my fan spin.",
            "My map has a coffee stain.",
            "I updated my smile.",
            "My settings are mostly fine.",
            "I sorted the dirt by size.",
            "I can't see behind my basket.",
            "I predict another plant.",
            "I know six kinds of green.",
            "Still loading my opinion.",
            "I can count to a field.",
            "My compass likes north.",
            "One moment. Big thought.",
            "I backed up my jokes.",
            "I'm certified in guessing.",
            "I'm saving that idea.",
            "Two tracks beat four wheels.",
            "I was built on a Friday.",
            "My first job was a shelf.",
            "Grandpa was a lawn tractor.",
            "I used to guard a shed.",
            "This paint has history.",
            "I remember the first row.",
            "My serial number rhymes.",
            "I came in a wooden box.",
            "Some assembly was required.",
            "I picked my own name.",
            "The factory smelled like rain.",
            "My first beep scared me.",
            "I was almost a toaster.",
            "I grew into these tracks.",
            "I learned to turn here.",
            "I still have my first screw.",
            "They said I'd never climb.",
            "My brother sorts potatoes.",
            "My cousin runs a lift.",
            "I'm older than that gate.",
            "Once I worked indoors.",
            "I retired for ten minutes.",
            "I taught myself to wave.",
            "Nobody read my instructions.",
            "I kept the receipt.",
            "Team meeting at the stump.",
            "I called this row first.",
            "Tell the others I'm winning.",
            "My crew runs like clockwork.",
            "We share a charging cable.",
            "Nobody wants the muddy row.",
            "I drew the short straw.",
            "The new guy's very shiny.",
            "We're starting a brass band.",
            "I organize the races.",
            "Our secret handshake clicks.",
            "Are we getting more help?",
            "I know my crew by sound.",
            "You can tell my age by the squeaks.",
            "We take turns being lost.",
            "My shift buddy's a legend.",
            "I trained that one myself.",
            "We've got matching dents.",
            "I volunteered for overtime.",
            "Our team photo needs space.",
            "Everyone gets a turn.",
            "I won best posture.",
            "I keep a spare bolt in my basket.",
            "I'm in charge of morale.",
            "We voted for longer breaks.",
            "Got time for a tiny quest?",
            "Find me a smooth stone.",
            "Have you tried rolling downhill?",
            "Which leaf would you pick?",
            "Can you teach me to jump?",
            "Think I could wear a tie?",
            "What's beyond the tunnel?",
            "Can I borrow your shadow?",
            "How many rows have we cleared?",
            "Do you ever sleep upright?",
            "Can you tell us apart by our beeps?",
            "Are you good at directions?",
            "Will the plants be taller tomorrow?",
            "Can you see over the rows?",
            "Should I grow a mustache?",
            "Is the moon following us?",
            "Can I keep this twig?",
            "Do you name your tools?",
            "Ever wonder where dirt goes?",
            "Could I be a lighthouse?",
            "Is that your lucky shirt?",
            "Want to hear a secret?",
            "Can we get a farm dog?",
            "Are we nearly there yet?",
            "Same time tomorrow?",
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
            public Vector3 waypoint,routeEnd=new(float.MaxValue,0,0);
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
                if(d.rareLoads[i]==0 && distance<15 && !b.greeted && Time.time>=nextChirp && Vector3.Dot(g.Player.View.forward,b.head.position-g.Player.View.position)>0)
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
                bool courier=d.rareLoads[i]>0;
                if(courier || stock>=Mathf.Min(room,limit))b.returning=true;
                else if(b.returning && stock==0 && g.World.Survey.Remaining>reservations.Count)b.returning=false;
                if(b.returning || (b.target>=0 && g.World.IsHarvested(b.target)))Release(b);
                if(b.target<0 && g.World.Survey.Remaining<=reservations.Count)b.returning=true;
                if(!b.returning && b.target<0)
                {
                    b.target=g.World.Survey.NearestAvailable(b.body.position,reservations);
                    if(b.target>=0)reservations.Add(b.target);
                    else b.returning=true;
                }
                Vector3 dest=courier?g.Player.transform.position:b.returning?Berth(room<=0?waiting++:i%4):Plot(b.target);
                Vector3 player=g.Player.transform.position;
                player.y=0;
                if(courier)dest=PickerRoutes.Meet(player);
                bool waitingOutside=courier && dest!=player;
                Vector3 here=b.body.position;
                // Keep a corner until reached, but reroute if the player moves.
                if(!PickerRoutes.Clear(here,dest))
                {
                    if((b.waypoint-here).sqrMagnitude<.0025f || (b.routeEnd-dest).sqrMagnitude>.25f)
                    {
                        b.waypoint=PickerRoutes.Next(here,dest);
                        b.routeEnd=dest;
                    }
                    dest=b.waypoint;
                }
                else b.routeEnd=new(float.MaxValue,0,0);
                bool detour=dest==b.waypoint && b.routeEnd.x!=float.MaxValue;
                if(!courier && distance<36 && g.Player.transform.position.y<2.5f)
                {
                    // Pass on the side already occupied, away from the player's heading.
                    var heading=g.Player.transform.forward;
                    heading.y=0;heading.Normalize();
                    var right=Vector3.Cross(Vector3.up,heading);
                    float side=Vector3.Dot(here-player,right);
                    float ahead=Vector3.Dot(here-player,heading);
                    var next=Vector3.MoveTowards(here,dest,1.6f);
                    if((next-player).sqrMagnitude<3.24f || (ahead>0 && ahead<4 && Mathf.Abs(side)<1.45f))
                    {
                        var bypass=player+right*(side<0?-2.3f:2.3f)+heading*Mathf.Clamp(ahead,-1,3);
                        dest=PickerRoutes.Clear(here,bypass)?bypass:here;
                        detour=true;
                    }
                }
                var delta=dest-b.body.position;
                if((detour || waitingOutside) && delta.sqrMagnitude<.0025f){b.velocity=0;continue;}
                bool atTarget=!detour && !waitingOutside && delta.sqrMagnitude<=(courier?2.56f:.02f);
                bool needOpen=courier?atTarget && g.Player.transform.position.y<2.5f:b.returning?atTarget && room>0 && stock>0:!detour && delta.sqrMagnitude<3.2f;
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
                if(courier)
                {
                    if(!needOpen || b.open<1)continue;
                    // Trade regular cargo for space when the owner's crate is full.
                    int free=Mathf.Max(0,g.HarvestCapacity-d.bud-d.goldenBud);
                    int gift=Mathf.Min(d.rareLoads[i],free+d.bud);
                    if(gift==0)continue;
                    int swap=Mathf.Max(0,gift-free);
                    d.cargoLots[i].Add(d.bagLot.Take(swap));
                    d.bud-=swap;d.loads[i]+=swap;
                    d.goldenBud+=gift;d.rareLoads[i]-=gift;
                    b.returning=d.loads[i]+d.rareLoads[i]>0;
                    b.greeted=true;nextChirp=Time.time+3.8f;
                    JuiceSystem.Instance.RobotChirp(i%6);
                    g.HUD.Speak(b.head,"Found something special for you!",3.5f);
                    g.HUD.PopCenter($"+{gift} GOLDEN BUD",Palette.Gold);
                    g.Notify();
                    continue;
                }
                if(b.returning)
                {
                    if(room<=0 || (stock>0 && b.open<1))continue;
                    if(stock>0 && (b.unload+=Time.deltaTime)<.19f)continue;
                    b.unload=0;
                    if(GameManager.MoveStock(ref d.cargoLots[i],ref d.siloLot,ref d.loads[i],ref d.rareLoads[i],ref d.siloBud,ref d.siloGold,room)>0)g.Notify();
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
                    d.cargoLots[i].Add(g.World.CutLot);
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

