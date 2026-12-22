using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class JuiceSystem : MonoBehaviour
    {
        public static JuiceSystem Instance { get; private set; }
        public float FlashAlpha { get; private set; }
        public Color FlashColor { get; private set; }
        public Vector3 ShakeOffset { get; private set; }
        public float SfxVolume { get; private set; } = .8f;
        public float AmbientVolume { get; private set; } = .28f;
        private const string MusicKey = "Audio.Porchlight";
        public static float SavedMusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, .34f));
        private AudioSource _music;
        private float _musicVolume, _musicFade;

        private float _trauma, _magnitude;
        private ParticleSystem _leafSystem, _smokeSystem, _smokeCoreSystem;
        private AudioSource _sfxSource, _ambientSource;
        private AudioClip _harvestClip, _rollClip, _jointClip, _bongClip, _pressClip, _dabClip, _adrenalineClip;
        private readonly Dictionary<int, AudioClip> _tones = new();

        private void Awake()
        {
            Instance = this;
            _leafSystem = CreateParticlePool("Pooled Leaf Burst", false);
            _smokeSystem = CreateParticlePool("Pooled Soft Smoke", true);
            _smokeCoreSystem = CreateParticlePool("Pooled Mint Smoke Core", true, true);
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false; _sfxSource.spatialBlend = 0f;
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false; _ambientSource.loop = true; _ambientSource.spatialBlend = 0f;
            _ambientSource.clip = CreateAmbientClip(); _ambientSource.volume = AmbientVolume; _ambientSource.Play();
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0;
            _music.priority = 48;
            _music.volume = 0;
            _musicVolume = SavedMusicVolume;
            _music.clip = Resources.Load<AudioClip>("Audio/Porchlight");
            if (_music.clip) _music.Play();
            else Debug.LogError("Missing Porchlight score");
            _harvestClip = CreateActionClip("Leaf Snip", ActionSound.Harvest);
            _rollClip = CreateActionClip("Paper Roll", ActionSound.Roll);
            _jointClip = CreateActionClip("Joint Draw", ActionSound.Joint);
            _bongClip = CreateActionClip("Glass Bubble", ActionSound.Bong);
            _pressClip = CreateActionClip("Press Impact", ActionSound.Press);
            _dabClip = CreateActionClip("Dab Sizzle", ActionSound.Dab);
            _adrenalineClip = CreateActionClip("Adrenaline Rise", ActionSound.Adrenaline);
        }

        private void Update()
        {
            // Keep playing through the pause menu so the slider can be auditioned.
            bool raid = GameManager.Instance.RaidActive;
            _musicFade = Mathf.MoveTowards(_musicFade,raid ? 0 : 1,Time.unscaledDeltaTime * (raid ? .92f : .56f));
            _music.volume = .55f * _musicVolume * _musicFade;
            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 2.8f);
            FlashAlpha = Mathf.Max(0f, FlashAlpha - Time.unscaledDeltaTime * 2.4f);
            float shake = _trauma * _trauma * _magnitude * .008f;
            ShakeOffset = new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
        }

        public void SetMusicVolume(float value)
        {
            _musicVolume = Mathf.Clamp01(value);
#if UNITY_EDITOR
            if (SaveSystem.PreviewOnly) return;
#endif
            PlayerPrefs.SetFloat(MusicKey, _musicVolume);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            _sfxSource.volume = SfxVolume;
        }

        public void SetAmbientVolume(float value)
        {
            AmbientVolume = Mathf.Clamp01(value);
            _ambientSource.volume = AmbientVolume;
        }

        public void Punch(float flash, float shake, Color color)
        {
            FlashAlpha = Mathf.Max(FlashAlpha, flash);
            FlashColor = color;
            _trauma = Mathf.Max(_trauma, .72f);
            _magnitude = Mathf.Max(_magnitude * .6f, shake);
            PlayTone(160f + shake * 14f, .075f);
        }

        public void PlayHarvest() => PlayAction(_harvestClip, .82f, .96f, 1.05f);
        public void PlayRoll() => PlayAction(_rollClip, .7f, .96f, 1.04f);
        public void PlaySmoke(bool bong) => PlayAction(bong ? _bongClip : _jointClip, .76f, .97f, 1.03f);
        public void PlayPress() => PlayAction(_pressClip, .9f, .96f, 1.02f);
        public void PlayDab() => PlayAction(_dabClip, .82f, .98f, 1.02f);
        public void PlayAdrenaline() => PlayAction(_adrenalineClip, .86f, .99f, 1.01f);

        private void PlayAction(AudioClip clip, float volume, float pitchMin, float pitchMax)
        {
            if (clip == null) return;
            _sfxSource.pitch = Random.Range(pitchMin, pitchMax);
            _sfxSource.PlayOneShot(clip, SfxVolume * volume);
        }

        public void LeafBurst(Vector3 position, int count)
        {
            _leafSystem.transform.position = position;
            int amount = Mathf.Clamp(count, 1, 36);
            for (int i = 0; i < amount; i++)
            {
                ParticleSystem.EmitParams emit = new()
                {
                    applyShapeToPosition = true,
                    startLifetime = Random.Range(.72f, 1.02f),
                    startSize = Random.Range(.17f, .27f),
                    startColor = i % 7 == 0 ? Palette.Gold : Color.Lerp(Palette.LeafLight, Palette.Cream, Random.Range(0f, .18f))
                };
                _leafSystem.Emit(emit, 1);
            }
        }

        public void Smoke(Vector3 position, int power, bool golden = false)
        {
            _smokeSystem.transform.SetPositionAndRotation(position, GameManager.Instance.Player.View.rotation);
            int count = Mathf.Min(30, 8 + power * 2);
            for (int i = 0; i < count; i++)
            {
                Color color = golden ? Color.Lerp(Palette.Gold, Palette.Cream, Random.value * .42f) : Color.Lerp(Palette.Smoke, Palette.Cream, Random.value * .5f);
                color.a = Random.Range(.28f, .48f);
                ParticleSystem.EmitParams emit = new()
                {
                    position = position + Random.insideUnitSphere * .12f,
                    velocity = GameManager.Instance.Player.View.forward * Random.Range(.45f, 1.05f) + Vector3.up * Random.Range(.18f, .5f) + Random.insideUnitSphere * .16f,
                    startLifetime = Random.Range(1.1f, 2.1f),
                    startSize = Random.Range(.24f, .42f) + power * .012f,
                    startColor = color
                };
                _smokeSystem.Emit(emit, 1);
            }
            int coreCount = Mathf.Min(24, 5 + power);
            Vector3 forward = GameManager.Instance.Player.View.forward;
            Vector3 right = GameManager.Instance.Player.View.right;
            Vector3 up = GameManager.Instance.Player.View.up;
            for (int i = 0; i < coreCount; i++)
            {
                Color coreColor = golden ? Color.Lerp(Palette.Orange, Palette.Gold, Random.Range(.2f, .62f)) : Color.Lerp(Palette.Smoke, Palette.Sky, Random.Range(.08f, .24f));
                coreColor.a = Random.Range(.58f, .78f);
                ParticleSystem.EmitParams core = new()
                {
                    position = position + Random.insideUnitSphere * .09f,
                    velocity = forward * Random.Range(.22f, .52f) + Vector3.up * Random.Range(.08f, .28f) + Random.insideUnitSphere * .08f,
                    startLifetime = Random.Range(1.25f, 1.85f),
                    startSize = Random.Range(.15f, .26f),
                    startColor = coreColor
                };
                _smokeCoreSystem.Emit(core, 1);
            }
            if (power >= 5)
            {
                int ringCount = Mathf.Clamp(7 + power / 3, 8, 14);
                for (int i = 0; i < ringCount; i++)
                {
                    float angle = i / (float)ringCount * Mathf.PI * 2f;
                    Vector3 radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    Color ringColor = Palette.WithAlpha(golden ? Color.Lerp(Palette.Gold, Palette.Cream, .28f) : Color.Lerp(Palette.Smoke, Palette.Cream, .28f), .66f);
                    ParticleSystem.EmitParams ring = new()
                    {
                        position = position + radial * .07f,
                        velocity = forward * .34f + radial * .22f + Vector3.up * .08f,
                        startLifetime = Random.Range(1.15f, 1.5f),
                        startSize = Random.Range(.12f, .17f),
                        startColor = ringColor
                    };
                    _smokeCoreSystem.Emit(ring, 1);
                }
            }
            PlayTone(105f, .12f);
        }

        private enum ActionSound { Harvest, Roll, Joint, Bong, Press, Dab, Adrenaline }

        private static AudioClip CreateActionClip(string label, ActionSound sound)
        {
            const int rate = 44100;
            float duration = sound switch
            {
                ActionSound.Harvest => .22f,
                ActionSound.Roll => .42f,
                ActionSound.Joint => .58f,
                ActionSound.Bong => .68f,
                ActionSound.Press => .34f,
                ActionSound.Dab => .72f,
                _ => .6f
            };
            int samples = Mathf.CeilToInt(rate * duration);
            AudioClip clip = AudioClip.Create(label, samples, 1, rate, false);
            float[] data = new float[samples];
            var random = new System.Random(900 + (int)sound * 73);
            float filteredNoise = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float u = t / duration;
                float noise = (float)random.NextDouble() * 2f - 1f;
                filteredNoise = Mathf.Lerp(filteredNoise, noise, .18f);
                float value;
                switch (sound)
                {
                    case ActionSound.Harvest:
                        float snip = Mathf.Exp(-t * 72f) * Mathf.Sin(2f * Mathf.PI * (1850f - t * 3200f) * t);
                        float rustle = filteredNoise * Mathf.Sin(Mathf.Clamp01((t - .025f) / .035f) * Mathf.PI * .5f) * Mathf.Pow(1f - u, 2.2f);
                        value = snip * .36f + rustle * .19f;
                        break;
                    case ActionSound.Roll:
                        float strokes = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI * 6f)), 3f);
                        value = filteredNoise * strokes * Mathf.Sin(Mathf.PI * u) * .26f + Mathf.Sin(2f * Mathf.PI * 230f * t) * Mathf.Exp(-t * 10f) * .04f;
                        break;
                    case ActionSound.Joint:
                        float breath = Mathf.Sin(Mathf.PI * u);
                        value = (filteredNoise * .18f + noise * .035f) * breath * (1f - .22f * u);
                        break;
                    case ActionSound.Bong:
                        float bubbleGate = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 14f));
                        float glass = Mathf.Sin(2f * Mathf.PI * 310f * t) * Mathf.Exp(-t * 7f);
                        value = filteredNoise * bubbleGate * Mathf.Sin(Mathf.PI * u) * .22f + glass * .075f;
                        break;
                    case ActionSound.Press:
                        float thump = Mathf.Sin(2f * Mathf.PI * (105f - t * 90f) * t) * Mathf.Exp(-t * 18f);
                        float clack = Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-t * 48f);
                        value = thump * .42f + clack * .17f + filteredNoise * Mathf.Exp(-t * 34f) * .08f;
                        break;
                    case ActionSound.Dab:
                        float sizzle = (noise * .12f + filteredNoise * .19f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.35f));
                        float whoosh = Mathf.Sin(2f * Mathf.PI * (82f + u * 44f) * t) * Mathf.Sin(Mathf.PI * u) * .12f;
                        value = sizzle + whoosh;
                        break;
                    default:
                        float rise = Mathf.Sin(2f * Mathf.PI * (150f + u * 430f) * t);
                        float pulse = .55f + .45f * Mathf.Sin(u * Mathf.PI * 5f) * Mathf.Sin(u * Mathf.PI * 5f);
                        value = rise * Mathf.Sin(Mathf.PI * u) * pulse * .25f + filteredNoise * Mathf.Sin(Mathf.PI * u) * .06f;
                        break;
                }
                data[i] = Mathf.Clamp(value, -.9f, .9f);
            }
            clip.SetData(data, 0);
            return clip;
        }

        private ParticleSystem CreateParticlePool(string label, bool smoke, bool smokeCore = false)
        {
            GameObject go = new(label); go.transform.SetParent(transform);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = smokeCore ? 180 : smoke ? 260 : 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = smoke ? 1.6f : .68f;
            main.startSpeed = smoke ? 0f : 3.4f;
            main.gravityModifier = smoke ? -.025f : .6f;
            ParticleSystem.EmissionModule emission = system.emission; emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape; shape.enabled = !smoke; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .18f;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime; color.enabled = true;
            Gradient gradient = new();
            gradient.SetKeys(
                new[] { new GradientColorKey(smokeCore ? Color.Lerp(Palette.Smoke, Palette.Sky, .18f) : smoke ? Palette.Smoke : Palette.LeafLight, 0f), new GradientColorKey(smoke ? Palette.Cream : Palette.Leaf, 1f) },
                new[] { new GradientAlphaKey(smokeCore ? .88f : smoke ? .65f : 1f, 0f), new GradientAlphaKey(smokeCore ? .42f : smoke ? .28f : .8f, .55f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, smokeCore ? .52f : smoke ? .35f : 1f, 1f, smokeCore ? 1.35f : smoke ? 1.8f : 0f));
            ParticleSystem.RotationOverLifetimeModule rotation = system.rotationOverLifetime; rotation.enabled = true; rotation.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);
            ParticleSystem.NoiseModule noise = system.noise; noise.enabled = smoke; noise.quality = ParticleSystemNoiseQuality.High; noise.strength = smokeCore ? .48f : .32f; noise.frequency = smokeCore ? .58f : .42f; noise.scrollSpeed = .18f;
            ParticleSystem.TrailModule trails = system.trails; trails.enabled = smokeCore; trails.mode = ParticleSystemTrailMode.PerParticle; trails.ratio = .72f; trails.lifetime = .28f; trails.inheritParticleColor = true;
            trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .72f, 1f, 0f));
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = CreateTransparentParticleMaterial(smokeCore ? Color.Lerp(Palette.Smoke, Palette.Sky, .12f) : smoke ? Palette.WhiteModulator : Palette.LeafLight, smoke ? ProceduralArt.SoftParticleTexture : ProceduralArt.LeafParticleTexture);
            if (smokeCore) renderer.trailMaterial = CreateTransparentParticleMaterial(Color.Lerp(Palette.Smoke, Palette.Cream, .18f), ProceduralArt.SoftParticleTexture);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        private Material CreateTransparentParticleMaterial(Color tint, Texture2D texture)
        {
            Shader shader = Resources.Load<Shader>("PaletteParticles");
            Material material = new(shader) { name = "Transparent Palette Particle", mainTexture = texture, color = tint };
            if (material.HasProperty("_Mode")) material.SetFloat("_Mode", 2f);
            if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON"); material.EnableKeyword("_ALPHABLEND_ON"); material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            return material;
        }

        private void PlayTone(float frequency, float duration)
        {
            int key = Mathf.RoundToInt(frequency / 10f) * 10;
            if (!_tones.TryGetValue(key, out AudioClip clip))
            {
                clip = CreateTone(key, duration);
                _tones[key] = clip;
            }
            _sfxSource.pitch = Random.Range(.94f, 1.06f);
            _sfxSource.PlayOneShot(clip, SfxVolume);
        }

        private AudioClip CreateTone(float frequency, float duration)
        {
            const int rate = 44100;
            int samples = Mathf.CeilToInt(rate * duration);
            AudioClip clip = AudioClip.Create("Satisfying Farm Pop", samples, 1, rate, false);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float envelope = Mathf.Sin(Mathf.Clamp01(t / .005f) * Mathf.PI * .5f) * Mathf.Clamp01((duration - t) / .012f) * Mathf.Pow(1f - i / (float)samples, 1.6f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * frequency * t) + Mathf.Sin(2f * Mathf.PI * frequency * 1.5f * t) * .22f) * envelope * .14f;
            }
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateAmbientClip()
        {
            const int rate = 22050, seconds = 6;
            int samples = rate * seconds;
            AudioClip clip = AudioClip.Create("Warm Farm Ambience", samples, 1, rate, false);
            float[] data = new float[samples];
            float brown = 0f;
            var random = new System.Random(420);
            for (int i = 0; i < samples; i++)
            {
                brown = Mathf.Clamp(brown + ((float)random.NextDouble() * 2f - 1f) * .018f, -.4f, .4f) * .995f;
                float breeze = Mathf.Sin(2f * Mathf.PI * .11f * i / rate) * .018f;
                data[i] = brown * .08f + breeze;
            }
            clip.SetData(data, 0);
            return clip;
        }
    }
}
