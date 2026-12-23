using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Fixed bench, moving parts and purchased fittings share one vertex-painted finish.
    public sealed class RollingBench : YardMesh
    {
        static readonly Color Jade=new(.035f,.365f,.294f), Dark=new(.022f,.063f,.061f),
            Brass=new(.93f,.48f,.085f), Ivory=new(.94f,.81f,.56f), Red=new(.75f,.078f,.027f),
            Nickel=new(.47f,.55f,.56f), Rubber=new(.038f,.035f,.041f,.7f),
            Cedar=new(.98f,.69f,.37f,.4f), Paper=new(.98f,.97f,.92f,0);
        Transform bench, drive, spool, feed, dial, output, reserve, reel, gauge, selector, switchArm;
        Material ink;
        TextMesh plate;
        int previous=-1;
        string message;
        int displayed=-1;
        readonly Transform[] rolls=new Transform[12];
        static Vector3 RestingPlace(int i)=>new(.083f+(i%2==0?-.012f:.012f),1.095f+.051f*(i/4),.407f-.055f*(i%4));

        Transform hopperFill,hopperTop;
        int shownSupply=-1,shownCapacity;

        void BuildHopper()
        {
            // A sight window in front of the spare spool. Contents move as one mesh.
            var bottom=new Vector3(.583f,1.462f,.161f);
            Fitting("Hopper sight window",bottom);
            Axis(-Y*.088f,Vector3.zero,.069f,Jade,20,.146f);
            Beam(new(0,.207f,-.104f),new(.304f,.416f,.028f),Dark);
            foreach(int s in new[]{-1,1})
            {
                Beam(new(.154f*s,.207f,0),new(.024f,.415f,.226f),Jade);
                Beam(new(.154f*s,.207f,.122f),new(.021f,.416f,.021f),Brass);
            }
            Beam(Vector3.zero,new(.352f,.035f,.253f),Brass);
            Beam(Y*.427f,new(.356f,.046f,.266f),Jade);
            Beam(Y*.453f,new(.373f,.022f,.279f),Brass);
            Axis(Y*.46f,Y*.508f,.051f,Red,24,.036f);
            for(int i=0;i<=8;i++)
            {
                float w=i%2==0?.058f:.032f;
                Beam(new(-.154f+w*.5f,.021f+i*.047f,.132f),new(w,.009f,.014f),Ivory);
            }
            Flush();
            hopperFill=Fitting("Hopper contents",bottom+Y*.018f);
            Beam(Y*.5f,new(.276f,1,.182f),new Color(.179f,.425f,.036f));
            var rng=new System.Random(712);
            float Rand()=>(float)rng.NextDouble();
            Color Leaf()=>Color.Lerp(new Color(.043f,.235f,.035f),new Color(.56f,.744f,.063f),Rand());
            for(int i=0;i<110;i++)
            {
                var p=new Vector3((Rand()-.5f)*.24f,Rand()*.9f+.05f,.096f);
                Axis(p-X*.014f,p+X*.014f,.013f,Leaf(),6,.008f);
            }
            Flush();
            hopperTop=Fitting("Loose buds",bottom);
            for(int j=0;j<4;j++)
            for(int i=0;i<6;i++)
            {
                var p=new Vector3((i-2.5f)*.045f,0,(j-1.5f)*.046f);
                Axis(p-Y*.009f,p+Y*(.018f+.023f*Rand()),.027f,Leaf(),7,.009f);
            }
            Flush();
        }

        void ShowHopper(GameManager game)
        {
            int supply=game.RollerSupply,capacity=game.RollerCapacity;
            if(supply==shownSupply && capacity==shownCapacity)return;
            shownSupply=supply;shownCapacity=capacity;
            bool loaded=supply>0 && capacity>0;
            hopperFill.gameObject.SetActive(loaded);
            hopperTop.gameObject.SetActive(loaded);
            if(!loaded)return;
            float height=.379f*Clamp01(supply/(float)capacity);
            hopperFill.localScale=new(1,height,1);
            hopperTop.localPosition=hopperFill.localPosition+Y*height;
        }

        void BuildTray()
        {
            var first=Fitting("Finished joint",RestingPlace(0));
            Axis(-X*.174f,X*.194f,.014f,Paper,24,.026f);
            Axis(-X*.222f,-X*.173f,.013f,Paper,20,.014f);
            Axis(-X*.223f,-X*.222f,.0095f,Dark,20);
            Axis(X*.193f,X*.207f,.026f,Paper,20,.006f);
            Axis(X*.207f,X*.22f,.006f,Ivory,10,.003f);
            Flush();
            rolls[0]=first;
            for(int i=1;i<rolls.Length;i++)
            {
                var roll=Instantiate(first,bench,false);
                roll.localPosition=RestingPlace(i);
                roll.localRotation=Quaternion.Euler(0,i%2==0?0:180,0);
                rolls[i]=roll;
            }
        }

        void Axis(Vector3 a,Vector3 b,float radius,Color tint,int sides=24,float end=-1)
        {
            if(end<0)end=radius;
            var q=Quaternion.FromToRotation(Y,b-a);
            int first=vertices.Count;
            for(int i=0;i<=sides;i++)
            {
                float u=(float)i/sides;
                Vector3 radial=q*new Vector3(Cos(u*2*PI),0,Sin(u*2*PI));
                Point(a+radius*radial,tint,u,0);Point(b+end*radial,tint,u,1);
                int j=first+2*i;
                if(i>0)Quad(j-2,j-1,j+1,j);
                if(i<2)continue;
                indices.Add(first);indices.Add(j-2);indices.Add(j);
                indices.Add(first+1);indices.Add(j+1);indices.Add(j-1);
            }
        }
        void Wheel(Vector3 c,float r,float width,Color tint)=>Axis(c-Z*width/2,c+Z*width/2,r,tint,48);
        Transform Fitting(string label,Vector3 p)
        {
            StartBatch(label,p,0);
            root.transform.SetParent(bench,false);
            return root.transform;
        }
        internal void Build(Vector3 origin)
        {
            finish=new Material(Resources.Load<Shader>("WagonFinish"));
            finish.mainTexture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            finish.SetTexture("_Wood",Resources.Load<Texture2D>("Textures/Generated/CedarGrain"));
            StartBatch("Rolling station",origin,0);
            bench=root.transform;
            var box=root.AddComponent<BoxCollider>();
            box.center=Y*.46f;box.size=new(1.96f,.92f,.93f);
            var mill=root.AddComponent<BoxCollider>();
            mill.center=new(0,1.31f,-.035f);mill.size=new(1.48f,.78f,.72f);
            Bench();
            Body();
            Flush();

            drive=Fitting("Brass flywheel",new(-.515f,1.25f,.301f));
            Wheel(Vector3.zero,.221f,.068f,Brass);
            Wheel(.038f*Z,.194f,.026f,Dark);
            for(int i=0;i<6;i++)
            {
                var q=Quaternion.Euler(0,0,60*i);
                Beam(q*Y*.103f+.058f*Z,new(.032f,.189f,.024f),Brass,q);
                Wheel(q*Y*.208f+.033f*Z,.009f,.02f,Nickel);
            }
            Wheel(.067f*Z,.068f,.04f,Red);
            Wheel(.092f*Z,.033f,.03f,Brass);
            Wheel(new(0,.153f,.103f),.024f,.098f,Rubber);
            Flush();

            spool=Fitting("Cotton paper roll",new(.061f,1.65f,-.142f));
            Axis(-.358f*X,.358f*X,.12f,Paper,48);
            for(int s=-1;s<=1;s+=2)
            {
                Axis(.35f*s*X,.378f*s*X,.132f,Brass,48);
                Axis(.38f*s*X,.449f*s*X,.048f,Dark);
            }
            Beam(new(0,.12f,0),new(.68f,.003f,.012f),Ivory);
            Flush();

            feed=Fitting("Fluted feed drum",new(.083f,1.343f,.226f));
            Axis(-.314f*X,.314f*X,.059f,Rubber,32);
            for(int i=0;i<12;i++)
            {
                var q=Quaternion.Euler(i*30,0,0);
                Beam(q*Z*.059f,new(.617f,.009f,.006f),Nickel,q);
            }
            Flush();

            output=Fitting("Fresh roll",Vector3.zero);
            Axis(-X*.2f,X*.2f,.011f,Paper,32,.029f);
            Axis(-X*.222f,-X*.165f,.014f,Brass);
            Flush();

            BuildTray();
            BuildHopper();
            reserve=Fitting("Reserve selector",new(.572f,1.245f,.29f));
            Wheel(Vector3.zero,.133f,.083f,Dark);
            Wheel(.05f*Z,.113f,.032f,Brass);
            Wheel(.07f*Z,.094f,.02f,Ivory);
            for(int i=-4;i<=4;i++)
            {
                var q=Quaternion.Euler(0,0,i*29);
                Beam(q*Y*.078f+.081f*Z,new(.006f,.017f,.006f),Rubber,q);
            }
            Flush();
            dial=Fitting("Reserve needle",reserve.localPosition+Z*.087f);
            Beam(.035f*Y,new(.012f,.08f,.009f),Red);
            Wheel(.009f*Z,.018f,.013f,Dark);
            Flush();

            reel=Fitting("Second paper spool",new(.613f,1.514f,-.133f));
            Axis(-.128f*Y,.141f*Y,.103f,Brass);
            Axis(-.112f*Y,.123f*Y,.112f,Paper);
            Axis(.126f*Y,.174f*Y,.041f,Dark);
            Flush();
            gauge=Fitting("High speed governor",new(-.53f,1.479f,-.087f));
            Axis(-Y*.103f,Y*.14f,.098f,Dark);
            for(int i=0;i<5;i++)Axis(Y*(i*.035f),Y*(i*.035f+.015f),.115f,Brass);
            Axis(Y*.154f,Y*.2f,.108f,Red,32,.067f);
            Flush();
            selector=Fitting("Batch selector",new(.827f,1.22f,.025f));
            Beam(Vector3.zero,new(.109f,.434f,.277f),Dark);
            Beam(new(0,.217f,0),new(.121f,.022f,.29f),Brass);
            Beam(new(0,0,.144f),new(.077f,.324f,.015f),Brass);
            Beam(new(0,0,.154f),new(.043f,.26f,.011f),Rubber);
            for(int i=0;i<6;i++)
            {
                Color key=i<4?Ivory:i==4?Red:Jade;
                Beam(new(.044f,-.11f+.044f*i,.164f),new(.028f,.014f,.012f),key);
            }
            Flush();
            switchArm=Fitting("Feed setting",selector.localPosition);
            Wheel(.18f*Z,.016f,.055f,Nickel);
            Wheel(.215f*Z,.036f,.048f,Red);
            Flush();
            ReleaseBuffers();
            Refresh(GameManager.Instance);
        }
        void Bench()
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 foot=new(.799f*s,0,.332f*j);
                    Beam(foot+Y*.402f,new(.135f,.818f,.135f),Dark);
                    Beam(foot+Y*.073f,new(.15f,.16f,.15f),Brass);
                }
                Beam(new(0,.689f,.35f*s),new(1.82f,.222f,.114f),Jade);
                Beam(new(.962f*s,.849f,0),new(.048f,.148f,.948f),Brass);
                Wheel(new(.794f*s,.66f,.414f),.029f,.026f,Brass);
            }
            for(int i=-1;i<=1;i++)
            {
                Beam(new(0,.845f,.314f*i),new(1.88f,.14f,.311f),Cedar);
                Beam(new(0,.256f,.23f*i),new(1.68f,.075f,.223f),Cedar);
                Axis(new(i*.27f,.399f,-.22f),new(i*.27f,.399f,.21f),.106f,Paper);
                Wheel(new(i*.27f,.399f,.215f),.046f,.019f,Dark);
            }
            Beam(new(0,.666f,.42f),new(1.384f,.239f,.04f),Brass);
            Beam(new(0,.666f,.445f),new(1.342f,.198f,.02f),Dark);
            plate=new GameObject("Roller plate").AddComponent<TextMesh>();
            plate.transform.SetParent(bench,false);
            plate.transform.localPosition=new(0,.668f,.46f);
            plate.transform.localRotation=Quaternion.Euler(0,180,0);
            plate.font=Resources.Load<Font>("Fonts/Rye-Regular");
            plate.anchor=TextAnchor.MiddleCenter;
            plate.fontSize=84;plate.color=Palette.Cream;
            ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=plate.font.material.mainTexture};
            plate.GetComponent<Renderer>().sharedMaterial=ink;
        }
        void Body()
        {
            Beam(new(0,.96f,0),new(1.54f,.083f,.734f),Dark);
            Beam(new(0,1.017f,0),new(1.485f,.039f,.69f),Brass);
            Beam(new(0,1.183f,-.073f),new(1.32f,.309f,.399f),Jade);
            for(int s=-1;s<=1;s+=2)
            {
                float x=.083f+.335f*s;
                Axis(new(x,1.18f,-.144f),new(x,1.65f,-.144f),.03f,Dark);
                Beam(new(x,1.206f,.186f),new(.05f,.315f,.229f),Jade);
                Wheel(new(x,1.33f,.31f),.022f,.023f,Brass);
                Beam(new(x,1.085f,.334f),new(.032f,.111f,.216f),Brass);
            }
            Beam(new(.083f,1.053f,.319f),new(.659f,.032f,.266f),Dark);
            Beam(new(.083f,1.073f,.448f),new(.659f,.051f,.023f),Brass);
            Axis(new(-.228f,1.209f,.233f),new(.394f,1.209f,.233f),.059f,Brass);
            Beam(new(.061f,1.504f,.063f),new(.59f,.014f,.377f),Paper,Quaternion.Euler(48,0,0));
            Axis(new(-.517f,1.253f,-.179f),new(-.517f,1.253f,.253f),.203f,Jade,48);
            Axis(new(.613f,1.323f,-.133f),new(.613f,1.39f,-.133f),.082f,Dark);
            Axis(new(.572f,1.245f,-.179f),new(.572f,1.245f,.272f),.151f,Red,40);
            // A brass take-up bar and printed edge marks break up the broad paper feed.
            Axis(new(-.293f,1.486f,.123f),new(.412f,1.486f,.123f),.018f,Brass);
            for(int s=-1;s<=1;s+=2)
            {
                Axis(new(.061f+s*.34f,1.344f,.182f),new(.061f+s*.34f,1.486f,.123f),.014f,Dark);
                Wheel(new(.061f+s*.34f,1.486f,.126f),.022f,.03f,Brass);
                Beam(new(.061f+s*.26f,1.515f,.075f),new(.008f,.004f,.36f),Ivory,Quaternion.Euler(48,0,0));
            }
            for(int i=-2;i<=2;i++)
                Beam(new(.574f,1.247f+i*.035f,.275f),new(.163f,.013f,.013f),Dark);
        }
        void LateUpdate()
        {
            var game=GameManager.Instance;
            if(!game || !game.Player || (game.Player.View.position-bench.position).sqrMagnitude>900)return;
            Refresh(game);
        }
        void Refresh(GameManager g)
        {
            if(!g || !bench)return;
            int rank=g.Data.autoRoller;
            if(rank!=previous)
            {
                reserve.gameObject.SetActive(rank>=2);
                dial.gameObject.SetActive(rank>=2);
                reel.gameObject.SetActive(rank>=4);
                gauge.gameObject.SetActive(rank>=6);
                selector.gameObject.SetActive(rank>=8);
                switchArm.gameObject.SetActive(rank>=8);
                previous=rank;
            }
            string status=rank==0?"AUTO ROLLER":g.Data.rollerOff?"PAUSED":g.RollerRunning?"ROLLING":
                g.TrayLoad>=g.RollerCapacity?"TRAY FULL":g.TrayLoad>0?"COLLECT":"LOAD BUD";
            ShowHopper(g);
            int ready=rank>0?g.TrayLoad:0;
            if(message!=status || displayed!=ready)
            {
                message=status;
                displayed=ready;
                for(int i=0;i<rolls.Length;i++)rolls[i].gameObject.SetActive(i<ready);
                plate.text=ready>0?$"{status}   /   {ready:N0} READY":status;
                float w=plate.GetComponent<Renderer>().localBounds.size.x;
                plate.characterSize*=Min(1.23f/Max(.001f,w),.17f/Max(.001f,plate.GetComponent<Renderer>().localBounds.size.y));
            }
            switchArm.localPosition=selector.localPosition+Y*(-.11f+.044f*Clamp(g.Data.rollerReserve,0,5));
            float phase=g.AutoProgress;
            drive.localRotation=Quaternion.Euler(0,0,360*phase);
            spool.localRotation=Quaternion.Euler(360*phase,0,0);
            feed.localRotation=Quaternion.Euler(720*phase,0,0);
            dial.localRotation=Quaternion.Euler(0,0,-116+232f*g.ReservedBud/g.HarvestCapacity);
            bool rolling=g.RollerRunning && phase>.43f;
            if(output.gameObject.activeSelf!=rolling) output.gameObject.SetActive(rolling);
            float t=SmoothStep(0,1,InverseLerp(.43f,.86f,phase));
            var landing=RestingPlace(Min(ready,rolls.Length-1));
            output.localPosition=new(landing.x,Lerp(1.275f,landing.y,t*t),Lerp(.247f,landing.z,t));
            output.localRotation=Quaternion.Euler(540*t,0,0);
        }
        protected override void OnDestroy()
        {
            if(ink)Destroy(ink);
            base.OnDestroy();
        }
    }
}
