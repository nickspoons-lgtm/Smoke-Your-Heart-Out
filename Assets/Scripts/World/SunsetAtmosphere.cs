using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class SunsetAtmosphere : MonoBehaviour
    {
        private ParticleSystem _motes;

        ValleySwallows flock;
        Mesh horizon;
        Material mist;
        Transform belt;

        void CreateHaze()
        {
            // Only shade the strip where the far terrain reaches the panorama.
            // Depth testing leaves the barn, machinery and foreground plants alone.
            var strip=new FarmCraft();
            strip.Skin(96,1,(u,v)=>{
                float angle=(u-.5f)*2*Mathf.PI;
                return new Vector3(Mathf.Sin(angle),Mathf.Lerp(-.18f,.32f,v),Mathf.Cos(angle))*186;
            });
            horizon=strip.Bake("Low valley mist");
            mist=new Material(Resources.Load<Shader>("ValleyMist"));
            belt=FarmCraft.Mount(transform,horizon,mist,default);
            var r=belt.GetComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;
        }
        internal void Scatter(Vector3 cut)=>flock?.Scatter(cut);
        Mesh swarm;
        Material lightMaterial;
        MeshRenderer lights;

        void CreateFireflies()
        {
            const int count = 216;
            var random = new System.Random(420);
            var vertices = new Vector3[count * 4];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var cell = new Vector3((float)random.NextDouble() * 64, (float)random.NextDouble(), (float)random.NextDouble() * 64);
                for (int j = 0; j < 4; j++)
                {
                    vertices[i * 4 + j] = cell;
                    uv[i * 4 + j] = new Vector2((j & 1) * 2 - 1, (j & 2) - 1);
                }
                int n = i * 6, k = i * 4;
                triangles[n] = k;
                triangles[n + 1] = triangles[n + 3] = k + 1;
                triangles[n + 2] = triangles[n + 4] = k + 2;
                triangles[n + 5] = k + 3;
            }
            swarm = new Mesh { name = "Firefly seeds", vertices = vertices, uv = uv, triangles = triangles,
                bounds = new Bounds(Vector3.zero, Vector3.one * 80) };
            var root = new GameObject("Orchard fireflies");
            root.transform.SetParent(transform);
            root.AddComponent<MeshFilter>().sharedMesh = swarm;
            lights = root.AddComponent<MeshRenderer>();
            lights.shadowCastingMode = ShadowCastingMode.Off;
            lights.receiveShadows = false;
            lights.allowOcclusionWhenDynamic = false;
            lightMaterial = new Material(Resources.Load<Shader>("FieldFireflies"));
            lights.sharedMaterial = lightMaterial;
        }

        void OnDestroy()
        {
            flock?.Dispose();
            Destroy(mist);Destroy(horizon);
            Destroy(swarm);
            Destroy(lightMaterial);
        }

        private void Awake()
        {
            GameObject root = new("Golden Sunset Pollen");
            root.transform.SetParent(transform);
            _motes = root.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = _motes.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.03f, .16f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .105f);
            main.maxParticles = 260;
            main.startColor = new ParticleSystem.MinMaxGradient(
                Palette.WithAlpha(Palette.Gold, .18f),
                Palette.WithAlpha(Palette.Cream, .62f));

            ParticleSystem.EmissionModule emission = _motes.emission;
            emission.rateOverTime = 20f;

            ParticleSystem.ShapeModule shape = _motes.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, 13f, 46f);

            ParticleSystem.VelocityOverLifetimeModule velocity = _motes.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.035f, .055f);
            velocity.y = new ParticleSystem.MinMaxCurve(.035f, .12f);
            velocity.z = new ParticleSystem.MinMaxCurve(-.025f, .045f);

            ParticleSystem.NoiseModule noise = _motes.noise;
            noise.enabled = true;
            noise.strength = .18f;
            noise.frequency = .12f;
            noise.scrollSpeed = .06f;
            noise.damping = true;

            ParticleSystem.ColorOverLifetimeModule color = _motes.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Palette.Gold, 0f),
                    new GradientColorKey(Palette.Cream, .48f),
                    new GradientColorKey(Palette.Orange, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(.54f, .18f),
                    new GradientAlphaKey(.42f, .72f),
                    new GradientAlphaKey(0f, 1f)
                });
            color.color = gradient;

            ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Shader shader = Resources.Load<Shader>("PaletteParticles");
            Material material = new(shader)
            {
                name = "Warm Floating Pollen",
                color = Palette.WithAlpha(Palette.Cream, .55f),
                mainTexture = ProceduralArt.SoftParticleTexture
            };
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = 3000;
            renderer.material = material;
            _motes.Play();
            CreateFireflies();
            flock=new ValleySwallows(transform);
            CreateHaze();
        }

        private void LateUpdate()
        {
            FirstPersonFarmer player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if(player && player.View)
            {
                belt.position=player.View.position;
                flock.Tick(belt.position,Time.deltaTime,DayNightWeather.Night,Shader.GetGlobalFloat("_FarmRain"));
            }
            lights.enabled = player && player.transform.position.z > -29 && Shader.GetGlobalFloat("_FarmNight") > .18f;
            if (lights.enabled) lights.transform.position = player.transform.position;
            if (_motes != null && player != null)
                _motes.transform.position = player.transform.position + new Vector3(0f, 5.5f, 8f);
        }
    }
}
