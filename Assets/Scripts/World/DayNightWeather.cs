using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class DayNightWeather : MonoBehaviour
    {
        public string WeatherName { get; private set; } = "CLEAR";
        internal static readonly Color ValleyHaze = new(.388f,.412f,.471f);
        static readonly int NightId=Shader.PropertyToID("_FarmNight");
        public static float Night {get; private set;}
        public static string Phase=>Night<.25f?"Sunset":Night<.76f?"Twilight":"Night";
        // The sky and the 4–8 PM clock use shared smoke only. Keep the final 12% at night.
        public const int StartHour=4;
        public const int VisitMinute=(7-StartHour)*60;
        public const int NightMinute=(8-StartHour)*60;
        public const int FullNight=(int)((long)GameData.Goal*88/100);
        public static float Darkness(int total)
        {
            float progress=Mathf.Clamp01(total/(float)FullNight);
            return Mathf.SmoothStep(0,1,Mathf.Pow(progress,.7f));
        }
        public static int ClockMinutes(int shared)=>shared>=FullNight ? NightMinute : Mathf.Min(NightMinute-1,Mathf.FloorToInt(NightMinute*Darkness(shared)));
        private Light _sun;
        private WindZone _wind;
        internal static float WindHeading {get;private set;}=72;
        private ParticleSystem _rain;
        float rainHeight;
        private float _weatherTimer = 35f;
        private float _wetness;
        float gust;
        static readonly int GustId=Shader.PropertyToID("_RowGust");

        private AudioSource thunder;
        readonly AudioClip[] rolls=new AudioClip[25];
        readonly System.Random stormRandom=new();
        int rollIndex;

        void LoadRolls()
        {
            for(int i=0;i<rolls.Length;i++)
            {
                string name=i==0?"ValleyThunder":$"ValleyThunder{i+1:00}";
                var clip=Resources.Load<AudioClip>("Audio/"+name);
                if(!clip)Debug.LogError($"Missing thunder clip {name}");
                rolls[i]=clip;
            }
            rollIndex=rolls.Length;
        }

        void PlayRoll()
        {
            if(rollIndex==rolls.Length)
            {
                // In the first five draws, exclude the preceding cycle's final five.
                // The remaining twenty positions are shuffled without restrictions.
                int gap=thunder.clip ? 5 : 0;
                for(int i=0;i<rolls.Length;i++)
                {
                    int j=stormRandom.Next(i,i<gap?rolls.Length-gap:rolls.Length);
                    (rolls[i],rolls[j])=(rolls[j],rolls[i]);
                }
                rollIndex=0;
            }
            thunder.Stop();
            thunder.clip=rolls[rollIndex++];
            thunder.Play();
        }
        private float nextStrike=7, afterglow, delay;
        private Vector4 strike;
        private void OnDisable()
        {
            Shader.SetGlobalFloat("_FarmRain",0);
            Shader.SetGlobalVector("_DistantFlash",Vector4.zero);
        }
        internal void PreviewThunder()
        {
            if (!WorkshopAccess.Allowed) return;
            // The test bench pauses simulation. Play directly on the audio clock.
            thunder.volume=JuiceSystem.Instance ? JuiceSystem.Instance.SfxVolume*.38f : 0;
            thunder.pitch=1;
            PlayRoll();
        }
        void Storm(GameManager game,float rain)
        {
            thunder.volume=JuiceSystem.Instance ? JuiceSystem.Instance.SfxVolume*.38f : 0;
            float dt=Time.deltaTime;
            if(delay>0 && (delay-=dt)<=0)PlayRoll();
            if(WeatherName!="DRIZZLE")nextStrike=7;
            else if(rain>.65f && (nextStrike-=dt)<=0)
            {
                nextStrike=Random.Range(15f,29f);
                float angle=(game.Player.transform.eulerAngles.y+Random.Range(-46f,46f))*Mathf.Deg2Rad;
                strike=new(Mathf.Sin(angle),Mathf.Cos(angle),0,Random.value);
                afterglow=1;
                delay=Random.Range(2.8f,5.2f);
                thunder.pitch=Random.Range(.93f,1.025f);
            }
            afterglow=Mathf.Max(0,afterglow-dt*1.38f);
            strike.z=afterglow*afterglow*rain;
            Shader.SetGlobalVector("_DistantFlash",strike);
        }

        private void Awake()
        {
            Shader.SetGlobalFloat(GustId,0);
            Night=Darkness(GameManager.Instance.Data.smoked);
            Shader.SetGlobalFloat(NightId,Night);
            GameObject wind = new("Farm Breeze"); wind.transform.SetParent(transform); wind.transform.rotation = Quaternion.Euler(0, 28f, 0);
            _wind = wind.AddComponent<WindZone>(); _wind.mode = WindZoneMode.Directional; _wind.windMain = .28f; _wind.windTurbulence = .35f; _wind.windPulseMagnitude = .25f; _wind.windPulseFrequency = .18f;
            thunder=gameObject.AddComponent<AudioSource>();
            thunder.playOnAwake=false;
            LoadRolls();
            BuildRain();
        }

        private void Update()
        {
            if (_sun == null) _sun = GameObject.Find("Sun")?.GetComponent<Light>();
            GameManager game = GameManager.Instance;
            if (_sun == null || game == null || !game.Started) return;
            _wetness = Mathf.MoveTowards(_wetness, WeatherName == "DRIZZLE" ? 1f : 0f, Time.deltaTime*.19f);
            Shader.SetGlobalFloat("_FarmRain",_wetness);
            gust=Mathf.MoveTowards(gust,WeatherName=="BREEZY"?1f:WeatherName=="DRIZZLE"?.52f:0,Time.deltaTime*.42f);
            Shader.SetGlobalFloat(GustId,gust);
            float time=Time.time;
            WindHeading=74+(12+16*gust)*Mathf.Sin(time*.22f)+6*Mathf.Sin(time*.73f);
            _wind.transform.localRotation=Quaternion.Euler(0,WindHeading,0);
            Night=Mathf.MoveTowards(Night,Darkness(game.Data.smoked),Time.unscaledDeltaTime*.115f);
            Shader.SetGlobalFloat(NightId,Night);
            _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(12,29,Night),Mathf.Lerp(193,163,Night),0);
            float cloudCover = Mathf.SmoothStep(0,1,_wetness);
            _sun.intensity = Mathf.Lerp(.965f,.69f,cloudCover)*Mathf.Lerp(1,.64f,Night);
            _sun.intensity+=.68f*strike.z;
            _sun.color = Color.Lerp(new Color(1f,.764f,.546f),new Color(.55f,.72f,1f),Night);
            _sun.color=Color.Lerp(_sun.color,new Color(.8f,.88f,1),strike.z*.72f);
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.SkyNight, Palette.Purple, .28f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.Purple, Palette.Orange, .42f);
            RenderSettings.ambientGroundColor = Color.Lerp(Palette.Ink, Palette.Soil, .24f);
            RenderSettings.ambientIntensity = Mathf.Lerp(.50f,.44f,cloudCover);
            RenderSettings.fogColor = Color.Lerp(ValleyHaze,new Color(.395f,.424f,.535f),cloudCover);
            RenderSettings.fogEndDistance = Mathf.Lerp(870f,385f,cloudCover);
            RenderSettings.ambientSkyColor=Color.Lerp(RenderSettings.ambientSkyColor,new Color(.34f,.46f,.76f),Night);
            RenderSettings.ambientEquatorColor=Color.Lerp(RenderSettings.ambientEquatorColor,new Color(.28f,.31f,.58f),Night);
            RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.115f,.159f,.33f),Night);
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_TopColor"))
            {
                RenderSettings.skybox.SetColor("_TopColor", Color.Lerp(Palette.SkyNight, Palette.Purple, .16f));
                RenderSettings.skybox.SetColor("_MidColor", Color.Lerp(Palette.Purple, Palette.SkyNight, .32f));
                RenderSettings.skybox.SetColor("_HorizonColor", new Color(1f,.715f,.464f));
                RenderSettings.skybox.SetColor("_GroundColor", Color.Lerp(Palette.Hill, Palette.Soil, .38f));
                RenderSettings.skybox.SetColor("_CloudColor", Color.Lerp(Palette.Cream, Palette.Gold, .28f));
                RenderSettings.skybox.SetColor("_SunColor", Color.Lerp(Palette.Gold, Palette.Cream, .62f));
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(.94f,.78f,cloudCover));
                RenderSettings.skybox.SetFloat("_Overcast", cloudCover);
            }

            if (_rain != null && game.Player != null)
            {
                // Keep drops alive all the way down to the lane, even in jetpack flight.
                Vector3 feet=game.Player.transform.position;
                float height=Mathf.Max(10,Mathf.Ceil(feet.y+5));
                if(height!=rainHeight)
                {
                    rainHeight=height;
                    var main=_rain.main;
                    main.startLifetime=height/13f+.21f;
                }
                _rain.transform.position=new(feet.x-height*.145f,height,feet.z-height*.04f);
                var emission = _rain.emission;
                emission.rateOverTime = 2060f * cloudCover;
            }
            if(game.Player && !game.Paused)Storm(game,cloudCover);
            if(FarmCoop.Guest)return;
            _weatherTimer -= Time.deltaTime;
            if (_weatherTimer <= 0f)
            {
                string[] choices = { "CLEAR", "CLEAR", "BREEZY", "DRIZZLE" };
                SetWeather(choices[Random.Range(0, choices.Length)]);
                _weatherTimer = Random.Range(35f, 65f);
            }
        }

        public void SetWeather(string weather)
        {
            WeatherName = weather;
            _wind.windMain = weather == "BREEZY" ? .95f : weather == "DRIZZLE" ? .58f : .28f;
            _wind.windTurbulence = weather == "BREEZY" ? .8f : .35f;
        }

        private void BuildRain()
        {
            GameObject rain = new("Readable Drizzle"); rain.transform.SetParent(transform);
            _rain = rain.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = _rain.main; main.loop = true; main.playOnAwake = true; main.startLifetime = .81f; main.startSpeed = 0f;
            main.startSize = .32f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.8f,.89f,1,.28f),new Color(1,.94f,.82f,.52f));
            main.maxParticles = 5200; main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = _rain.emission; emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = _rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(28f, .4f, 28f);
            ParticleSystem.VelocityOverLifetimeModule velocity = _rain.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World; velocity.y = -13f; velocity.x = 2.1f; velocity.z=.52f;
            ParticleSystemRenderer renderer = _rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            renderer.alignment=ParticleSystemRenderSpace.View;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{
                ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.Center
            });
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("RainStreak"));
            // Keep showers visible through windows. Each footprint is in
            // world XZ and clips only the part of a streak below the roof.
            var home=Farmhouse.Site;
            var workshop=TestWorkshop.Site;
            renderer.sharedMaterial.SetVectorArray("_Roofs",new Vector4[]{
                new(-36,-22,8.3f,6.3f),
                new(home.x,home.z,4.97f,3.78f),
                new(home.x,home.z+5,4.94f,1.52f),
                new(-36,-60.8f,6.5f,4.37f),
                new(-20.5f,-14.75f,3.9f,1.88f),
                new(-53,-5.6f,3.85f,4.56f),
                new(workshop.x,workshop.z,WorkshopAccess.Allowed?1.7f:0f,2.31f)
            });
            renderer.sharedMaterial.SetFloatArray("_RoofY",new[]{8.8f,7.9f,4.4f,6f,4.85f,5.4f,3.7f});
            _rain.Play();
        }

        private void OnDestroy()
        {
            if(_rain) Destroy(_rain.GetComponent<ParticleSystemRenderer>().sharedMaterial);
        }
    }
}
