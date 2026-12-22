using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class DayNightWeather : MonoBehaviour
    {
        public string WeatherName { get; private set; } = "CLEAR";
        internal static readonly Color ValleyHaze = new(.388f,.412f,.471f);
        private Light _sun;
        private WindZone _wind;
        private ParticleSystem _rain;
        private float _weatherTimer = 35f;
        private float _wetness;

        private void OnDisable() => Shader.SetGlobalFloat("_FarmRain",0);

        private void Awake()
        {
            GameObject wind = new("Farm Breeze"); wind.transform.SetParent(transform); wind.transform.rotation = Quaternion.Euler(0, 28f, 0);
            _wind = wind.AddComponent<WindZone>(); _wind.mode = WindZoneMode.Directional; _wind.windMain = .28f; _wind.windTurbulence = .35f; _wind.windPulseMagnitude = .25f; _wind.windPulseFrequency = .18f;
            BuildRain();
        }

        private void Update()
        {
            if (_sun == null) _sun = GameObject.Find("Sun")?.GetComponent<Light>();
            GameManager game = GameManager.Instance;
            if (_sun == null || game == null || !game.Started) return;
            _wetness = Mathf.MoveTowards(_wetness, WeatherName == "DRIZZLE" ? 1f : 0f, Time.deltaTime*.19f);
            Shader.SetGlobalFloat("_FarmRain",_wetness);
            _sun.transform.rotation = Quaternion.Euler(12f, 193f, 0);
            float cloudCover = Mathf.SmoothStep(0,1,_wetness);
            _sun.intensity = Mathf.Lerp(1.08f,.72f,cloudCover);
            _sun.color = Color.Lerp(Palette.Orange, Palette.Sun, .72f);
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.SkyNight, Palette.Purple, .28f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.Purple, Palette.Orange, .42f);
            RenderSettings.ambientGroundColor = Color.Lerp(Palette.Ink, Palette.Soil, .24f);
            RenderSettings.ambientIntensity = Mathf.Lerp(.54f,.46f,cloudCover);
            RenderSettings.fogColor = Color.Lerp(ValleyHaze,new Color(.395f,.424f,.535f),cloudCover);
            RenderSettings.fogEndDistance = Mathf.Lerp(870f,385f,cloudCover);
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_TopColor"))
            {
                RenderSettings.skybox.SetColor("_TopColor", Color.Lerp(Palette.SkyNight, Palette.Purple, .16f));
                RenderSettings.skybox.SetColor("_MidColor", Color.Lerp(Palette.Purple, Palette.SkyNight, .32f));
                RenderSettings.skybox.SetColor("_HorizonColor", Color.Lerp(Palette.Orange, Palette.Cream, .34f));
                RenderSettings.skybox.SetColor("_GroundColor", Color.Lerp(Palette.Hill, Palette.Soil, .38f));
                RenderSettings.skybox.SetColor("_CloudColor", Color.Lerp(Palette.Cream, Palette.Gold, .28f));
                RenderSettings.skybox.SetColor("_SunColor", Color.Lerp(Palette.Gold, Palette.Cream, .62f));
                RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(1.04f,.82f,cloudCover));
                RenderSettings.skybox.SetFloat("_Overcast", cloudCover);
            }

            if (_rain != null && game.Player != null)
            {
                _rain.transform.position = game.Player.transform.position + Vector3.up * 15f;
                var emission = _rain.emission;
                emission.rateOverTime = 520f * cloudCover;
            }
            _weatherTimer -= Time.deltaTime;
            if (_weatherTimer <= 0f)
            {
                string[] choices = { "CLEAR", "CLEAR", "BREEZY", "DRIZZLE" };
                SetWeather(choices[Random.Range(0, choices.Length)]);
                _weatherTimer = Random.Range(35f, 65f);
                if (game.HUD != null) game.HUD.Toast($"Weather changed: {WeatherName}");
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
            ParticleSystem.MainModule main = _rain.main; main.loop = true; main.playOnAwake = true; main.startLifetime = 1.25f; main.startSpeed = 0f; main.startSize = .52f; main.startColor = Palette.WithAlpha(Palette.Sky, .46f); main.maxParticles = 900; main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = _rain.emission; emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = _rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34f, 1f, 34f);
            ParticleSystem.VelocityOverLifetimeModule velocity = _rain.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World; velocity.y = -18f;
            ParticleSystemRenderer renderer = _rain.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Billboard;
            Shader shader = Resources.Load<Shader>("PaletteParticles");
            Material material = new(shader) { name = "Transparent Rain", color = Palette.WhiteModulator, mainTexture = ProceduralArt.RainTexture };
            if (material.HasProperty("_Mode")) material.SetFloat("_Mode", 2f);
            if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_ALPHABLEND_ON"); material.renderQueue = 3000; renderer.material = material;
            _rain.Play();
        }
    }
}
