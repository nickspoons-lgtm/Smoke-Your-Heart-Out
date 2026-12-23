using UnityEngine;


namespace SmokeYourHeartOut
{
    internal sealed partial class ChainSaw
    {
        public readonly Transform Root;
        static readonly Vector3 Outlet=new(.176f,.076f,.105f);
        readonly ParticleSystem exhaust;
        readonly Material smoke;
        readonly Transform bar;
        readonly Material paint=Finish(new Color(.88f,.146f,.024f),0);
        readonly Material rubber=Finish(new Color(.042f,.051f,.062f),1);
        readonly Material metal=Finish(new Color(.58f,.68f,.72f),2);
        readonly Material brass=Finish(new Color(.98f,.58f,.15f),3);
        readonly Material ivory=Finish(new Color(.98f,.85f,.57f),0);
        readonly AudioSource motor;
        readonly AudioClip whine;
        int rank;
        public Vector3 Front=>Root.localPosition+Root.localRotation*new Vector3(-.128f,.144f,.084f);
        public Vector3 CutSpan=>Root.localRotation*Vector3.forward*(length*.42f);
        public Vector3 Contact=>Root.localPosition+Root.localRotation*new Vector3(0,.054f,.14f+length*.78f);
        public ChainSaw(Transform parent, bool displayOnly=false)
        {
            Root=new GameObject("Orchard chainsaw").transform;
            Root.SetParent(parent,false);
            Engine();
            Batch(Root);
            bar=new GameObject("Guide bar").transform;
            bar.SetParent(Root,false);
            bar.localPosition=Vector3.forward*.14f;
            BuildGuide();
            if(displayOnly)
            {
                Sweep(0,0,1); // Set the chain teeth without creating a motor.
                return;
            }
            // The plume detaches from the moving bar but stays in the hand camera.
            var fumes=new GameObject("Two-stroke exhaust");
            fumes.transform.SetParent(parent,false);
            exhaust=fumes.AddComponent<ParticleSystem>();
            exhaust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=exhaust.main;
            main.maxParticles=28;main.startSpeed=0;main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var shape=exhaust.shape;shape.enabled=false;
            var emission=exhaust.emission;emission.enabled=false;
            var size=exhaust.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.24f,1,1.6f));
            var fade=exhaust.colorOverLifetime;fade.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(new(.37f,.42f,.49f),0),new GradientColorKey(new(.94f,.9f,.79f),1)},
                new[]{new GradientAlphaKey(.58f,0),new GradientAlphaKey(.33f,.35f),new GradientAlphaKey(0,1)});
            fade.color=gradient;
            smoke=new Material(Resources.Load<Shader>("PaletteParticles")){mainTexture=ProceduralArt.SoftParticleTexture,color=Color.white};
            fumes.GetComponent<ParticleSystemRenderer>().sharedMaterial=smoke;
            exhaust.Play();
            motor=parent.gameObject.AddComponent<AudioSource>();
            motor.loop=true;
            motor.playOnAwake=false;
            motor.volume=0;
            whine=AudioClip.Create("Low orchard motor",44100,1,44100,false);
            float[] samples=new float[44100];
            for(int i=0;i<samples.Length;i++)
            {
                float turn=2*Mathf.PI*i/samples.Length;
                float phase=turn*92+.24f*Mathf.Sin(3*turn)+.12f*Mathf.Sin(11*turn);
                samples[i]=(.94f+.06f*Mathf.Sin(7*turn))*(.55f*Mathf.Sin(phase)+.16f*Mathf.Sin(phase*2)+.06f*Mathf.Sin(phase*3));
            }
            whine.SetData(samples,0);
            motor.clip=whine;
            Root.gameObject.SetActive(false);
        }
        float settleAt,drive;
        public void Rev(int tier)
        {
            settleAt=Time.unscaledTime+.34f;
            drive=.98f+.019f*tier;
            Vector3 at=Root.localPosition+Root.localRotation*Outlet;
            for(int i=0;i<6;i++)
            {
                float t=i*.2f;
                exhaust.Emit(new ParticleSystem.EmitParams{position=at,
                    velocity=Root.localRotation*Vector3.right*(.38f+.35f*t)+Vector3.up*(.4f+.53f*t)
                        +Vector3.forward*(.094f*Mathf.Sin(4*i)),
                    startLifetime=.31f+.14f*t,startSize=.082f+.068f*t},1);
            }
            if(!motor.isPlaying)motor.Play();
        }
        public void TickMotor()
        {
            if(!motor.isPlaying)return;
            bool cutting=Time.unscaledTime<settleAt && Time.timeScale>0;
            float gain=cutting?.155f*JuiceSystem.Instance.SfxVolume:0;
            motor.volume=Mathf.MoveTowards(motor.volume,gain,Time.unscaledDeltaTime*(cutting?1.15f:.41f));
            motor.pitch=Mathf.MoveTowards(motor.pitch,cutting?drive:.88f,Time.unscaledDeltaTime*.6f);
            if(!cutting && motor.volume<=0)motor.Stop();
        }
        public Vector3 Sweep(float p,float lift,int tier)
        {
            if(rank!=tier)
            {
                rank=tier;
                SizeGuide(rank);
                paint.color=rank switch {1=>new(.88f,.146f,.024f),2=>new(.98f,.44f,.021f),
                    3=>new(.039f,.51f,.395f),_=>new(.78f,.042f,.02f)};
            }
            float sweep=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.65f,p));
            Root.localPosition=Vector3.Lerp(new(.24f,-.84f,.49f),new(.22f-.1f*sweep,-.23f+.001f*Mathf.Sin(37*p),.67f),lift);
            float bite=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.29f,.52f,p));
            Root.localRotation=Quaternion.Euler(-23+8*sweep+2*bite,-40-23*sweep,9+15*sweep-3*bite);
            AdvanceChain(p);
            return Root.localPosition+Root.localRotation*new Vector3(0,.06f,-.248f);
        }
        public void Dispose()
        {
            if(smoke)Object.Destroy(smoke);
            foreach(var mesh in owned)Object.Destroy(mesh);
            foreach(var obj in new Object[]{paint,rubber,metal,brass,ivory,whine})if(obj)Object.Destroy(obj);
        }
    }
}
