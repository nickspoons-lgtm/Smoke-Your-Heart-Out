using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class OrchardTruck
    {
        readonly List<Transform> wheels=new();
        readonly Collider[] hits=new Collider[24];
        readonly RaycastHit[] sight=new RaycastHit[16];
        readonly Vector3[] exits={new(.2f,.13f,2),new(.2f,.13f,-2),new(-3.6f,.13f,0),new(3.6f,.13f,0)};
        TruckCutter cutter;
        float slip, cameraPitch=19;
        public static int GripBonus(int tier)=>12*Clamp(tier,0,4);
        // Tire compound and tread affect braking and lateral grip independently of the engine.
        static float Grip(int tier,float wetness)
        {
            float dry=1+GripBonus(tier)*.01f;
            return dry*(1-Clamp01(wetness)*(.36f-.065f*tier));
        }
        public static int CutWidth(int rank)=>rank<2?0:2*Min(rank,GameManager.MaxLevel(UpgradeType.Truck))-1;
        public bool Cutting=>cutter && cutter.Active;
        public bool InRows=>transform.position.z>FarmWorld.RowStart+3.8f && transform.position.z<TractorRoute.Last+4 &&
            Abs(transform.position.x)<FarmWorld.FieldWidth*.5f+4;
        float sinceSample;
        bool requested;
        int delivered;
        float feedback;
        Vector3 lastCut;
        bool rare;

        public bool CutterOn=>requested;
        internal void RequestCut(bool on)
        {
            requested=on && Driving && GameManager.Instance.Data.truck>=2;
            if(!requested){sinceSample=0;cutter.Animate(false,0);}
        }

        void Work(GameManager game,Vector3 pos,Quaternion heading,float step)
        {
            int width=CutWidth(game.Data.truck);
            if(width==0 || !requested || pos.z<FarmWorld.RowStart+3.8f || step==0 ||
               game.Data.Tank(0).bud>=game.Data.Tank(0).Capacity)return;
            sinceSample+=Abs(step);
            if(sinceSample<.72f)return;
            sinceSample-=.72f;
            var center=pos-heading*Vector3.right*2.94f;
            int n=game.GatherTank(0,center,width*.5f,Mathf.Max(64,width*width+24),out var first,out int gold);
            if(n==0)return;
            delivered+=n;
            rare|=gold>0;
            lastCut=first;
        }

        void ReportCut(GameManager game)
        {
            if(delivered==0)return;
            game.HUD.ShowHarvest(lastCut,delivered,rare);
            game.Notify();
            delivered=0;rare=false;feedback=.35f;
        }
        AudioSource motor;
        readonly List<ParticleSystem> dust=new();
        static readonly int PickupFrame=Shader.PropertyToID("_PickupFrame");
        void UpdateFrame()
        {
            var p=transform.position;
            var f=transform.right;
            Shader.SetGlobalVector(PickupFrame,new Vector4(p.x,p.z,f.x,f.z));
        }
        void OnDisable()=>Shader.SetGlobalVector(PickupFrame,Vector4.zero);
        EngineSmoke tailpipe;
        void LateUpdate()
        {
            var game=GameManager.Instance;
            if(game && cutter)
            {
                cutter.Equip(game.Data.truck);
                cutter.FitTires(game.Data.traction,wheels);
            }
            tailpipe.SetLoad(Driving,speed);
            if(!Driving)return;
            motor.mute=game==null || game.Paused;
        }
        void Trail()
        {
            var paint=new Material(Resources.Load<Shader>("PaletteParticles"))
                { mainTexture=ProceduralArt.SoftParticleTexture,color=Color.white };
            owned.Add(paint);
            foreach(int sign in new[]{-1,1})
            {
                var puff=new GameObject("Wheel dust");
                puff.transform.SetParent(transform,false);
                puff.transform.localPosition=new(-1.86f,.18f,sign*1.05f);
                var fx=puff.AddComponent<ParticleSystem>();
                fx.Stop();
                var main=fx.main;
                main.startSize=new ParticleSystem.MinMaxCurve(.32f,.78f);
                main.startSpeed=.44f;
                main.startLifetime=.63f;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.maxParticles=40;
                var shape=fx.shape;
                shape.shapeType=ParticleSystemShapeType.Sphere;
                shape.radius=.11f;
                var fade=fx.colorOverLifetime;
                fade.enabled=true;
                var gradient=new Gradient();
                gradient.SetKeys(new[]{new GradientColorKey(new Color(.82f,.51f,.26f),0),new GradientColorKey(Palette.Cream,1)},
                    new[]{new GradientAlphaKey(.44f,0),new GradientAlphaKey(0,1)});
                fade.color=gradient;
                var rate=fx.emission;
                rate.rateOverTime=0;
                fx.GetComponent<ParticleSystemRenderer>().sharedMaterial=paint;
                dust.Add(fx);
                fx.Play();
            }
        }
        BoxCollider shell;
        float speed,steer,roll,orbit,followYaw;
        public bool Driving {get; private set;}
        public int Kmh=>RoundToInt(Abs(speed)*3.6f);
        public static int TopSpeed(int level)=>level switch {0=>0,1=>54,2=>72,3=>90,_=>108};
        public bool Near(Vector3 p)=>(shell.ClosestPoint(p)-p).sqrMagnitude<4.41f;

        Vector3 parkingSpot;
        Quaternion parkedHeading;
        internal bool AtHome=>(transform.position-parkingSpot).sqrMagnitude<16f;
        internal bool Relocate(GameManager game,bool returning,Vector3 row,Quaternion heading)
        {
            if(!Driving)return false;
            var target=returning?row:parkingSpot;
            var rotation=returning?heading:parkedHeading;
            if(Blocked(target,rotation))
            {
                game.HUD.Toast(returning?"Your row is blocked. Try again.":"Truck parking blocked. Ticket kept.");
                return false;
            }
            ReportCut(game);
            RequestCut(false);
            slip=speed=steer=orbit=0;
            followYaw=rotation.eulerAngles.y+90;
            cameraPitch=19;
            transform.SetPositionAndRotation(target,rotation);
            foreach(var fx in dust)
            {
                var emission=fx.emission;
                emission.rateOverTime=0;
                fx.Clear();
            }
            UpdateFrame();
            Follow(game.Player,0);
            return true;
        }

        void StartMotor()
        {
            parkingSpot=transform.position;
            parkedHeading=transform.rotation;
            shell=GetComponent<BoxCollider>();
            UpdateFrame();
            Trail();
            tailpipe=EngineSmoke.Fit(transform,new(-2.72f,.391f,.70f),new(-1,.16f,0),false);
            var clip=AudioClip.Create("Pickup V8",22050,1,22050,false);
            var samples=new float[22050];
            for(int i=0;i<samples.Length;i++)
            {
                float a=2*PI*i/samples.Length;
                float rumble=Sin(48*a+.16f*Sin(12*a))+.53f*Sin(96*a)+.33f*Sin(144*a)+.15f*Sin(240*a);
                samples[i]=.49f*TanhSoft(rumble)*(.89f+.11f*Cos(6*a));
            }
            clip.SetData(samples,0);owned.Add(clip);
            motor=gameObject.AddComponent<AudioSource>();
            motor.playOnAwake=false;motor.clip=clip;motor.loop=true;motor.volume=0;
        }
        static float TanhSoft(float x)=>x/(1+Abs(x));

        bool Blocked(Vector3 position,Quaternion rotation)
        {
            var shop=GameManager.Instance.World.Shop;
            if(shop && shop.Contains(position+rotation*Vector3.right*2.65f))return true;
            if(shop && shop.Contains(position-rotation*Vector3.right*2.65f))return true;
            if(Abs(position.x)>TractorRoute.Edge+9 || position.z < -66 || (position.z < -32 && Abs(position.x)>70) || position.z>TractorRoute.Last+6)return true;
            int n=Physics.OverlapBoxNonAlloc(position+Vector3.up*1.14f,new Vector3(2.65f,.96f,1.14f),hits,
                rotation,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(hits[i]!=shell)return true;
            return n==hits.Length;
        }
        public bool Toggle(GameManager game)
        {
            var player=game.Player;
            var controller=player.GetComponent<CharacterController>();
            if(!Driving)
            {
                if(!Near(player.transform.position))return false;
                if(game.Data.truck<1){game.HUD.Toast("Press F at the tire stand by the barn to buy the pickup.");return false;}
                controller.enabled=false;
                Driving=true;
                slip=speed=steer=orbit=0;
                followYaw=transform.eulerAngles.y+90;
                motor.Play();
                Follow(player,0);
                return true;
            }
            if(Abs(speed)>1){game.HUD.Toast("Brake with Space before getting out.");return false;}
            foreach(var offset in exits)
            {
                Vector3 p=transform.TransformPoint(offset);
                if(Physics.CheckCapsule(p+Vector3.up*.39f,p+Vector3.up*1.43f,.39f,~0,QueryTriggerInteraction.Ignore))continue;
                Driving=false;
                requested=false;sinceSample=0;
                cutter.Animate(false,0);
                ReportCut(game);
                motor.Stop();
                foreach(var fx in dust){var emission=fx.emission;emission.rateOverTime=0;}
                speed=0;
                player.transform.SetPositionAndRotation(p,Quaternion.LookRotation(transform.right));
                player.View.localPosition=new(0,1.62f,0);
                player.View.localRotation=Quaternion.identity;
                player.View.GetComponent<Camera>().fieldOfView=72;
                controller.enabled=true;
                return true;
            }
            game.HUD.Toast("Move the truck away from obstacles to exit.");
            return false;
        }
        public void Drive(GameManager game,float gas,float turn,bool brake,float mouse,float delta,bool boost=false)
        {
            if(!Driving || game.Paused || game.RaidActive)return;
            int level=game.Data.truck;
            float top=TopSpeed(level)/3.6f;
            float target=brake?0:gas*top*(gas<0?.46f:boost?1f:.62f);
            float grip=Grip(game.Data.traction,Shader.GetGlobalFloat("_FarmRain"));
            float acceleration=brake?31*grip:gas*speed<0?20*grip:gas==0?5:Min(12*grip,4.6f+Min(level,4)*1.7f);
            speed=MoveTowards(speed,target,acceleration*delta);
            steer=MoveTowards(steer,turn,delta*(2.3f+Min(level,4)*.56f));
            float angle=steer*Lerp(32,10,Clamp01(Abs(speed)/top));
            // At speed the tires take time to redirect momentum after steering.
            float demand=steer*Sign(speed)*SmoothStep(0,1,InverseLerp(3,22,Abs(speed)));
            float drift=demand*Clamp(35-22*grip,1.5f,23);
            slip=Lerp(slip,drift,1-Exp(-delta*6*grip));
            var lag=Quaternion.Euler(0,-slip,0);
            float distance=speed*delta;
            int steps=Max(1,CeilToInt(Abs(distance)/.28f));
            float step=distance/steps;
            Vector3 pos=transform.position;
            Quaternion heading=transform.rotation;
            for(int i=0;i<steps && step!=0;i++)
            {
                float yaw=step*Tan(angle*Deg2Rad)/3.365f*Rad2Deg;
                var next=heading*Quaternion.Euler(0,yaw,0);
                var point=pos+lag*(heading*Vector3.right+next*Vector3.right)*(.5f*step);
                if(Blocked(point,next) || game.World.Garage.Reserved(point,pos)){slip=speed=0;break;}
                pos=point; heading=next;
                Work(game,pos,heading,step);
                roll=Repeat(roll-step/.49f*Rad2Deg,360);
            }
            transform.SetPositionAndRotation(pos,heading);
            foreach(var hub in wheels)
                hub.localRotation=Quaternion.Euler(0,hub.localPosition.x>0?angle:0,roll);
            UpdateFrame();
            cutter.Equip(level);
            bool active=requested && InRows && level>=2 && Abs(speed)>.05f &&
                game.Data.Tank(0).bud<game.Data.Tank(0).Capacity;
            cutter.Animate(active,speed*delta);
            feedback-=delta;
            if(feedback<=0 || !active || rare)ReportCut(game);
            foreach(var fx in dust)
            {
                var emission=fx.emission;
                emission.rateOverTime=Abs(speed)*1.35f*(1-Shader.GetGlobalFloat("_FarmRain"));
            }
            float load=Abs(speed)/top;
            motor.pitch=Lerp(.91f,2.23f,load)+.16f*Abs(gas);
            motor.volume=JuiceSystem.Instance.SfxVolume*(.21f+.21f*load);
            orbit=Repeat(orbit+mouse*3,360f);
            Follow(game.Player,delta);
        }
        void Follow(FirstPersonFarmer player,float dt)
        {
            player.transform.SetPositionAndRotation(transform.position,Quaternion.LookRotation(transform.right));
            followYaw=LerpAngle(followYaw,transform.eulerAngles.y+90+orbit,1-Exp(-dt*8));
            var focus=transform.position+Vector3.up*1.45f;
            cameraPitch=Lerp(cameraPitch,Cutting?29:19,1-Exp(-dt*6));
            Vector3 back=Quaternion.Euler(cameraPitch,followYaw,0)*Vector3.back;
            float length=8.3f;
            int count=Physics.SphereCastNonAlloc(focus,.23f,back,sight,length,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(sight[i].collider!=shell)length=Min(length,Max(2.9f,sight[i].distance-.1f));
            var eye=focus+back*length+Vector3.up*Max(0,5-length);
            player.View.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            player.View.GetComponent<Camera>().fieldOfView=63+Abs(speed)*.28f;
        }
    }
}
