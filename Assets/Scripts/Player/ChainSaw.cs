using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    internal sealed class ChainSaw
    {
        public readonly Transform Root;
        readonly Transform bar;
        readonly Transform[] teeth=new Transform[38];
        readonly Material paint=FarmWorld.Mat(new Color(.88f,.146f,.024f),.23f);
        readonly Material rubber=FarmWorld.Mat(new Color(.044f,.049f,.057f));
        readonly Material metal=FarmWorld.Mat(new Color(.55f,.62f,.67f),.65f);
        readonly Material brass=FarmWorld.Mat(new Color(.96f,.54f,.1f),.46f);
        readonly AudioSource motor;
        readonly AudioClip whine;
        int rank;
        public Vector3 Front=>Root.localPosition+Root.localRotation*new Vector3(-.128f,.144f,.084f);
        public Vector3 Contact=>Root.localPosition+Root.localRotation*new Vector3(0,0,.51f);
        public ChainSaw(Transform parent, bool displayOnly=false)
        {
            metal.EnableKeyword("_EMISSION");
            metal.SetColor("_EmissionColor",new Color(.079f,.088f,.094f));
            Root=new GameObject("Orchard chainsaw").transform;
            Root.SetParent(parent,false);
            void Rod(Vector3 start,Vector3 end,float size,Material finish)
            {
                var t=PrimitivePart(Root,PrimitiveType.Cylinder,"Saw tubing",(start+end)*.5f,
                    new(size,Vector3.Distance(start,end)*.5f,size),finish);
                t.localRotation=Quaternion.FromToRotation(Vector3.up,end-start);
            }
            RoundedPart(Root,"Engine",Vector3.zero,new(.25f,.191f,.31f),paint);
            RoundedPart(Root,"Air filter",new(0,.094f,-.03f),new(.206f,.058f,.191f),rubber);
            for(int j=-3;j<=3;j++)
                RoundedPart(Root,"Cooling fin",new(0,.125f,j*.023f-.03f),new(.175f,.012f,.01f),metal);
            Rod(new(-.136f,0,0),new(.136f,0,0),.16f,rubber);
            Rod(new(-.142f,0,0),new(.142f,0,0),.131f,paint);
            Rod(new(-.146f,0,0),new(.146f,0,0),.053f,brass);
            Rod(new(0,.058f,-.135f),new(0,.06f,-.344f),.053f,rubber);
            Rod(new(0,.06f,-.344f),new(0,-.08f,-.294f),.043f,rubber);
            Rod(new(0,-.08f,-.294f),new(0,-.071f,-.139f),.043f,paint);
            Rod(new(-.18f,.144f,.084f),new(.142f,.144f,.084f),.043f,rubber);
            for(int s=-1;s<=1;s+=2)
                Rod(new(s*.097f,-.053f,.079f),new(s*(s<0?.18f:.142f),.144f,.084f),.038f,rubber);
            bar=new GameObject("Guide bar").transform;
            bar.SetParent(Root,false);
            bar.localPosition=Vector3.forward*.14f;
            RoundedPart(bar,"Chain",new(0,0,.23f),new(.029f,.121f,.467f),rubber);
            RoundedPart(bar,"Alloy",new(0,0,.23f),new(.032f,.098f,.465f),metal);
            for(int i=0;i<3;i++)
            {
                float size=i==0?.12f:i==1?.096f:.03f;
                PrimitivePart(bar,PrimitiveType.Cylinder,"Sprocket",new(0,0,.46f),new(size,.015f+i*.002f,size),
                    i==0?rubber:i==1?metal:brass).localRotation=Quaternion.Euler(0,0,90);
            }
            for(int i=0;i<teeth.Length;i++)
                teeth[i]=RoundedPart(bar,"Cutter",Vector3.zero,new(.04f,.018f,.016f),i%2==0?metal:rubber);
            if(displayOnly)
            {
                Sweep(0,0,1); // Set the chain teeth without creating a motor.
                return;
            }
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
                bar.localScale=new(1,1,1+.15f*(rank-1));
                paint.color=rank switch {1=>new(.88f,.146f,.024f),2=>new(.98f,.44f,.021f),
                    3=>new(.039f,.51f,.395f),_=>new(.78f,.042f,.02f)};
            }
            float sweep=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.65f,p));
            Root.localPosition=Vector3.Lerp(new(.24f,-.84f,.49f),new(.22f-.1f*sweep,-.23f+.001f*Mathf.Sin(37*p),.67f),lift);
            Root.localRotation=Quaternion.Euler(-25+7*sweep,-38-23*sweep,25+11*sweep);
            for(int i=0;i<teeth.Length;i++)
            {
                float arc=Mathf.PI*.06f;
                float t=Mathf.Repeat(i/(float)teeth.Length+p*.65f,1)*(.92f+arc);
                float a=Mathf.Clamp((t-.46f)/.06f,0,Mathf.PI);
                float z=t<.46f?t:t>.46f+arc?.92f+arc-t:.46f+.06f*Mathf.Sin(a);
                teeth[i].localPosition=new(0,.061f*Mathf.Cos(a),z);
                teeth[i].localRotation=Quaternion.Euler(a*Mathf.Rad2Deg,0,0);
            }
            return Root.localPosition+Root.localRotation*new Vector3(0,.06f,-.248f);
        }
        public void Dispose()
        {
            foreach(var obj in new Object[]{paint,rubber,metal,brass,whine})Object.Destroy(obj);
        }
    }
}
