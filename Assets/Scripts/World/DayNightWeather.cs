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
        private ParticleSystem _rain;
        private float _weatherTimer = 35f;
        private float _wetness;

        private AudioSource thunder;
        private float nextStrike=7, afterglow, delay;
        private Vector4 strike;
        private void OnDisable()
        {
            Shader.SetGlobalFloat("_FarmRain",0);
            Shader.SetGlobalVector("_DistantFlash",Vector4.zero);
        }
        static AudioClip MakeThunder()
        {
            // Filtered noise with two rolling echoes, no sampled audio.
            const int rate=24000;
            float[] samples=new float[rate*6];
            var rng=new System.Random(8201);
            float low=0,rumble=0,air=0,peak=.001f;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                float noise=(float)rng.NextDouble()*2-1;
                air+=.11f*(noise-air);
                low+=.029f*(air-low);
                rumble+=.008f*(low-rumble);
                float env=Mathf.Min(1,t*6)*Mathf.Exp(-t*.76f)+.43f*Mathf.Exp(-Mathf.Abs(t-1.25f)*3)+.19f*Mathf.Exp(-Mathf.Abs(t-2.67f)*2);
                samples[i]=(low-rumble+.06f*air)*env*Mathf.Clamp01(6-t)*Mathf.Min(1,t*20);
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            for(int i=0;i<samples.Length;i++)samples[i]/=peak;
            var clip=AudioClip.Create("Valley thunder",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        internal void PreviewThunder()
        {
            // The test bench pauses simulation. Play directly on the audio clock.
            thunder.volume=JuiceSystem.Instance ? JuiceSystem.Instance.SfxVolume*.38f : 0;
            thunder.Stop();
            thunder.Play();
        }
        void Storm(GameManager game,float rain)
        {
            thunder.volume=JuiceSystem.Instance ? JuiceSystem.Instance.SfxVolume*.38f : 0;
            float dt=Time.deltaTime;
            if(delay>0 && (delay-=dt)<=0)thunder.Play();
            if(WeatherName!="DRIZZLE")nextStrike=7;
            else if(rain>.65f && (nextStrike-=dt)<=0)
            {
                nextStrike=Random.Range(15f,29f);
                float angle=(game.Player.transform.eulerAngles.y+Random.Range(-46f,46f))*Mathf.Deg2Rad;
                strike=new(Mathf.Sin(angle),Mathf.Cos(angle),0,Random.value);
                afterglow=1;
                delay=Random.Range(2.8f,5.2f);
                thunder.pitch=Random.Range(.86f,1.09f);
            }
            afterglow=Mathf.Max(0,afterglow-dt*1.38f);
            strike.z=afterglow*afterglow*rain;
            Shader.SetGlobalVector("_DistantFlash",strike);
        }

        private void Awake()
        {
            Night=Darkness(GameManager.Instance.Data.smoked);
            Shader.SetGlobalFloat(NightId,Night);
            GameObject wind = new("Farm Breeze"); wind.transform.SetParent(transform); wind.transform.rotation = Quaternion.Euler(0, 28f, 0);
            _wind = wind.AddComponent<WindZone>(); _wind.mode = WindZoneMode.Directional; _wind.windMain = .28f; _wind.windTurbulence = .35f; _wind.windPulseMagnitude = .25f; _wind.windPulseFrequency = .18f;
            thunder=gameObject.AddComponent<AudioSource>();
            thunder.playOnAwake=false;
            thunder.clip=MakeThunder();
            BuildRain();
        }

        private void Update()
        {
            if (_sun == null) _sun = GameObject.Find("Sun")?.GetComponent<Light>();
            GameManager game = GameManager.Instance;
            if (_sun == null || game == null || !game.Started) return;
            _wetness = Mathf.MoveTowards(_wetness, WeatherName == "DRIZZLE" ? 1f : 0f, Time.deltaTime*.19f);
            Shader.SetGlobalFloat("_FarmRain",_wetness);
            Night=Mathf.MoveTowards(Night,Darkness(game.Data.smoked),Time.unscaledDeltaTime*.115f);
            Shader.SetGlobalFloat(NightId,Night);
            _sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(12,29,Night),Mathf.Lerp(193,163,Night),0);
            float cloudCover = Mathf.SmoothStep(0,1,_wetness);
            _sun.intensity = Mathf.Lerp(.965f,.69f,cloudCover)*Mathf.Lerp(1,.64f,Night);
            _sun.intensity+=.23f*strike.z;
            _sun.color = Color.Lerp(new Color(1f,.764f,.546f),new Color(.55f,.72f,1f),Night);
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
                _rain.transform.position = game.Player.transform.position + Vector3.up * 10f+Vector3.left*1.45f;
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
            main.startSize = new ParticleSystem.MinMaxCurve(.011f,.022f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.8f,.89f,1,.28f),new Color(1,.94f,.82f,.52f));
            main.maxParticles = 1800; main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = _rain.emission; emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = _rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(28f, .4f, 28f);
            ParticleSystem.VelocityOverLifetimeModule velocity = _rain.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World; velocity.y = -13f; velocity.x = 2.1f; velocity.z=.52f;
            ParticleSystemRenderer renderer = _rain.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale=.022f; renderer.lengthScale=1;
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("RainStreak"));
            _rain.Play();
        }

        private void OnDestroy()
        {
            if(thunder)Destroy(thunder.clip);
            if(_rain) Destroy(_rain.GetComponent<ParticleSystemRenderer>().sharedMaterial);
        }
    }
}
