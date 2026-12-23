using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class EngineSmoke : MonoBehaviour
    {
        ParticleSystem fumes;
        Material smoke;
        bool diesel;

        internal static EngineSmoke Fit(Transform parent,Vector3 point,Vector3 direction,bool tractor)
        {
            var outlet=new GameObject(tractor?"Diesel stack":"Pickup exhaust");
            outlet.transform.SetParent(parent,false);
            outlet.transform.localPosition=point;
            outlet.transform.localRotation=Quaternion.LookRotation(direction);
            var effect=outlet.AddComponent<EngineSmoke>();
            effect.Build(tractor);
            return effect;
        }

        void Build(bool tractor)
        {
            diesel=tractor;
            fumes=gameObject.AddComponent<ParticleSystem>();
            fumes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=fumes.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.94f,1.67f);
            main.startSize=new ParticleSystem.MinMaxCurve(.11f,tractor?.23f:.165f);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.84f,1.52f);
            main.gravityModifier=-.073f;
            main.maxParticles=96;
            var nozzle=fumes.shape;
            nozzle.shapeType=ParticleSystemShapeType.Cone;
            nozzle.radius=.026f;nozzle.angle=11;
            var turbulence=fumes.noise;
            turbulence.enabled=true;turbulence.strength=.19f;turbulence.frequency=.72f;turbulence.scrollSpeed=.34f;
            var grow=fumes.sizeOverLifetime;
            grow.enabled=true;
            grow.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.58f),new Keyframe(.33f,2.6f),new Keyframe(1,5.8f)));
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(new Color(.19f,.17f,.21f),0),
                new GradientColorKey(new Color(.64f,.585f,.566f),.41f),new GradientColorKey(Palette.Cream,1)},
                new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(.55f,.32f),new GradientAlphaKey(0,1)});
            var tint=fumes.colorOverLifetime;tint.enabled=true;tint.color=gradient;
            smoke=new Material(Resources.Load<Shader>("PaletteParticles")){mainTexture=ProceduralArt.SoftParticleTexture,color=Color.white};
            fumes.GetComponent<ParticleSystemRenderer>().sharedMaterial=smoke;
            SetLoad(false,0);
            fumes.Play();
        }

        public void SetLoad(bool running,float speed)
        {
            var emission=fumes.emission;
            emission.rateOverTime=running?(diesel?15:9)+Mathf.Min(32,Mathf.Abs(speed)*2.5f)+3*Mathf.Sin(Time.time*19):0;
        }

        void OnDestroy(){if(smoke)Destroy(smoke);}
    }
}
