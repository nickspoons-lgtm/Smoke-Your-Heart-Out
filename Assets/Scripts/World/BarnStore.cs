using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed class BarnStore : MonoBehaviour
    {
        readonly TimberBatch wood=new(),dark=new(),pine=new(),gold=new(),cream=new(),red=new(),page=new(),ink=new(),glow=new();
        readonly List<Object> owned=new();
        readonly List<Light> lamps=new();
        Material lettering;
        public Vector3 Ledger=>transform.TransformPoint(new Vector3(0,1.19f,-.66f));
        public bool Contains(Vector3 world)
        {
            var p=transform.InverseTransformPoint(world);
            return Abs(p.x)<7.9f && p.z<6 && p.z>-5.9f && p.y<5.1f;
        }
        public bool InReach(Transform eye)
        {
            Vector3 delta=Ledger-eye.position;
            return delta.sqrMagnitude<7.29f && delta.z<0 && Vector3.Dot(eye.forward,delta.normalized)>.76f;
        }
        ChainSaw displaySaw;
        readonly FieldFork[] samples=new FieldFork[4];
        public int DisplayInReach(Transform eye)
        {
            Vector3 p=transform.InverseTransformPoint(eye.position);
            if(p.z<=.12f)return 0;
            int side=p.x>0?1:-1;
            var delta=new Vector3(side*5.268f,1.49f,-.31f)-p;
            return delta.sqrMagnitude<9 && Vector3.Dot(transform.InverseTransformDirection(eye.forward),delta.normalized)>.69f ? side : 0;
        }
        void Solid(Vector3 center,Vector3 size)
        {
            var box=gameObject.AddComponent<BoxCollider>();
            box.center=center;box.size=size;
        }
        void Bake(TimberBatch batch,string name,Material finish,bool outside=false)
        {
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(transform,false);
            if(!outside && batch!=glow)finish.shader=Resources.Load<Shader>("BarnLight");
            var mesh=batch.Bake(name);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=finish;
            owned.Add(mesh);owned.Add(finish);
        }
        void Label(string text,Vector3 position,float width)
        {
            var label=new GameObject(text).AddComponent<TextMesh>();
            label.transform.SetParent(transform,false);
            label.transform.localPosition=position;
            label.transform.localRotation=Quaternion.Euler(0,180,0);
            label.anchor=TextAnchor.MiddleCenter;
            label.font=Resources.Load<Font>("Fonts/Rye-Regular");
            label.fontSize=90;
            label.color=Palette.Cream;
            label.text=text;
            var renderer=label.GetComponent<Renderer>();
            if(!lettering)
            {
                lettering=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture};
                owned.Add(lettering);
            }
            renderer.sharedMaterial=lettering;
            label.characterSize=width/Max(.01f,renderer.localBounds.size.x);
        }
        internal void Build(Transform parent,Vector3 origin)
        {
            transform.SetParent(parent,false);
            transform.localPosition=origin;
            Solid(new(0,.022f,0),new(15.7f,.114f,12.15f));
            for(int i=-15;i<=15;i++)
                wood.Timber(new(i*.504f,.024f,0),new(.499f,.11f,12.15f));
            dark.Timber(new(0,4.96f,0),new(15.9f,.19f,12));
            dark.Timber(new(0,1.95f,-5.73f),new(15.74f,4.01f,.12f));
            for(int s=-1;s<=1;s+=2)
            {
                wood.Timber(new(s*7.716f,2.5f,0),new(.14f,4.94f,11.9f));
                for(int i=-2;i<=2;i++)
                {
                    float z=i*2.61f;
                    dark.Timber(new(s*7.43f,2.44f,z),new(.32f,4.88f,.32f));
                    dark.Beam(new(s*7.4f,3.18f,z),new(s*5.96f,4.72f,z),.218f,.279f);
                    if(s==1)dark.Timber(new(0,4.73f,z),new(15.25f,.29f,.31f));
                }
                for(int j=0;j<3;j++) Rack(s*(j*2.44f+1.22f),-5.24f,j+s+2);
                Display(s);
                for(int i=0;i<7;i++)
                {
                    float x=s*(.54f+i*.996f);
                    float y=3.55f+.5f*Pow(x/7,2);
                    float b=x+s*.996f;
                    dark.Beam(new(x,y,1.32f),new(b,3.55f+.5f*Pow(b/7,2),1.32f),.018f,.022f);
                    dark.Timber(new(x,y-.063f,1.32f),new(.069f,.153f,.073f));
                    glow.Timber(new(x,y-.17f,1.32f),new(.093f,.124f,.095f));
                }
                Lamp(s*3.42f,-1.12f,3.07f);
                Lamp(s*3.8f,3.13f,3.55f);
            }
            Lamp(0,-.16f,3.26f);
            dark.Timber(new(0,3.553f,1.32f),new(1.1f,.018f,.022f));
            red.Timber(new(0,.087f,2.35f),new(3.45f,.013f,4.58f));
            for(int s=-1;s<=1;s+=2)
            {
                cream.Timber(new(s*1.56f,.096f,2.35f),new(.076f,.005f,4.41f));
                cream.Timber(new(0,.096f,2.35f+s*2.14f),new(3.14f,.005f,.073f));
                for(int j=0;j<18;j++)
                    gold.Timber(new(s*1.403f,.098f,.388f+j*.23f),new(.105f,.006f,.105f),0,0,45);
            }
            Counter();
            EquipmentKiosk(TruckCounter,false);
            EquipmentKiosk(TractorCounter,true);
            Bake(wood,"Shop floor and shelves",FarmWorld.PbrMat(new Color(.81f,.56f,.34f),"farm_wood",0,.004f,new(2,2)));
            Bake(dark,"Walnut beams",FarmWorld.Mat(new Color(.255f,.109f,.051f),0,Resources.Load<Texture2D>("Textures/Generated/CedarGrain")));
            Bake(pine,"Enamel cabinets",FarmWorld.Mat(new Color(.024f,.23f,.189f),.18f));
            Bake(gold,"Brass fittings",FarmWorld.Mat(new Color(.94f,.502f,.097f),.45f));
            Bake(cream,"Cream stock",FarmWorld.Mat(new Color(.862f,.728f,.482f)));
            Bake(red,"Lacquer",FarmWorld.Mat(new Color(.63f,.065f,.022f)));
            Bake(ink,"Ink marks",FarmWorld.Mat(new Color(.065f,.041f,.032f)));
            Bake(page,"Ledger stock",FarmWorld.Mat(Palette.Cream,0,Resources.Load<Texture2D>("Textures/Generated/LedgerPaper")));
            var lit=FarmWorld.Mat(Palette.Gold);
            lit.EnableKeyword("_EMISSION");lit.SetColor("_EmissionColor",new Color(2,1,.35f));
            Bake(glow,"Opal lamp shades",lit);
        }
        void Display(int side)
        {
            float x=side*5.268f;
            Solid(new(x,1.47f,-.516f),new(3.64f,2.93f,1.28f));
            dark.Timber(new(x,1.48f,-1.05f),new(3.57f,2.91f,.175f));
            for(int i=-8;i<=8;i++)
                wood.Timber(new(x+i*.2f,1.46f,-.936f),new(.19f,2.75f,.071f));
            pine.Timber(new(x,.26f,-.54f),new(3.6f,.38f,1.06f));
            gold.Timber(new(x,.47f,-.54f),new(3.62f,.055f,1.09f));
            pine.Timber(new(x,2.672f,-.86f),new(3.59f,.464f,.14f));
            Label(side>0?"FIELD TOOLS":"SUPPLIES",new(x,2.674f,-.776f),side>0?2.71f:2f);
            if(side<0)
            {
                for(int row=0;row<2;row++)
                {
                    float y=.52f+row*.91f;
                    dark.Timber(new(x,y,-.49f),new(3.51f,.063f,.81f));
                    for(int j=-1;j<=1;j++)
                    {
                        float u=x+j*1.1f;
                        for(int k=0;k<4;k++)
                            wood.Timber(new(u,y+.115f+k*.154f,-.49f),new(.984f,.137f,.694f));
                        for(int sign=-1;sign<=1;sign+=2)
                            dark.Timber(new(u+sign*.4f,y+.342f,-.125f),new(.088f,.636f,.047f));
                        cream.Timber(new(u,y+.34f,-.125f),new(.36f,.208f,.027f));
                        pine.Timber(new(u,y+.34f,-.099f),new(.109f,.109f,.028f),45);
                    }
                }
            }
            else
            {
                for(int i=0;i<4;i++)
                {
                    float u=x-1.48f+i*.472f;
                    var stand=new GameObject("Forged fork "+(i+1)).transform;
                    stand.SetParent(transform,false);
                    stand.localPosition=new(u,1.06f,-.47f);
                    stand.localScale=new Vector3(.96f,1.55f,1.55f);
                    samples[i]=new FieldFork(stand);
                    samples[i].SetLevel(i+1);
                    pine.Timber(new(u,.54f,-.47f),new(.31f,.082f,.27f));
                    gold.Timber(new(u,.589f,-.47f),new(.168f,.039f,.151f));
                    dark.Timber(new(u,1.339f,-.72f),new(.146f,.076f,.389f));
                    for(int j=0;j<=i;j++)gold.Timber(new(u+(j-i*.5f)*.118f,.28f,.003f),new(.067f,.067f,.035f),45);
                }
                // Show the first powered tool side-on, above its own shelf.
                float shelf=x+.94f;
                pine.Timber(new(shelf,1.20f,-.49f),new(1.56f,.14f,.76f));
                gold.Timber(new(shelf,1.27f,-.49f),new(1.58f,.026f,.77f));
                displaySaw=new ChainSaw(transform,displayOnly:true);
                var saw=displaySaw.Root;
                saw.name="Display chainsaw";
                saw.localRotation=Quaternion.Euler(0,90,0);
                saw.localPosition=new(shelf-.21f,1.45f,-.48f);
                saw.localScale=Vector3.one*1.38f;
                pine.Timber(new(shelf,.89f,-.84f),new(1.52f,.34f,.086f));
                Label("CHAINSAW",new(shelf,.89f,-.79f),1.24f);
            }
        }
        static readonly Vector3 TruckCounter=new(5.56f,0,10.28f);
        static readonly Vector3 TractorCounter=new(22.58f,0,7.17f);
        bool AtDesk(Vector3 position,Vector3 counter)
        {
            var offset=transform.InverseTransformPoint(position)-counter;
            return Mathf.Abs(offset.x)<=1.36f && offset.z>=.53f && offset.z<=2.93f && Mathf.Abs(offset.y-1.04f)<1.8f;
        }
        public bool AtTruckDesk(Vector3 position)=>AtDesk(position,TruckCounter);
        public bool AtTractorDesk(Vector3 position)=>AtDesk(position,TractorCounter);

        void EquipmentKiosk(Vector3 counter,bool tractor)
        {
            var oak=new TimberBatch();
            var enamel=new TimberBatch();
            var trim=new TimberBatch();
            var tread=new TimberBatch();
            float x=counter.x,z=counter.z;
            Solid(new(x,1.18f,z),new(2.72f,2.36f,1.06f));
            for(int i=-6;i<=6;i++)
                oak.Timber(new(x+i*.201f,1.19f,z-.351f),new(.195f,2.35f,.069f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                float u=x+sign*1.305f;
                enamel.Timber(new(u,1.24f,z-.25f),new(.114f,2.48f,.196f));
                oak.Timber(new(u,.081f,z),new(.2f,.16f,1.04f));
                trim.Timber(new(u,2.097f,z+.128f),new(.068f,.068f,.055f),45);
            }
            enamel.Timber(new(x,.345f,z),new(2.73f,.4f,.74f));
            trim.Timber(new(x,.55f,z),new(2.81f,.058f,.78f));
            trim.Timber(new(x,2.1f,z-.074f),new(2.79f,.484f,.21f));
            enamel.Timber(new(x,2.1f,z+.044f),new(2.73f,.42f,.074f));
            Label(tractor?"TRACTORS":"TRUCK & TIRES",new(x,2.1f,z+.089f),2.31f);
            enamel.Timber(new(x,2.41f,z-.006f),new(2.93f,.085f,1.08f),0,8);
            glow.Timber(new(x,2.313f,z+.22f),new(1.71f,.028f,.041f));
            var light=new GameObject("Forecourt lamp").AddComponent<Light>();
            light.transform.SetParent(transform,false);
            light.transform.localPosition=new(x,2.03f,z+.88f);
            light.type=LightType.Point;light.color=new Color(1,.79f,.52f);
            light.intensity=1.9f;light.range=3.1f;lamps.Add(light);
            if(tractor)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float u=x+side*.891f;
                    enamel.Timber(new(u,.955f,z),new(.51f,.69f,.29f));
                    trim.Timber(new(u,1.315f,z),new(.2f,.09f,.24f));
                    for(int k=-1;k<=1;k++)
                        trim.Timber(new(u,.945f+k*.105f,z+.155f),new(.32f,.032f,.014f),-18);
                }
                Label("FIELD SERVICE",new(x,1.742f,z-.29f),1.85f);
            }
            else
            {
                var tire=ProceduralArt.BuildLatheMesh("Road tread",new Vector2[]{
                    new(.241f,-.153f),new(.403f,-.154f),new(.472f,-.118f),new(.49f,-.068f),
                    new(.49f,.068f),new(.472f,.118f),new(.403f,.154f),new(.241f,.153f),new(.241f,-.153f)},48);
                var rubber=FarmWorld.Mat(new Color(.088f,.082f,.089f));
                owned.Add(tire);owned.Add(rubber);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector3 center=new(x+sign*.612f,1.092f,z);
                    var wheel=new GameObject("Field tire",typeof(MeshFilter),typeof(MeshRenderer));
                    wheel.transform.SetParent(transform,false);
                    wheel.transform.localPosition=center;
                    wheel.transform.localRotation=Quaternion.Euler(90,0,0);
                    wheel.GetComponent<MeshFilter>().sharedMesh=tire;
                    wheel.GetComponent<MeshRenderer>().sharedMaterial=rubber;
                    for(int j=0;j<32;j++)
                    {
                        float a=j*360f/32;
                        var radial=Quaternion.Euler(0,0,a)*Vector3.up;
                        tread.Timber(center+radial*.497f,new(.068f,.042f,.28f),a);
                        if(j%4==0)trim.Timber(center+radial*.326f+Vector3.forward*.158f,new(.05f,.012f,.014f),a);
                    }
                }
            }
            oak.Timber(new(x,.915f,z+.415f),new(.16f,.85f,.136f));
            enamel.Timber(new(x,1.205f,z+.52f),new(.95f,.07f,.64f),0,21);
            for(int sign=-1;sign<=1;sign+=2)
            {
                page.Timber(new(x+sign*.205f,1.264f,z+.54f),new(.394f,.065f,.53f),2*sign,21);
                for(int k=-2;k<=2;k++)
                    ink.Timber(new(x+sign*.205f,1.307f-.027f*k,z+.555f+.07f*k),new(.253f,.008f,.012f),2*sign,21);
            }
            enamel.Timber(new(x,.82f,z+.577f),new(1.41f,.293f,.066f));
            Label("F   CATALOG",new(x,.82f,z+.617f),1.118f);
            Bake(oak,"Roadside oak",FarmWorld.PbrMat(new Color(.8f,.54f,.32f),"farm_wood",0,.002f,new(2,2)),true);
            Bake(enamel,"Service enamel",FarmWorld.Mat(tractor?new Color(.58f,.091f,.031f):new Color(.037f,.254f,.201f),.18f),true);
            Bake(trim,"Service brass",FarmWorld.Mat(new Color(.94f,.55f,.16f),.39f),true);
            if(!tractor)Bake(tread,"Field tread",FarmWorld.Mat(new Color(.068f,.06f,.065f)),true);
        }

        void Counter()
        {
            Solid(new(0,.582f,-.97f),new(5.6f,1.15f,1.17f));
            pine.Timber(new(0,.565f,-.97f),new(5.37f,.976f,1.04f));
            dark.Timber(new(0,1.065f,-.97f),new(5.64f,.146f,1.21f));
            gold.Timber(new(0,1.06f,-.353f),new(5.58f,.031f,.021f));
            dark.Timber(new(0,.168f,-.434f),new(5.45f,.162f,.143f));
            for(int i=-3;i<=3;i++)
            {
                float x=i*.758f;
                dark.Timber(new(x,.61f,-.435f),new(.69f,.658f,.061f));
                pine.Timber(new(x,.61f,-.396f),new(.621f,.59f,.025f));
                gold.Timber(new(x,.61f,-.371f),new(.132f,.132f,.026f),45);
            }
            gold.Timber(new(0,.62f,-.342f),new(2.31f,.499f,.044f));
            ink.Timber(new(0,.62f,-.311f),new(2.244f,.438f,.034f));
            Label("UPGRADES",new(0,.62f,-.284f),1.827f);
            for(int s=-1;s<=1;s+=2)
            {
                red.Timber(new(s*.252f,1.158f,-.728f),new(.519f,.041f,.684f));
                page.Timber(new(s*.248f,1.204f,-.728f),new(.475f,.053f,.645f),s*3);
                for(int j=0;j<10;j++)
                {
                    float x=s*.22f;
                    ink.Timber(new(x,1.239f,-.476f-j*.053f),new(.22f+.069f*Sin(j*43+s),.005f,.007f),s*3);
                    red.Timber(new(s*.398f,1.247f,-.476f-j*.053f),new(.057f,.005f,.01f));
                }
                gold.Timber(new(s*1.97f,3.6f,-4.57f),new(.048f,2.11f,.053f));
            }
            red.Timber(new(.08f,1.237f,-.445f),new(.046f,.015f,.316f));
            gold.Timber(new(0,3.24f,-4.56f),new(5.91f,.756f,.134f));
            pine.Timber(new(0,3.24f,-4.48f),new(5.8f,.63f,.062f));
            Label("FARM SUPPLY",new(0,3.24f,-4.441f),4.66f);
            // Brass register, key banks, display and stacked account books.
            gold.Timber(new(-1.75f,1.25f,-.94f),new(.826f,.19f,.74f));
            pine.Timber(new(-1.75f,1.459f,-.812f),new(.734f,.417f,.458f));
            ink.Timber(new(-1.75f,1.431f,-1.166f),new(.683f,.08f,.36f),0,-24);
            for(int i=0;i<8;i++)
                for(int j=0;j<3;j++)
                    cream.Timber(new(-2.038f+i*.08f,1.435f+j*.043f,-1.261f+j*.09f),new(.054f,.045f,.054f));
            gold.Timber(new(-1.75f,1.736f,-.75f),new(.625f,.228f,.155f));
            ink.Timber(new(-1.75f,1.736f,-.664f),new(.564f,.181f,.042f));
            Label("VIBES",new(-1.75f,1.736f,-.634f),.458f);
            ink.Timber(new(-1.75f,1.736f,-.836f),new(.564f,.181f,.042f));
            for(int vent=0;vent<9;vent++)
                ink.Timber(new(-1.99f+vent*.06f,1.49f,-.581f),new(.024f,.137f,.009f));
            gold.Timber(new(-1.75f,1.377f,-.58f),new(.63f,.019f,.016f));
            var staff=Farmhand.Create(transform,false,true);
            staff.name="Farm Supply attendant";
            attendantHead=staff.Find("Head");
            staff.localPosition=new(-.86f,.08f,-1.93f);
            staff.localRotation=Quaternion.Euler(0,13,0);
            staff.localScale=Vector3.one*1.075f;
            staff.gameObject.SetActive(true);
            for(int i=0;i<4;i++)
            {
                float y=1.154f+i*.108f;
                (i%2==0?red:pine).Timber(new(1.68f,y,-.872f),new(.59f,.031f,.408f),0,0,i*7);
                page.Timber(new(1.68f,y+.051f,-.872f),new(.544f,.076f,.39f),0,0,i*7);
            }
        }
        void Rack(float x,float z,int style)
        {
            Solid(new(x,1.408f,z),new(2.37f,2.74f,.75f));
            dark.Timber(new(x,1.398f,z-.322f),new(2.36f,2.642f,.105f));
            for(int s=-1;s<=1;s+=2)
                wood.Timber(new(x+s*1.131f,1.405f,z),new(.114f,2.67f,.74f));
            for(int row=0;row<=4;row++)
            {
                float y=.208f+row*.618f;
                wood.Timber(new(x,y,z),new(2.34f,.111f,.756f));
                gold.Timber(new(x,y,z+.383f),new(2.32f,.02f,.017f));
                if(row==4)break;
                int n=3+(style+row)%4;
                for(int j=0;j<n;j++)
                {
                    float u=x-1.023f+(j+.5f)*2.046f/n;
                    float h=.28f+.092f*(1+Sin(7*j+2*style+row));
                    float w=1.75f/n;
                    var color=(style+j/2+row)%3==0?red:((style+row)%2==0?pine:cream);
                    if(n==3)
                    {
                        for(int i=0;i<3;i++)wood.Timber(new(u,y+.118f+i*.132f,z),new(w,.113f,.549f));
                        for(int s=-1;s<=1;s+=2)dark.Timber(new(u+s*w*.396f,y+.248f,z+.284f),new(.052f,.392f,.033f));
                    }
                    else
                    {
                        color.Timber(new(u,y+.058f+h*.5f,z+.036f),new(w,h,.363f));
                        gold.Timber(new(u,y+h+.054f,z+.036f),new(w*.96f,.031f,.371f));
                        page.Timber(new(u,y+.093f+h*.41f,z+.226f),new(w*.65f,.118f,.021f));
                        ink.Timber(new(u,y+.093f+h*.41f,z+.24f),new(w*.24f,.064f,.012f),45);
                    }
                }
            }
        }
        void Lamp(float x,float z,float y)
        {
            dark.Timber(new(x,(y+4.92f)*.5f,z),new(.038f,4.92f-y,.038f));
            for(int j=0;j<5;j++)
            {
                float w=.72f-j*.124f;
                pine.Timber(new(x,y+.049f*j,z),new(w,.054f,w));
            }
            gold.Timber(new(x,y-.026f,z),new(.758f,.037f,.758f));
            glow.Timber(new(x,y-.094f,z),new(.426f,.124f,.426f));
            var point=new GameObject("Shop pendant").AddComponent<Light>();
            point.transform.SetParent(transform,false);
            point.transform.localPosition=new(x,y-.298f,z);
            point.type=LightType.Point;point.range=5;point.intensity=1.1f;
            point.color=new Color(1,.704f,.407f);lamps.Add(point);
        }
        Transform attendantHead;
        bool wasInside;
        void CheckEntry(GameManager game)
        {
            if(!game.Started || game.Paused || game.RaidActive || game.HUD.Visiting)return;
            bool inside=Contains(game.Player.transform.position);
            bool entering=!wasInside && inside;
            wasInside=inside;
            if(!entering || !attendantHead)return;
            var data=game.Data;
            if(data.farewellStep==0)
            {
                // A step coprime to 500 visits every line before repeating.
                do data.farewellStep=Random.Range(51,449);
                while(data.farewellStep%2==0 || data.farewellStep%5==0);
            }
            int line=data.shopVisits*data.farewellStep%CounterLines.All.Length;
            data.shopVisits=(data.shopVisits+1)%CounterLines.All.Length;
            game.HUD.Speak(attendantHead,CounterLines.All[line],4.5f);
        }

        void LateUpdate()
        {
            var g=GameManager.Instance;
            if(!g || !g.Player)return;
            CheckEntry(g);
            bool near=(g.Player.transform.position-transform.position).sqrMagnitude<625;
            foreach(var lamp in lamps)if(lamp.enabled!=near)lamp.enabled=near;
        }
        void OnDestroy()
        {
            displaySaw?.Dispose();
            foreach(var sample in samples)sample?.Dispose();
            foreach(var item in owned)Destroy(item);
        }
    }
}
