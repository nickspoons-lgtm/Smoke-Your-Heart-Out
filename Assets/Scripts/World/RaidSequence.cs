using static SmokeYourHeartOut.Coachwork;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public static partial class RaidSequence
    {
        private sealed class PatrolVehicle
        {
            public Transform root;
            public Material redMaterial, blueMaterial;
            public Light redLight, blueLight;
            public Transform[] wheels;
            public AudioSource siren;
            public float roll;
        }

        internal sealed class HourlyPatrol
        {
            static readonly string[] Warnings={
                "Nice place. Be a shame if we had to come back with paperwork.",
                "Funny how the wind carries things. All the way to the station.",
                "Enjoy your coffee. We can wait.",
                "Leave the porch light on. Next time we might come inside."
            };
            PatrolVehicle car;
            int hour;
            float elapsed;
            bool warned;
            public bool Active=>car!=null && car.root.gameObject.activeSelf;
            static readonly Vector3 Gate=new(55,0,-4.2f), Stop=new(6,0,-4.2f);
            internal const float TurnRadius=2.72f;
            public void Begin(GameManager game,int visit)
            {
                End(game);
                car??=CreatePatrolVehicle(game.World.transform,"County Sheriff Patrol",Gate,0,false);
                hour=visit;
                elapsed=0;
                warned=false;
                car.root.SetPositionAndRotation(Gate,Quaternion.Euler(0,180,0));
                car.root.gameObject.SetActive(true);
                car.siren.spatialBlend=.65f;
                car.siren.volume=0;
                car.siren.time=hour%2==0?.21f:5.9f;
                car.siren.Play();
            }
            public void Quiet()
            {
                if(Active)car.siren.volume=0;
            }
            public void Advance(GameManager game,float dt)
            {
                if(!Active)return;
                elapsed+=dt;
                if(elapsed>=20){End(game);return;}
                if(elapsed<=12)
                    MoveVehicle(car,Vector3.Lerp(Gate,Stop,Mathf.SmoothStep(0,1,elapsed/5f)));
                else Depart(elapsed-12);
                SetSirenLights(car,.5f+.5f*Mathf.Sin(elapsed*8));
                MixApproach(car.siren,elapsed,.155f,4.65f);
                if(!warned && elapsed>=4)
                {
                    warned=true;
                    game.HUD.SheriffWarning(Warnings[hour-DayNightWeather.StartHour-1]);
                    // Only mark a visit delivered once the player can read it.
                    if(!game.Testing)game.Data.lastPatrolHour=hour;
                }
                if(elapsed>=12 && warned)game.HUD.SheriffWarning(null);
            }
            // Trace the rear axle through a half-circle, then accelerate east.
            // The first second eases out of the stop. Speed is continuous at the exit.
            void Depart(float seconds)
            {
                const float radius=TurnRadius, rear=1.55f, turn=4f;
                float speed=Mathf.PI*radius/(turn-.5f);
                float arc=speed*(seconds<1?.5f*seconds*seconds:Mathf.Min(seconds,turn)-.5f);
                float angle=arc/radius;
                var axle=Stop+new Vector3(rear-radius*Mathf.Sin(angle),0,radius*(Mathf.Cos(angle)-1));
                float straight=Mathf.Max(0,seconds-turn);
                axle.x+=straight*(speed+2.35f*straight);
                float yaw=180-angle*Mathf.Rad2Deg;
                float steer=Mathf.SmoothStep(0,1,seconds/.42f)*(1-Mathf.SmoothStep(0,1,(seconds-turn+.22f)/.44f));
                MoveVehicle(car,axle+Quaternion.Euler(0,yaw,0)*Vector3.right*rear,yaw,steer);
            }

            public void End(GameManager game)
            {
                if(!Active)return;
                car.siren.Stop();
                car.root.gameObject.SetActive(false);
                game.HUD.SheriffWarning(null);
            }
        }

        public static IEnumerator Run(FarmWorld world)
        {
            GameManager game = GameManager.Instance;
            game.HUD.StartRaidShot();
            game.Player.View.Find("Animated First Person Hands").gameObject.SetActive(false);
            Camera camera = game.Player.View.GetComponent<Camera>();
            // The west lane contains the barn and workshop. Both units enter from the east.
            Vector3 leadStart = new(48,0,-5.55f), backupStart = new(59,0,-8.96f);
            var lead = CreatePatrolVehicle(world.transform,"County Sheriff Lead",leadStart,0);
            var backup = CreatePatrolVehicle(world.transform,"County Sheriff Backup",backupStart,.12f);
            var dust = CreateRoadDust(world.transform);
            float timer=0, dustTimer=0;
            while (timer < 7.25f)
            {
                timer += Time.deltaTime;
                MixApproach(lead.siren,timer,.18f,6.25f);
                MixApproach(backup.siren,timer-.65f,.105f,6.5f);
                float leadProgress = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,4.85f,timer));
                float backupProgress = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,5.52f,timer));
                MoveVehicle(lead,Vector3.Lerp(leadStart,new(6,0,-5.55f),leadProgress));
                MoveVehicle(backup,Vector3.Lerp(backupStart,new(13,0,-8.96f),backupProgress));

                float phase = .5f+.5f*Mathf.Sin(timer*10f);
                SetSirenLights(lead,phase);
                SetSirenLights(backup,1-phase);
                // Cut under the fade so a distant player never travels through terrain.
                float fade = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.85f,timer)) *
                             (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1.31f,timer)));
                game.HUD.RaidFrame(fade,timer);
                if (timer >= .87f)
                {
                    float drift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,6.9f,timer));
                    camera.transform.position = Vector3.Lerp(new(-1,2.4f,-9.88f),new(-.27f,1.12f,-10.46f),drift);
                    Vector3 focus = lead.root.position + new Vector3(1.2f*(1-drift),1.18f,0);
                    camera.transform.rotation = Quaternion.LookRotation(focus-camera.transform.position);
                    camera.fieldOfView = Mathf.Lerp(24,38,drift);
                }

                dustTimer -= Time.deltaTime;
                if (dustTimer <= 0)
                {
                    if (leadProgress>.02f && leadProgress<.985f) EmitDust(dust,lead.root.position+new Vector3(1.6f,.22f,-.9f),6);
                    if (backupProgress>.02f && backupProgress<.985f) EmitDust(dust,backup.root.position+new Vector3(1.6f,.22f,-.9f),5);
                    dustTimer=.065f;
                }
                yield return null;
            }
            lead.siren.Stop(); backup.siren.Stop();
            game.HUD.RaidFrame(0,2);
            yield return Shootout(world,game,camera,lead,backup,dust);
            game.FinishRaid();
        }

        private static PatrolVehicle CreatePatrolVehicle(Transform parent, string label, Vector3 position, float colorOffset, bool sound=true)
        {
            Transform root = new GameObject(label).transform; root.SetParent(parent); root.position = position;
            Material navy = FarmWorld.Mat(Color.Lerp(Palette.Ink, Palette.PoliceBlue, .12f), .48f);
            Material cream = FarmWorld.Mat(Palette.Cream, .18f);
            Material metal = FarmWorld.Mat(Palette.Metal, .7f);
            Material rubber = FarmWorld.Mat(new Color(.055f,.043f,.064f), .04f);
            Material glass = new Material(Resources.Load<Shader>("PatrolGlass"));
            glass.SetTexture("_Valley",Resources.Load<Texture2D>("Textures/ApricotValley"));
            glass.SetTexture("_Billows",Resources.Load<Texture2D>("Textures/SunsetBillows"));
            Material gold = FarmWorld.Mat(Palette.Gold, .25f);
            Material red = Emissive(Palette.PoliceRed);
            Material blue = Emissive(Palette.PoliceBlue);

            Material lamps = Emissive(new Color(1,.83f,.52f));
            // Cross sections run from the rocker panel up to the hood.
            Shell(root,"Patrol body",navy,
                new(.39f,-2.14f,2.21f,.92f,.24f),new(.52f,-2.36f,2.42f,1.04f,.27f),
                new(1.13f,-2.34f,2.39f,1.06f,.28f),new(1.25f,-2.25f,2.24f,.98f,.31f),
                new(1.31f,-2.13f,2.03f,.87f,.32f));
            Shell(root,"County livery",cream,new(.66f,-2.37f,2.395f,1.06f,.3f),new(1.14f,-2.35f,2.395f,1.071f,.3f));
            Shell(root,"Gold coach line",gold,new(.65f,-2.38f,2.40f,1.071f,.31f),new(.71f,-2.38f,2.40f,1.072f,.31f));
            Shell(root,"Wraparound glass",glass,new(1.24f,-2.16f,1.12f,.985f,.22f),new(1.97f,-1.83f,.34f,.825f,.22f));
            Shell(root,"Roof",navy,new(1.94f,-1.88f,.4f,.86f,.23f),new(2.015f,-1.84f,.35f,.85f,.23f),new(2.06f,-1.68f,.21f,.69f,.22f));
            RoundedPart(root,"Chrome bumper",new(2.41f,.57f,0),new(.15f,.16f,1.9f),metal);
            RoundedPart(root,"Radiator",new(2.422f,.91f,0),new(.09f,.46f,1.76f),rubber);
            for(int i=-2;i<=2;i++)
                RoundedPart(root,"Grille",new(2.48f,.91f+.081f*i,0),new(.035f,.027f,.95f),metal);

            var tire=ProceduralArt.BuildLatheMesh("Radial with sidewall beads",new Vector2[]{
                new(.259f,-.138f),new(.31f,-.161f),new(.323f,-.157f),new(.33f,-.164f),
                new(.402f,-.16f),new(.42f,-.15f),new(.44f,-.151f),new(.473f,-.123f),
                new(.49f,-.087f),new(.49f,-.057f),new(.477f,-.05f),new(.49f,-.043f),
                new(.49f,.043f),new(.477f,.05f),new(.49f,.057f),new(.49f,.087f),
                new(.473f,.123f),new(.44f,.151f),new(.42f,.15f),new(.402f,.16f),
                new(.33f,.164f),new(.323f,.157f),new(.31f,.161f),new(.259f,.138f)},48);
            var font=Resources.Load<Font>("Fonts/BarlowCondensed-SemiBold");
            var ink=new Material(Resources.Load<Shader>("PaintedLetters")) { mainTexture=font.material.mainTexture };
            void Mark(string value,Vector3 pos,float yaw,float width,Color color)
            {
                var t=new GameObject("County marking").AddComponent<TextMesh>();
                t.transform.SetParent(root,false); t.transform.localPosition=pos;
                t.transform.localRotation=Quaternion.Euler(0,yaw,0);
                t.anchor=TextAnchor.MiddleCenter; t.alignment=TextAlignment.Center;
                t.font=font; t.fontSize=96; t.color=color; t.text=value;
                var renderer=t.GetComponent<MeshRenderer>(); renderer.sharedMaterial=ink;
                t.characterSize=width/Mathf.Max(.01f,renderer.localBounds.size.x);
            }
            string unit=colorOffset>0 ? "28" : "14";
            RoundedPart(root,"Nudge bar",new(2.621f,.69f,0),new(.105f,.115f,1.03f),rubber);
            RoundedPart(root,"Bumper lip",new(2.4f,.443f,0),new(.17f,.093f,1.85f),navy);
            RoundedPart(root,"Plate",new(2.68f,.674f,0),new(.028f,.176f,.419f),cream);
            Mark("SHF "+unit,new(2.7f,.676f,0),-90,.337f,Palette.Ink);
            RoundedPart(root,"Guard",new(2.58f,1.133f,0),new(.087f,.06f,.95f),rubber);
            Transform[] wheels = new Transform[4]; int wheelIndex = 0;
            for(int side=-1;side<=1;side+=2)
            {
                RoundedPart(root,"Push bumper",new(2.59f,.837f,side*.434f),new(.156f,.74f,.081f),rubber)
                    .localRotation=Quaternion.Euler(0,0,7);
                RoundedPart(root,"Reflector",new(2.665f,.865f,side*.434f),new(.022f,.201f,.042f),metal)
                    .localRotation=Quaternion.Euler(0,0,7);
                RoundedPart(root,"Strobe",new(2.51f,.986f,side*.225f),new(.068f,.071f,.212f),side==1?blue:red);
                RoundedPart(root,"Indicator",new(2.405f,.735f,side*.825f),new(.065f,.065f,.153f),gold);
                RoundedPart(root,"Sill trim",new(-.48f,1.241f,side*.987f),new(2.98f,.04f,.057f),metal);
                RoundedPart(root,"Pinstripe",new(0,.756f,side*1.082f),new(2.2f,.022f,.021f),navy);
                Mark("SHERIFF",new(-.584f,.904f,side*1.089f),side==1?180:0,.68f,Palette.Ink);
                Mark(unit,new(-1.631f,1.414f,side*.962f),side==1?180:0,.226f,Palette.Cream);
                void Pillar(float a,float b,float width)
                {
                    Vector3 start=new(a,1.23f,.966f*side),end=new(b,1.98f,.815f*side);
                    RoundedPart(root,"Window post",(start+end)/2,new(width,(end-start).magnitude+.04f,.09f),navy)
                        .localRotation=Quaternion.FromToRotation(Vector3.up,end-start);
                }
                Pillar(-2.04f,-1.72f,.24f);
                Pillar(-1.26f,-1.23f,.09f);
                Pillar(-.35f,-.43f,.11f);
                Pillar(.97f,.22f,.105f);
                RoundedPart(root,"Running board",new(0,.39f,side*1.055f),new(1.88f,.085f,.21f),rubber);
                RoundedPart(root,"Mirror arm",new(.68f,1.34f,side*1.077f),new(.085f,.088f,.34f),rubber);
                PrimitivePart(root,PrimitiveType.Sphere,"Mirror",new(.68f,1.4f,side*1.24f),new(.19f,.18f,.31f),navy);
                RoundedPart(root,"Door seam",new(-.35f,.92f,side*1.068f),new(.017f,.56f,.018f),navy);
                foreach(float x in new[]{-.88f,-.19f})
                    RoundedPart(root,"Latch",new(x,1.085f,side*1.084f),new(.18f,.048f,.036f),navy);
                PrimitivePart(root,PrimitiveType.Sphere,"Seal",new(.33f,.924f,side*1.08f),new(.43f,.43f,.035f),navy);
                Vector3[] star=new Vector3[11]; int[] faces=new int[30];
                for(int i=0;i<10;i++){
                    float angle=i*Mathf.PI/5;
                    star[i+1]=new Vector3(side*Mathf.Sin(angle),Mathf.Cos(angle),0)*(i%2==0?.195f:.088f);
                    faces[i*3+1]=(i+1)%10+1;faces[i*3+2]=i+1;
                }
                Surface(root,"Deputy star",gold,star,faces).localPosition=new(.33f,.924f,side*1.103f);
                foreach(float z in new[]{.599f,.782f})
                    PrimitivePart(root,PrimitiveType.Cylinder,"Lamp bezel",new(2.488f,.92f,side*z),new(.192f,.036f,.192f),metal).localRotation=Quaternion.Euler(0,0,90);
                foreach(float z in new[]{.599f,.782f})
                    PrimitivePart(root,PrimitiveType.Sphere,"Headlamp",new(2.528f,.92f,side*z),new(.09f,.165f,.165f),lamps);
                Light beam=new GameObject("Low beam").AddComponent<Light>();
                beam.transform.SetParent(root,false);beam.transform.localPosition=new(2.54f,.91f,side*.69f);
                beam.transform.localRotation=Quaternion.Euler(13,90,0);
                beam.type=LightType.Spot;beam.color=new Color(1,.83f,.58f);beam.range=11;beam.spotAngle=49;beam.intensity=4;
                foreach(float x in new[]{-1.55f,1.52f})
                {
                    for(int i=-6;i<=6;i++){
                        float angle=i*Mathf.PI/12;
                        RoundedPart(root,"Wheel arch",new(x+.561f*Mathf.Sin(angle),.49f+.561f*Mathf.Cos(angle),side*1.089f),
                            new(.176f,.098f,.135f),navy).localRotation=Quaternion.Euler(0,0,-15*i);
                    }
                    var wheel=new GameObject("County radial",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                    wheel.SetParent(root,false);wheel.localPosition=new(x,.49f,side*1.04f);
                    wheel.localRotation=Quaternion.Euler(90,0,0);
                    wheel.GetComponent<MeshFilter>().sharedMesh=tire;
                    wheel.GetComponent<MeshRenderer>().sharedMaterial=rubber;
                    void Disc(string label,float y,float size,float depth,Material mat) =>
                        PrimitivePart(wheel,PrimitiveType.Cylinder,label,new(0,side*y,0),new(size,depth,size),mat);
                    Disc("Alloy",.13f,.585f,.03f,metal);
                    Disc("Inset",.16f,.516f,.01f,rubber);
                    Disc("Rotor",.173f,.354f,.006f,navy);
                    Disc("Hub",.19f,.19f,.028f,metal);
                    Disc("Cap",.219f,.10f,.008f,navy);
                    for(int i=0;i<6;i++)
                    {
                        var turn=Quaternion.Euler(0,i*60,0);
                        RoundedPart(wheel,"Machined spoke",turn*new Vector3(.182f,side*.18f,0),new(.197f,.035f,.054f),metal).localRotation=turn;
                        PrimitivePart(wheel,PrimitiveType.Cylinder,"Lug",turn*new Vector3(.079f,side*.223f,0),new(.022f,.012f,.022f),gold);
                    }
                    wheels[wheelIndex++]=wheel;
                }
            }
            RoundedPart(root,"Siren rail",new(-.43f,2.08f,0),new(.33f,.105f,1.52f),rubber);
            Transform redBar=RoundedPart(root,"Red lamp",new(-.43f,2.2f,-.4f),new(.29f,.155f,.68f),red);
            Transform blueBar=RoundedPart(root,"Blue lamp",new(-.43f,2.2f,.4f),new(.29f,.155f,.68f),blue);
            PrimitivePart(root,PrimitiveType.Cylinder,"Antenna",new(-1.53f,2.34f,.52f),new(.021f,.32f,.021f),rubber).localRotation=Quaternion.Euler(0,0,10);
            for(int j=-4;j<=4;j++)
                RoundedPart(root,"Light bar divider",new(-.43f,2.197f,j*.18f),new(.309f,.161f,j==0?.132f:.013f),rubber);
            Light redLight = CreatePointLight(redBar, Palette.PoliceRed, colorOffset);
            Light blueLight = CreatePointLight(blueBar, Palette.PoliceBlue, colorOffset + .5f);
            AudioSource siren = root.gameObject.AddComponent<AudioSource>();
            siren.clip=Resources.Load<AudioClip>("Audio/CountySiren");
            siren.loop=false;
            siren.volume=0;
            siren.playOnAwake=false;
            siren.spatialBlend=.56f;
            siren.minDistance=8f;
            siren.maxDistance=90f;
            siren.dopplerLevel=0;
            if(sound)
            {
                bool second=colorOffset>0;
                siren.pitch=second?.945f:1;
                siren.time=second?3.72f:.07f;
                siren.Play();
            }
            return new PatrolVehicle { root = root, redMaterial = red, blueMaterial = blue, redLight = redLight, blueLight = blueLight, wheels = wheels, siren = siren };
        }

        private static void MoveVehicle(PatrolVehicle vehicle, Vector3 position,float yaw=180,float steer=0)
        {
            float distance=Vector3.Distance(vehicle.root.position,position);
            vehicle.root.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            vehicle.roll=(vehicle.roll-distance/.49f*Mathf.Rad2Deg)%360;
            foreach (var wheel in vehicle.wheels)
            {
                float angle=wheel.localPosition.x>0?-steer*Mathf.Atan2(3.07f,HourlyPatrol.TurnRadius-wheel.localPosition.z)*Mathf.Rad2Deg:0;
                wheel.localRotation=Quaternion.Euler(90,angle,0)*Quaternion.AngleAxis(vehicle.roll,Vector3.up);
            }
        }

        private static void SetSirenLights(PatrolVehicle vehicle, float phase)
        {
            vehicle.redMaterial.SetColor("_EmissionColor",Palette.PoliceRed*(phase*3));
            vehicle.blueMaterial.SetColor("_EmissionColor",Palette.PoliceBlue*((1-phase)*3));
            vehicle.redLight.intensity = .2f+phase*4;
            vehicle.blueLight.intensity = .2f+(1-phase)*4;
        }

        private static Material Emissive(Color color)
        {
            Material material = FarmWorld.Mat(color, .18f); material.name = "Animated Sheriff Light";
            if (material.HasProperty("_EmissionColor")) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 2.2f); }
            return material;
        }

        private static Light CreatePointLight(Transform parent, Color color, float phase)
        {
            Light light = new GameObject("Emergency Light Spill").AddComponent<Light>(); light.transform.SetParent(parent); light.transform.localPosition = new Vector3(0, .25f + phase * .01f, 0);
            light.type = LightType.Point; light.color = color; light.range = 14f; light.intensity = .25f; light.shadows = LightShadows.None; return light;
        }

        private static ParticleSystem CreateRoadDust(Transform parent)
        {
            GameObject go = new("County Arrival Road Dust"); go.transform.SetParent(parent);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main; main.loop = false; main.playOnAwake = false; main.maxParticles = 320; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -.015f;
            ParticleSystem.EmissionModule emission = system.emission; emission.enabled = false;
            ParticleSystem.NoiseModule noise = system.noise; noise.enabled = true; noise.strength = .28f; noise.frequency = .35f; noise.scrollSpeed = .12f;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .42f, 1, 1.7f));
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime; color.enabled = true; Gradient gradient = new(); gradient.SetKeys(new[] { new GradientColorKey(Palette.Path, 0), new GradientColorKey(Palette.Cream, 1) }, new[] { new GradientAlphaKey(.42f, 0), new GradientAlphaKey(0, 1) }); color.color = gradient;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Billboard;
            Shader shader = Resources.Load<Shader>("PaletteParticles"); Material material = new(shader) { name = "Road Dust Particle", mainTexture = ProceduralArt.SoftParticleTexture, color = Palette.WhiteModulator };
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); material.SetInt("_ZWrite", 0); material.EnableKeyword("_ALPHABLEND_ON"); material.renderQueue = 3000; renderer.material = material;
            return system;
        }

        private static void EmitDust(ParticleSystem system, Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ParticleSystem.EmitParams emit = new() { position = position + Random.insideUnitSphere * .35f, velocity = Vector3.up * Random.Range(.4f, 1.2f) + Vector3.right * Random.Range(.3f, 1.1f) + Random.insideUnitSphere * .22f, startLifetime = Random.Range(.75f, 1.3f), startSize = Random.Range(.35f, .72f), startColor = Palette.WithAlpha(Palette.Path, Random.Range(.48f, .69f)) };
                system.Emit(emit, 1);
            }
        }

        static float EffectsLevel=>JuiceSystem.Instance?JuiceSystem.Instance.SfxVolume:.8f;

        // A single field recording, staggered between cars. Keep the tail out
        // of the dialogue and let distance handle the far end of the approach.
        static void MixApproach(AudioSource source,float time,float gain,float end)
        {
            float arrival=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.74f,time));
            float stop=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(end-1.47f,end,time));
            source.volume=EffectsLevel*gain*arrival*stop;
        }
    }
}
