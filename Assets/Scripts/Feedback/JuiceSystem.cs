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
        private const string EffectsKey = "Audio.Effects", FarmKey = "Audio.Farm";
        public static float SavedEffectsVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey,.8f));
        public static float SavedAmbientVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(FarmKey,.28f));
        public float SongPosition => _music && _music.clip ? _music.time / _music.clip.length : 0f;
        private const string MusicKey = "Audio.Porchlight";
        public static float SavedMusicVolume => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, .34f));
        private AudioSource _music, _strings, _duet;
        float expression;
        AudioSource MusicLayer(string asset,double downbeat)
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=true;
            source.spatialBlend=0;
            source.priority=48;
            source.volume=0;
            source.clip=Resources.Load<AudioClip>("Audio/"+asset);
            if(source.clip)source.PlayScheduled(downbeat);
            else Debug.LogError("Missing score layer "+asset);
            return source;
        }
        private float _musicVolume, _musicFade;

        private float _trauma, _magnitude;
        private Mesh _clipping;
        private ParticleSystem _leafSystem, _smokeSystem, _smokeCoreSystem;
        private AudioSource _sfxSource, _ambientSource;
        private AudioClip _harvestClip, _rollClip, _jointClip, _bongClip, _pressClip, _dabClip, _adrenalineClip;
        private readonly Dictionary<int, AudioClip> _tones = new();

        AudioClip crateFull,caseFull;
        float crateReady,caseReady;

        // A weighted wicker knock and a two-note brass latch. Bake once,
        // leaving a little room for the snip or paper sound to come through.
        static AudioClip StorageClip(bool joints)
        {
            const int rate=44100;
            float[] samples=new float[rate/2];
            var random=new System.Random(joints?739:721);
            void Strike(float start,float pitch,float decay,float gain)
            {
                int offset=(int)(start*rate);
                float last=0;
                for(int i=offset;i<samples.Length;i++)
                {
                    float t=(i-offset)/(float)rate;
                    float phase=2*Mathf.PI*pitch*t;
                    last=.68f*last+.32f*((float)random.NextDouble()*2-1);
                    float body=Mathf.Sin(phase)+.38f*Mathf.Sin(phase*2.04f)
                        +.22f*Mathf.Sin(phase*3.13f);
                    float attack=Mathf.Min(1,t*330);
                    samples[i]+=gain*attack*(body*Mathf.Exp(-decay*t)
                        +last*1.3f*Mathf.Exp(-75*t));
                }
            }
            if(joints)
            {
                Strike(.05f,659,30,.34f);
                Strike(.158f,988,22,.31f);
            }
            else
            {
                Strike(.04f,165,18,.46f);
                Strike(.068f,247,29,.18f);
                Strike(.11f,116,26,.17f);
            }
            var clip=AudioClip.Create(joints?"Case latch":"Basket knock",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        internal void StorageFull(bool joints)
        {
            float now=Time.unscaledTime;
            if(now<(joints?caseReady:crateReady))return;
            if(joints)caseReady=now+.75f;
            else crateReady=now+.75f;
            _sfxSource.PlayOneShot(joints?caseFull:crateFull,joints?.76f:.85f);
        }

        private void Awake()
        {
            Instance = this;
            _leafSystem = CreateParticlePool("Pooled Leaf Burst", false);
            _smokeSystem = CreateParticlePool("Pooled Soft Smoke", true);
            _smokeCoreSystem = CreateParticlePool("Pooled Smoke Vortices", true, true);
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false; _sfxSource.spatialBlend = 0f;
            SfxVolume=SavedEffectsVolume;
            AmbientVolume=SavedAmbientVolume;
            _sfxSource.volume=SfxVolume;
            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.playOnAwake = false; _ambientSource.loop = true; _ambientSource.spatialBlend = 0f;
            _ambientSource.clip = CreateAmbientClip(); _ambientSource.volume = AmbientVolume; _ambientSource.Play();
            _musicVolume=SavedMusicVolume;
            double downbeat=AudioSettings.dspTime+.35;
            _music=MusicLayer("Porchlight",downbeat);
            _strings=MusicLayer("PorchlightStrings",downbeat);
            _duet=MusicLayer("PorchlightDuet",downbeat);
            crateFull=StorageClip(false);caseFull=StorageClip(true);
            _harvestClip = CreateActionClip("Leaf Snip", ActionSound.Harvest);
            _rollClip = CreateActionClip("Paper Roll", ActionSound.Roll);
            _jointClip = CreateActionClip("Joint Draw", ActionSound.Joint);
            _bongClip = CreateActionClip("Glass Bubble", ActionSound.Bong);
            _pressClip = CreateActionClip("Press Impact", ActionSound.Press);
            _dabClip = CreateActionClip("Dab Sizzle", ActionSound.Dab);
            _adrenalineClip = CreateActionClip("Adrenaline Rise", ActionSound.Adrenaline);
        }

        private void OnDestroy()
        {
            foreach (var system in new[] { _leafSystem, _smokeSystem, _smokeCoreSystem })
                if (system) Destroy(system.GetComponent<ParticleSystemRenderer>().sharedMaterial);
            Destroy(crateFull);Destroy(caseFull);
            if (_clipping) Destroy(_clipping);
            if (Instance==this) Instance=null;
        }

        private void Update()
        {
            // Keep playing through the pause menu so the slider can be auditioned.
            bool raid = GameManager.Instance.RaidActive;
            _musicFade = Mathf.MoveTowards(_musicFade,raid ? 0 : 1,Time.unscaledDeltaTime * (raid ? .92f : .56f));
            float target=GameManager.AuroraStrength(GameManager.Instance.Data.personalSmoked);
            expression=Mathf.MoveTowards(expression,target,Time.unscaledDeltaTime*.12f);
            float strings=.71f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.79f,expression));
            float duet=.77f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,1f,expression));
            // Balance by the relative mean square of the three synchronized performances.
            float level=.55f*_musicVolume*_musicFade/Mathf.Sqrt(1+.35f*strings*strings+.23f*duet*duet);
            _music.volume=level;
            _strings.volume=level*strings;
            _duet.volume=level*duet;
            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 2.8f);
            FlashAlpha = Mathf.Max(0f, FlashAlpha - Time.unscaledDeltaTime * 2.4f);
            float shake = _trauma * _trauma * _magnitude * .008f;
            ShakeOffset = new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
        }

        public void SetMusicVolume(float value)
        {
            _musicVolume = Mathf.Clamp01(value);
            SaveLevel(MusicKey,_musicVolume);
        }

        private static void SaveLevel(string key,float level)
        {
#if UNITY_EDITOR
            if (SaveSystem.PreviewOnly) return;
#endif
            PlayerPrefs.SetFloat(key,level);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            _sfxSource.volume = SfxVolume;
            SaveLevel(EffectsKey,SfxVolume);
        }

        public void SetAmbientVolume(float value)
        {
            AmbientVolume = Mathf.Clamp01(value);
            _ambientSource.volume = AmbientVolume;
            SaveLevel(FarmKey,AmbientVolume);
        }

        public void Punch(float flash, float shake, Color color)
        {
            FlashAlpha = Mathf.Max(FlashAlpha, flash);
            FlashColor = color;
            _trauma = Mathf.Max(_trauma, .72f);
            _magnitude = Mathf.Max(_magnitude * .6f, shake);
            PlayTone(160f + shake * 14f, .075f);
        }

        public void PlayHarvest(bool saw=false) => PlayAction(_harvestClip,saw?.29f:.82f,saw?.79f:.96f,saw?.86f:1.05f);
        public void PlayRoll() => PlayAction(_rollClip, .7f, .96f, 1.04f);
        public void PlaySmoke(bool bong) => PlayAction(bong ? _bongClip : _jointClip, .76f, .97f, 1.03f);
        public void PlayPress() => PlayAction(_pressClip, .9f, .96f, 1.02f);
        public void PlayDab() => PlayAction(_dabClip, .82f, .98f, 1.02f);
        public void PlayAdrenaline() => PlayAction(_adrenalineClip, .86f, .99f, 1.01f);

        private void PlayAction(AudioClip clip, float volume, float pitchMin, float pitchMax)
        {
            if (clip == null) return;
            _sfxSource.pitch = Random.Range(pitchMin, pitchMax);
            _sfxSource.PlayOneShot(clip, volume);
        }

        public void LeafBurst(Vector3 position, int count, bool golden=false)
        {
            _leafSystem.transform.position = position;
            int amount = Mathf.Clamp(count, 1, 36);
            for (int i = 0; i < amount; i++)
            {
                ParticleSystem.EmitParams emit = new()
                {
                    position = position + Random.insideUnitSphere*.16f + Vector3.up*Random.Range(.02f,.44f),
                    velocity = new Vector3(Random.Range(-2.1f,2.1f),Random.Range(.6f,2.9f),Random.Range(-1.5f,1.5f)),
                    rotation3D = new Vector3(Random.Range(0,360), Random.Range(0,360), Random.Range(0,360)),
                    startLifetime = Random.Range(.44f,.76f),
                    startSize = Random.Range(.082f,.183f),
                    startColor = golden ? new Color(1,.61f,.027f) :
                        Color.Lerp(new Color(.12f,.41f,.092f),new Color(.79f,.86f,.19f),Random.value)
                };
                _leafSystem.Emit(emit, 1);
            }
        }

        // One emission when the draw breaks. Particles continue in world space
        // so walking and turning leave a plume behind instead of dragging it.
        public void Exhale(Transform view, int power, bool golden, bool glass, bool rig)
        {
            Vector3 forward=view.forward, right=view.right, up=view.up;
            Vector3 origin=view.position+forward*.59f-right*.093f-up*.063f;
            float strength=Mathf.Clamp01(power/16f);
            Color cool=golden ? new Color(1,.57f,.1f) : rig ? new Color(.72f,.72f,.94f) : new Color(.69f,.81f,.88f);
            Color lit=golden ? new Color(1,.94f,.49f) : new Color(1,.95f,.88f);
            int count=7+Mathf.RoundToInt(strength*5);
            for(int i=0;i<count;i++)
            {
                float t=(i+.5f)/count;
                float angle=i*2.39996f;
                Vector3 drift=right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
                Color tint=Color.Lerp(cool,lit,Random.Range(.1f,.92f));
                tint.a=golden?.29f:glass?.19f:.255f;
                _smokeSystem.Emit(new ParticleSystem.EmitParams
                {
                    position=origin+forward*(.145f*t)+drift*.024f,
                    velocity=forward*(.48f+t*.78f)+Vector3.up*(.21f+.17f*t)
                        -right*(.16f+t*.34f)+drift*(.11f+t*.31f),
                    startLifetime=Random.Range(.78f,1.34f)+.17f*strength,
                    startSize=Random.Range(.185f,.26f)+t*.091f+strength*.066f,
                    rotation=Random.Range(-180f,180f),startColor=tint
                },1);
            }
            if(glass || golden)
            {
                int rings=golden?3:rig?2:1;
                for(int i=0;i<rings;i++)
                {
                    Color tint=Color.Lerp(lit,cool,.23f*i);
                    tint.a=.88f-.085f*i;
                    _smokeCoreSystem.Emit(new ParticleSystem.EmitParams
                    {
                        position=origin+forward*(.045f+.065f*i)-right*(.044f+.035f*i)+up*.084f,
                        velocity=forward*(1.05f+.23f*i)-right*(.71f+.64f*i)+Vector3.up*(.75f+.42f*i),
                        rotation=i*85+Random.Range(-25f,25f),
                        startLifetime=1.31f-.13f*i,startSize=.48f-.055f*i,startColor=tint
                    },1);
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
            main.loop = false; main.playOnAwake = false; main.maxParticles = smokeCore ? 24 : 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = smoke ? 1.6f : .68f;
            main.startSpeed = smoke ? 0f : 3.4f;
            main.gravityModifier = smoke ? -.025f : .6f;
            ParticleSystem.EmissionModule emission = system.emission; emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape; shape.enabled = false; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .18f;
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime; color.enabled = true;
            Gradient gradient = new();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white,0), new GradientColorKey(smoke ? Palette.Cream : Color.white,1) },
                smoke ? new[] { new GradientAlphaKey(0,0),new GradientAlphaKey(1,.081f),new GradientAlphaKey(.52f,.43f),new GradientAlphaKey(0,1) }
                      : new[] { new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.55f),new GradientAlphaKey(0,1) });
            color.color=gradient;
            var size=system.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,smoke ?
                new AnimationCurve(new Keyframe(0,.27f),new Keyframe(.23f,smokeCore?.89f:1.12f,1.9f,1.9f),new Keyframe(1,smokeCore?1.72f:2.4f)) :
                AnimationCurve.EaseInOut(.39f,1,1,0));
            var rotation=system.rotationOverLifetime;
            rotation.enabled=true;
            float spin=smokeCore?.44f:smoke?1.15f:2.2f;
            rotation.z=new ParticleSystem.MinMaxCurve(-spin,spin);
            var noise=system.noise;
            noise.enabled=smoke;
            noise.quality=ParticleSystemNoiseQuality.Medium;
            noise.strength=smokeCore?.031f:.105f;
            noise.frequency=.94f;
            noise.scrollSpeed=.21f;
            var renderer=system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            if(smoke)
            {
                // Pack age after the billboard UV for breakup independent of frame rate.
                renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{
                    ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,
                    ParticleSystemVertexStream.UV,ParticleSystemVertexStream.AgePercent
                });
                var mat=new Material(Resources.Load<Shader>("SunsetVapour"));
                mat.SetFloat("_Shape",smokeCore?1:0);
                renderer.sharedMaterial=mat;
            }
            else
            {
                main.startRotation3D=true;
                main.gravityModifier=.85f;
                rotation.separateAxes=true;
                rotation.x=new ParticleSystem.MinMaxCurve(-9f,9f);
                rotation.y=new ParticleSystem.MinMaxCurve(-7f,7f);
                renderer.renderMode=ParticleSystemRenderMode.Mesh;
                renderer.alignment=ParticleSystemRenderSpace.World;
                renderer.mesh=_clipping=ProceduralArt.MakeClipping();
                renderer.sharedMaterial=new Material(Resources.Load<Shader>("HarvestLeaf")){
                    mainTexture=ProceduralArt.LoadTexture("Textures/Generated/leaf_surface/leaf_surface_basecolor")
                };
            }
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        public void WheelClick()
        {
            if(!_tones.TryGetValue(1570,out var click))
                _tones[1570]=click=CreateTone(1570,.027f);
            _sfxSource.pitch=Random.Range(.85f,1.04f);
            _sfxSource.PlayOneShot(click,.21f);
        }
        public void RobotChirp(int id)=>StartCoroutine(Chirp(id));
        System.Collections.IEnumerator Chirp(int id)
        {
            PlayTone(610+id*50,.081f);
            yield return new WaitForSeconds(.11f);
            PlayTone(920+id*60,.12f);
        }
        public void Doorbell()=>StartCoroutine(CoffeeChime());
        System.Collections.IEnumerator CoffeeChime()
        {
            PlayTone(784,.32f);
            yield return new WaitForSecondsRealtime(.23f);
            PlayTone(622,.52f);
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
            _sfxSource.PlayOneShot(clip);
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
