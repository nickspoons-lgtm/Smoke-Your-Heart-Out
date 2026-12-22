using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class SunsetAtmosphere : MonoBehaviour
    {
        private ParticleSystem _motes;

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
        }

        private void LateUpdate()
        {
            FirstPersonFarmer player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (_motes != null && player != null)
                _motes.transform.position = player.transform.position + new Vector3(0f, 5.5f, 8f);
        }
    }
}
