using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        internal const float CaptionSeconds=5f;

        void ShowJackpot()
        {
            if(!visiting && !GameManager.Instance.RaidActive)StartCoroutine(JackpotFilm());
        }

        IEnumerator JackpotFilm()
        {
            var g=GameManager.Instance;
            bool table=PlayingRoulette;
            var view=g.Player.View;
            var cam=view.GetComponent<Camera>();
            var pos=view.localPosition;
            var rot=view.localRotation;
            float fov=cam.fieldOfView;
            var equipment=view.Find("Equipment Camera");
            bool hands=equipment && equipment.gameObject.activeSelf;
            visiting=true;
            g.SetPaused(true);
            if(equipment)equipment.gameObject.SetActive(false);
            if(table)casino.SetActive(false);
            _hudRoot.SetActive(false);
            var stage=new GameObject("The Last Chip Theatre").AddComponent<JackpotStage>();
            stage.transform.position=new(0,1600,0);
            var overlay=CreateRoot("Jackpot ceremony");
            overlay.SetActive(true);
            try
            {
                stage.Build();
                var bar=CreatePanel("Orchestra pit",overlay.transform,new Color(.04f,.014f,.024f,.96f),Vector2.zero,new(1,.154f),default,default);
                var line=CreateText("Acceptance",bar.transform,"",35,Palette.Cream,TextAnchor.MiddleCenter,FontStyle.Bold,new(.045f,.13f),new(.955f,.95f));
                line.resizeTextForBestFit=true;line.resizeTextMinSize=18;line.resizeTextMaxSize=35;
                var top=CreatePanel("Balcony",overlay.transform,Color.black,new(0,.946f),Vector2.one,default,default);
                CreateText("Skip",top.transform,FarmInput.Pad?"A    Skip":"Space    Skip",20,Palette.Cream,TextAnchor.MiddleRight,FontStyle.Normal,new(.6f,0),new(.975f,1));
                string[] speech={
                    "Give it up for the world’s most relentless gambler!",
                    "You’d stop at nothing for that jackpot. A second mortgage?",
                    "Signed. The kids’ college fund? All in.",
                    "A deal with the devil? You made him throw in a free drink.",
                    "And finally, both your kneecaps. Take a bow if you can.",
                    "Sure, the jackpot will go straight to paying off your debts.",
                    "But who cares about the vibes when you have the rush of winning"
                };
                for(float t=0;t<speech.Length*CaptionSeconds && !g.RaidActive;t+=Time.unscaledDeltaTime)
                {
                    if(t>.25f && FarmInput.DownKey(KeyCode.Space))break;
                    line.text=speech[Min(speech.Length-1,(int)(t/CaptionSeconds))];
                    stage.Perform(t*3f/CaptionSeconds,cam);
                    yield return null;
                }
            }
            finally
            {
                Destroy(overlay);Destroy(stage.gameObject);
                visiting=false;
                if(view){view.localPosition=pos;view.localRotation=rot;cam.fieldOfView=fov;}
                if(equipment)equipment.gameObject.SetActive(hands);
                if(!g.RaidActive)
                {
                    if(table){casino.SetActive(true);RefreshRoulette();}
                    else {_hudRoot.SetActive(true);g.SetPaused(false);}
                }
            }
        }
    }

    internal sealed class JackpotStage : MonoBehaviour
    {
        readonly List<Object> owned=new();
        Farmhand winner;
        Transform cup,flames;
        Light glow;
        readonly Transform[] wings=new Transform[2];
        readonly Transform[] flakes=new Transform[96];
        const float Tau=2*PI;
        Material Paint(Color c,float metal=0,float light=0)
        {
            var m=FarmWorld.Mat(c,metal);
            if(light>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*light);}
            owned.Add(m);return m;
        }
        Transform Mount(Transform p,Mesh mesh,Material m,Vector3 at)
        {
            owned.Add(mesh);return FarmCraft.Mount(p,mesh,m,at);
        }
        Transform Turn(Transform p,string name,Material m,Vector3 at,params Vector2[] profile)=>
            Mount(p,ProceduralArt.BuildLatheMesh(name,profile,64),m,at);
        Transform Group(Transform p,string name,Vector3 at)
        {
            var t=new GameObject(name).transform;t.SetParent(p,false);t.localPosition=at;return t;
        }
        void Sign(string text,float y,float width,Color tint)
        {
            var t=Group(transform,text,new(0,y,-1.83f));
            t.localRotation=Quaternion.Euler(0,180,0);
            var label=t.gameObject.AddComponent<TextMesh>();
            label.font=Resources.Load<Font>("Fonts/Rye-Regular");label.fontSize=110;
            label.anchor=TextAnchor.MiddleCenter;label.color=tint;label.text=text;
            var r=t.GetComponent<Renderer>();
            var ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture};
            owned.Add(ink);r.sharedMaterial=ink;
            label.characterSize=width/Max(.01f,r.localBounds.size.x);
        }
        Light Lamp(Transform parent,Vector3 at,Color tint,float power,float range)
        {
            var light=Group(parent,"Footlight",at).gameObject.AddComponent<Light>();
            light.range=range;light.color=tint;light.intensity=power;return light;
        }
        internal void Build()
        {
            var gold=Paint(new(1,.54f,.105f),.66f,.22f);
            var velvet=Paint(new(.44f,.012f,.05f));
            var green=Paint(new(.01f,.16f,.125f),.15f);
            var black=Paint(new(.071f,.024f,.048f),.4f);
            var bulbs=Paint(new(1,.62f,.18f),.1f,3);
            var notes=Paint(new(.144f,.58f,.29f),0,.36f);
            var paper=Paint(new(.64f,.9f,.52f),0,.5f);
            var red=Paint(new(1,.057f,.018f),0,.7f);
            void Block(Transform p,Material mat,Vector3 at,Vector3 size)=>
                Coachwork.RoundedPart(p,"Inlay",at,size,mat);
            Block(transform,black,new(0,2,-3),new(34,18,.34f));
            Block(transform,green,new(0,2,-2.51f),new(11,7,.37f));
            Turn(transform,"Bandstand",black,default,new(0,-1),new(3.86f,-1),new(3.86f,-.52f),new(3.5f,-.5f),new(3.5f,-.25f),new(3.25f,-.24f),new(3.25f,-.015f),new(0,0));
            for(int j=0;j<3;j++)
            {
                float r=3.26f+.28f*j,h=-.25f*j;
                Turn(transform,"Brass nosing",gold,default,new(r-.1f,h-.065f),new(r,h-.05f),new(r,h),new(r-.1f,h));
            }
            Turn(transform,"Winners circle",green,default,new(0,0),new(2,0),new(2,.02f),new(0,.02f));
            var arch=new FarmCraft();
            for(int i=0;i<3;i++)
                arch.Tube(80,t=>new((2.12f+i*.22f)*Cos(PI*t),.96f+(2.12f+i*.22f)*Sin(PI*t),-2.17f),i==1?.065f:.023f,Vector3.forward);
            for(int j=-10;j<=10;j++)
            {
                float a=j*.148f;
                arch.Tube(2,t=>new(Sin(a)*(2.6f+t*3),.96f+Cos(a)*(2.6f+t*3),-2.21f),.024f,Vector3.forward);
            }
            Mount(transform,arch.Bake("Sunburst"),gold,default);
            var lights=new FarmCraft();
            for(int j=0;j<=36;j++)
            {
                float a=j*PI/36;
                var center=new Vector3(2.34f*Cos(a),.96f+2.34f*Sin(a),-2.07f);
                lights.Skin(10,7,(u,v)=>center+.052f*new Vector3(Sin(Tau*u)*Sin(PI*v),Cos(PI*v),Cos(Tau*u)*Sin(PI*v)));
            }
            Mount(transform,lights.Bake("Marquee"),bulbs,default);
            Sign("WORLD’S MOST",2.83f,1.74f,new(1,.78f,.32f));
            Sign("Relentless Gambler",2.45f,3.27f,Palette.Cream);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                var wing=wings[i]=Group(transform,"Crimson velvet",default);
                var folds=new FarmCraft();
                folds.Skin(250,30,(u,v)=>new Vector3(side*(u*9+.45f*Sin(v*PI)),v*7-.6f,-.59f+.14f*Cos(u*Tau*19)+.05f*Cos(u*Tau*38)),side<0);
                Mount(wing,folds.Bake("Pleats"),velvet,default);
                for(int j=0;j<2;j++)Block(wing,gold,new(side*(.05f+j*.064f),2.7f,-.32f),new(.027f,7,.03f));
                Lamp(transform,new(side*2.5f,2,1.75f),i==0?new(1,.65f,.35f):new Color(.41f,.75f,1),2.7f,6);
            }
            var actor=Farmhand.Create(transform,!FarmCoop.Guest,player:true);
            winner=actor.GetComponent<Farmhand>();winner.Style(GameManager.Instance.Data.outfit);actor.gameObject.SetActive(true);
            cup=Group(transform,"Burning bankroll",default);
            Turn(cup,"Onyx pedestal",black,default,new(0,-.135f),new(.129f,-.13f),new(.13f,-.105f),new(.116f,-.10f),new(.097f,-.04f),new(0,-.04f));
            Turn(cup,"Victory chalice",gold,default,new(.13f,-.127f),new(.132f,-.114f),new(.095f,-.096f),new(.093f,-.048f),new(.105f,-.045f),new(.105f,-.03f),new(.045f,-.01f),new(.038f,.104f),new(.072f,.111f),new(.058f,.15f),new(.141f,.187f),new(.169f,.238f),new(.182f,.31f),new(.192f,.316f),new(.19f,.338f),new(.168f,.332f),new(.146f,.255f),new(0,.206f));
            var handles=new FarmCraft();
            for(int side=-1;side<=1;side+=2)
                handles.Tube(40,t=>new(side*(.136f+.138f*Sin(t*PI)),.239f+.095f*Cos(t*PI)-.019f*Sin(2*PI*t),0),.017f,Vector3.forward);
            Mount(cup,handles.Bake("Gilt scrolls"),gold,default);
            for(int i=-3;i<=3;i++)
            {
                var bill=Group(cup,"Banknote",new(i*.036f,.31f,.034f*Cos(i*2.3f)));
                bill.localRotation=Quaternion.Euler(-i*6,8*i,-i*14);
                Block(bill,notes,new(0,.092f,0),new(.127f,.26f,.018f));
                Block(bill,paper,new(0,.092f,.01f),new(.111f,.246f,.005f));
                Block(bill,notes,new(0,.092f,.013f),new(.098f,.231f,.004f));
                var seal=Turn(bill,"Treasury seal",paper,new(0,.13f,.017f),new(0,0),new(.038f,0),new(.038f,.005f),new(0,.005f));
                seal.localRotation=Quaternion.Euler(90,0,0);
                Block(bill,gold,new(0,.062f,.018f),new(.13f,.029f,.01f));
            }
            flames=Group(cup,"Wildfire",new(0,.32f,0));
            var flame=new Material(Resources.Load<Shader>("JackpotFire"));owned.Add(flame);
            for(int j=0;j<3;j++)
            {
                var sheet=new FarmCraft();
                sheet.Skin(1,1,(u,v)=>new((u-.5f)*.63f,v*.63f,0));
                Mount(flames,sheet.Bake("Flame"),flame,new(0,0,j==0?-.06f:.085f)).localRotation=Quaternion.Euler(0,60*j,0);
            }
            glow=Lamp(cup,new(0,.44f,.07f),new(1,.25f,.025f),1,1.2f);
            for(int i=0;i<flakes.Length;i++)
                flakes[i]=Coachwork.RoundedPart(transform,"Confetti",default,new(.052f,.091f,.012f),i%3==0?red:i%3==1?gold:paper);
            PlayFanfare();
        }
        void PlayFanfare()
        {
            const int rate=22050;
            var samples=new float[(int)(rate*7*GameHUD.CaptionSeconds)];
            var random=new System.Random(418);
            void Note(float start,float hz,float length,float gain)
            {
                int a=(int)(start*rate);
                for(int j=0;j<rate*length && a+j<samples.Length;j++)
                {
                    float t=j/(float)rate,x=Tau*hz*t+.035f*Sin(31*t);
                    float e=Min(1,t*60)*Pow(1-t/length,1.5f);
                    samples[a+j]+=gain*e*(Sin(x)+.36f*Sin(2*x)+.22f*Sin(3*x));
                }
            }
            foreach(float cue in new[]{.08f,5*GameHUD.CaptionSeconds-.3f,6*GameHUD.CaptionSeconds+.4f})
            {
                for(int i=0;i<4;i++)Note(cue+i*.15f,new[]{196,262,330,392}[i],.55f,.095f);
                foreach(float n in new[]{130.81f,261.63f,329.63f,392,523.25f})Note(cue+.64f,n,1.82f,.069f);
            }
            for(int j=0;j<1300;j++)
            {
                float start=(float)random.NextDouble()*(7*GameHUD.CaptionSeconds-.15f);
                if(start>GameHUD.CaptionSeconds-.2f && start<5*GameHUD.CaptionSeconds-.4f && j%7!=0)continue;
                int a=(int)(start*rate);
                float gain=.026f*(float)random.NextDouble();
                for(int i=0;i<1800;i++)
                    samples[a+i]+=gain*((float)random.NextDouble()*2-1)*Exp(-.003f*i);
            }
            var clip=AudioClip.Create("Curtain call",samples.Length,1,rate,false);
            clip.SetData(samples,0);owned.Add(clip);
            var audio=gameObject.AddComponent<AudioSource>();
            audio.clip=clip;audio.volume=JuiceSystem.Instance.SfxVolume;audio.Play();
        }

        internal void Perform(float t,Camera cam)
        {
            float Fade(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float open=Fade(.05f,1.6f),walk=1-Fade(.8f,3.4f);
            for(int j=0;j<2;j++)wings[j].localPosition=new((2*j-1)*open*2.59f,0,1.8f*(1-open));
            float lift=Fade(3.6f,5.1f)-.5f*Fade(7,8)+.5f*Fade(14,15.5f);
            float bow=Fade(12.6f,13.4f)-Fade(13.5f,14.35f);
            winner.transform.localPosition=new(.22f+walk*1.75f,.024f+.041f*walk*Abs(Sin(8*t)),.1f-.86f*walk);
            winner.transform.localRotation=Quaternion.Euler(15*bow,-9+9*Sin(.9f*t)-42*walk,0);
            winner.AcceptTrophy(t,lift,walk);
            cup.position=winner.Grip.position;
            cup.localRotation=Quaternion.Euler(0,Sin(t*1.3f)*13,0);
            float ignite=Fade(4,4.65f);
            flames.localScale=Vector3.one*Max(.001f,ignite);
            flames.GetChild(0).GetComponent<Renderer>().sharedMaterial.SetFloat("_Beat",t);
            glow.intensity=ignite*(1.16f+.19f*Sin(22*t)+.13f*Sin(39*t));
            for(int i=0;i<flakes.Length;i++)
            {
                var f=flakes[i];
                float v=Repeat((t-4.4f)*(.28f+.08f*Sin(i))+i*.618f,1);
                float amount=Fade(4.4f,5.2f)*(1-Fade(7.6f,9))+Fade(14.5f,15.6f);
                f.localScale=new Vector3(.049f,.079f,.01f)*Max(.001f,amount);
                f.localPosition=new(3.8f*Sin(i*45.34f)+Sin(t*4+i)*.24f,4.6f-v*4.8f,-.56f+1.01f*Cos(i*2.32f));
                f.localRotation=Quaternion.Euler(t*135+i*16,t*226+i*61,t*30+i);
            }
            float push=Fade(2.35f,5.9f)-Fade(11.8f,13.15f)+Fade(15,18.3f)*.85f;
            float z=Lerp(5.72f,2.76f,push)*Max(1,1.55f/cam.aspect);
            cam.fieldOfView=43;
            cam.transform.position=transform.position+new Vector3(.52f*Sin(.62f*t),1.27f+.32f*push,z);
            cam.transform.LookAt(transform.position+new Vector3(0,1.32f+.26f*push,0));
        }
        void OnDestroy(){foreach(var item in owned)Destroy(item);}
    }
}
