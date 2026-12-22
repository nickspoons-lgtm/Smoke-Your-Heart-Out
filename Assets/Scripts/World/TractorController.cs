using UnityEngine;
using UnityEngine.Rendering;

namespace SmokeYourHeartOut
{
    public sealed class TractorController : MonoBehaviour
    {
        private readonly TractorRoute _route=new();
        private readonly float[] _spin=new float[4];
        private float _harvestTimer, _speed, _steer;
        private Transform[] _wheels;

        public static TractorController Create(Transform parent, Material paint)
        {
            GameObject root = new("Production Detailed Farm Tractor");
            root.transform.SetParent(parent,false);
            var tractor = root.AddComponent<TractorController>();
            root.transform.SetPositionAndRotation(tractor._route.Position,Quaternion.Euler(0,tractor._route.Heading,0));
            var visual = new GameObject("Row tractor").transform;
            visual.SetParent(root.transform,false);
            visual.localRotation=Quaternion.Euler(0,180,0);
            tractor._wheels=TractorCoachwork.Fit(visual,paint);
            var exhaust=new GameObject("Stack outlet").transform;
            exhaust.SetParent(visual,false);
            exhaust.localPosition=new(-.47f,2.968f,.612f);
            CreateExhaustPuffs(exhaust);
            return tractor;
        }

        private static void CreateExhaustPuffs(Transform exhaust)
        {
            GameObject puffObject = new("Soft Tractor Exhaust Puffs");
            puffObject.transform.SetParent(exhaust,false);
            ParticleSystem puffs = puffObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = puffs.main;
            main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(.65f, 1.15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.28f, .55f); main.startSize = new ParticleSystem.MinMaxCurve(.12f, .26f);
            main.startColor = new ParticleSystem.MinMaxGradient(Palette.WithAlpha(Palette.Cream, .26f), Palette.WithAlpha(Palette.Metal, .18f));
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 32;
            ParticleSystem.EmissionModule emission = puffs.emission; emission.rateOverTime = 4.2f;
            ParticleSystem.ShapeModule shape = puffs.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 8f; shape.radius = .03f; shape.rotation = new Vector3(-90f, 0, 0);
            ParticleSystem.NoiseModule noise = puffs.noise; noise.enabled = true; noise.strength = .09f; noise.frequency = .55f; noise.scrollSpeed = .25f;
            ParticleSystem.SizeOverLifetimeModule size = puffs.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .62f, 1, 1.45f));
            ParticleSystem.ColorOverLifetimeModule color = puffs.colorOverLifetime; color.enabled = true;
            Gradient fade = new(); fade.SetKeys(new[] { new GradientColorKey(Palette.Cream, 0), new GradientColorKey(Palette.Metal, 1) }, new[] { new GradientAlphaKey(.28f, 0), new GradientAlphaKey(0, 1) }); color.color = fade;
            ParticleSystemRenderer renderer = puffs.GetComponent<ParticleSystemRenderer>(); renderer.renderMode = ParticleSystemRenderMode.Billboard;
            Shader shader = Resources.Load<Shader>("PaletteParticles");
            Material material = new(shader) { name = "Soft Tractor Exhaust Material", mainTexture = ProceduralArt.SoftParticleTexture, color = Palette.WhiteModulator };
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); material.SetInt("_ZWrite", 0); material.EnableKeyword("_ALPHABLEND_ON"); material.renderQueue = 3000;
            renderer.material = material;
        }

        private void Update()
        {
            var game=GameManager.Instance;
            int level=game.Data.tractor;
            if(level<=0 || game.RaidActive || !game.Started || game.Paused) return;

            bool full=game.Data.bud+game.Data.goldenBud>=game.HarvestCapacity;
            float target=full ? 0 : (3+level)*(_route.Turning ? .72f : 1);
            _speed=Mathf.MoveTowards(_speed,target,Time.deltaTime*12);
            Vector3 previous=_route.Position;
            float previousHeading=_route.Heading;
            if (_speed>0) _route.Move(_speed*Time.deltaTime,level);
            transform.SetPositionAndRotation(_route.Position,Quaternion.Euler(0,_route.Heading,0));

            // Inner and outer tires cover different distances as the chassis turns.
            float travel=Vector3.Distance(previous,_route.Position);
            float turn=Mathf.DeltaAngle(previousHeading,_route.Heading)*Mathf.Deg2Rad;
            _steer=Mathf.MoveTowards(_steer,Mathf.Atan(2.255f*_route.Curvature)*Mathf.Rad2Deg,Time.deltaTime*118);
            for(int i=0;i<_wheels.Length;i++)
            {
                var wheel=_wheels[i];
                float run=travel-wheel.localPosition.x*turn;
                bool front=wheel.localPosition.z>0;
                if(front) run/=Mathf.Cos(_steer*Mathf.Deg2Rad);
                _spin[i]=Mathf.Repeat(_spin[i]+run*Mathf.Rad2Deg/wheel.localScale.x,360);
                wheel.localRotation=Quaternion.Euler(0,front?_steer:0,0)*Quaternion.Euler(_spin[i],0,0);
            }
            if (full) return;
            _harvestTimer-=Time.deltaTime;
            if(_harvestTimer>0) return;
            int cut=game.Gather(transform.position,GameManager.TractorRange(level),GameManager.TractorBatch(level),out var first,out int gold);
            if(cut>0)
            {
                game.HUD.ShowHarvest(first,cut,gold>0,true);
                game.Notify();
            }
            _harvestTimer=GameManager.TractorInterval(level);
        }
    }
}
