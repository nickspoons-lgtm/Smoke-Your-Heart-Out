using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class FlightStand : MonoBehaviour
    {
        public static readonly Vector3 Site=new(-41.67f,0,-11.45f);
        public static bool Near(Vector3 p)=>(p-Site).sqrMagnitude<5.1f;
        public static readonly string[] Modes={"Double jump","2 s boost","5 s boost","12 s boost","Hold to fly"};
        readonly System.Collections.Generic.List<Object> owned=new();
        readonly Transform[] lamps=new Transform[5];
        void Start()
        {
            transform.position=Site;
            var orange=SiloFleet.Enamel(2,.37f);var dark=FarmWorld.Mat(new Color(.08f,.117f,.13f),.34f);
            var brass=FarmWorld.Mat(new Color(.98f,.66f,.237f),.58f);
            var metal=FarmWorld.Mat(new Color(.59f,.75f,.76f),.6f);
            var wood=FarmWorld.PbrMat(new Color(1.57f,1.2f,.81f),"farm_wood",0,.011f,Vector2.one);
            owned.AddRange(new[]{orange,dark,metal,brass,wood});
            var box=gameObject.AddComponent<BoxCollider>();
            box.center=new(0,1,0);box.size=new(1.69f,2,.8f);
            RoundedPart(transform,"Plinth",new(0,.37f,0),new(1.82f,.74f,.85f),wood);
            RoundedPart(transform,"Steel rim",new(0,.735f,0),new(1.89f,.083f,.92f),dark);
            RoundedPart(transform,"Harness",new(0,1.42f,-.134f),new(.66f,1.07f,.31f),dark);
            void Turned(string caption,Vector3 p,Material m,params Vector2[] rings)
            {
                var mesh=ProceduralArt.BuildLatheMesh(caption,rings,40);
                owned.Add(mesh);FarmCraft.Mount(transform,mesh,m,p);
            }
            var hoses=new FarmCraft();
            foreach(int side in new[]{-1,1})
            {
                var p=new Vector3(side*.34f,.81f,0);
                Turned("Pressure vessel",p,orange,new(.089f,.3f),new(.166f,.356f),new(.207f,.465f),new(.207f,.992f),new(.184f,1.059f),new(.127f,1.117f),new(.044f,1.148f),new(0,1.148f));
                Turned("Jet bell",p,dark,new(.184f,0),new(.209f,.025f),new(.118f,.24f),new(.117f,.326f),new(.082f,.356f));
                foreach(float h in new[]{.035f,.27f,.481f,.924f})
                {
                    float r=h<.12f?.212f:h<.34f?.139f:.218f;
                    Turned("Crimp",p+Vector3.up*h,metal,new(r-.022f,0),new(r,.014f),new(r,.052f),new(r-.018f,.069f));
                }
                hoses.Tube(32,t=>p+new Vector3(side*.28f*Mathf.Sin(Mathf.PI*t),.26f+.87f*t,-.08f),.031f,Vector3.forward);
                hoses.Tube(32,t=>p+new Vector3(-side*.34f*t,1.14f+.18f*Mathf.Sin(Mathf.PI*t),0),.023f,Vector3.forward);
            }
            var tubing=hoses.Bake("Fuel lines");owned.Add(tubing);FarmCraft.Mount(transform,tubing,brass,default);
            for(int j=0;j<5;j++)lamps[j]=RoundedPart(transform,"Pack grade",new((j-2)*.2f,.152f,.441f),new(.136f,.061f,.047f),brass);
            var text=new GameObject("Flight catalog").AddComponent<TextMesh>();
            text.transform.SetParent(transform,false);text.transform.localPosition=new(0,.442f,.437f);text.transform.localRotation=Quaternion.Euler(0,180,0);
            text.font=Resources.Load<Font>("Fonts/Rye-Regular");var ink=new Material(Shader.Find("UI/Default")){mainTexture=text.font.material.mainTexture};
            owned.Add(ink);text.GetComponent<Renderer>().sharedMaterial=ink;
            text.fontSize=72;text.characterSize=.029f;text.anchor=TextAnchor.MiddleCenter;text.text="F   JETPACK";
        }
        void Update()
        {
            var g=GameManager.Instance;if(!g)return;
            for(int j=0;j<5;j++)lamps[j].gameObject.SetActive(j<g.Data.jetpack);
        }
        void OnDestroy(){foreach(var o in owned)Destroy(o);}
    }

    public sealed partial class OrchardTruck
    {
        ParticleSystem haze;
        float nextDraw;
        public bool Hotboxing{get;private set;}
        public void Hotbox(GameManager g)
        {
            if(!Driving || g.Paused || g.RaidActive)return;
            Hotboxing=!Hotboxing;
            if(Hotboxing)DrawSmoke(g);
        }
        void DrawSmoke(GameManager g)
        {
            if(!Hotboxing || Time.time<nextDraw)return;
            if(!g.Smoke() || g.RaidActive){Hotboxing=false;return;}
            if(!haze)
            {
                var cabin=new GameObject("Cab smoke");
                cabin.transform.SetParent(transform,false);cabin.transform.localPosition=new(.37f,1.57f,0);
                haze=cabin.AddComponent<ParticleSystem>();haze.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=haze.main;
                main.startColor=new Color(.94f,.904f,.87f,.34f);main.startSpeed=.21f;main.startSize=.86f;
                main.startLifetime=2.8f;main.maxParticles=140;main.simulationSpace=ParticleSystemSimulationSpace.Local;
                var emission=haze.emission;emission.enabled=false;
                var shape=haze.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new(1.27f,.58f,2.33f);
                var grow=haze.sizeOverLifetime;grow.enabled=true;
                grow.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.45f,1,2.8f));
                var lift=haze.velocityOverLifetime;lift.enabled=true;
                lift.y=.57f;lift.x=-.5f;
                var noise=haze.noise;noise.enabled=true;noise.strength=.36f;noise.frequency=.65f;noise.scrollSpeed=.33f;
                var fade=haze.colorOverLifetime;fade.enabled=true;
                var ramp=new Gradient();ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(.24f,0),new GradientAlphaKey(1,.29f),new GradientAlphaKey(0,1)});
                fade.color=ramp;
                var soft=new Material(Resources.Load<Shader>("PaletteParticles")){mainTexture=ProceduralArt.SoftParticleTexture,color=Color.white};
                owned.Add(soft);haze.GetComponent<ParticleSystemRenderer>().sharedMaterial=soft;haze.Play();
            }
            haze.Emit(25);
            nextDraw=Time.time+(g.SelectedSmokeTool==SmokeTool.Rig?.7f:Mathf.Max(.16f,1.4f/(1+g.Data.lungs*.35f)));
        }
    }
}
