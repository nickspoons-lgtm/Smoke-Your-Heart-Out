using System.Collections;
using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public static partial class RaidSequence
    {
        sealed class Actor
        {
            public Transform root,gun,flash;
            public Farmhand rig;
            public Light spill;
            public float fired=-10;
            public Vector3 chest=>root.position+Vector3.up*1.26f;
            public Actor(Transform parent,Vector3 at,int id,Material steel,Material wood,Material flare)
            {
                root=Farmhand.Create(parent,id!=2,id>0,id>0,player:id==0);
                root.name=id==0?"Farmer at the gate":"County deputy "+id;
                root.position=at;
                root.gameObject.SetActive(true);
                rig=root.GetComponent<Farmhand>();
                if(id==0)rig.Style(GameManager.Instance.Data.outfit);
                gun=new GameObject("Sidearm").transform;
                gun.SetParent(rig.Grip,false);
                RoundedPart(gun,"Grip",new(0,.008f,.006f),new(.055f,.151f,.079f),wood).localRotation=Quaternion.Euler(16,0,0);
                RoundedPart(gun,"Slide",new(0,.096f,.077f),new(.059f,.066f,.263f),steel);
                RoundedPart(gun,"Sight",new(0,.133f,.179f),new(.016f,.019f,.033f),steel);
                PrimitivePart(gun,PrimitiveType.Cylinder,"Barrel",new(0,.095f,.207f),new(.042f,.022f,.042f),steel).localRotation=Quaternion.Euler(90,0,0);
                flash=PrimitivePart(gun,PrimitiveType.Sphere,"Muzzle spark",new(0,.094f,.30f),new(.107f,.099f,.22f),flare);
                spill=flash.gameObject.AddComponent<Light>();
                spill.color=new(1,.49f,.15f);spill.range=3.1f;
                flash.gameObject.SetActive(false);
            }
            public void Pose(float t,float lift,float hands,float speaking)
            {
                float age=t-fired;
                rig.Aim(lift,Mathf.Clamp01(1-age/.18f),hands,speaking);
                flash.gameObject.SetActive(age<.078f);
                spill.intensity=4.1f*Mathf.Clamp01(1-age/.078f);
            }
        }

        static AudioClip Report()
        {
            const int hz=24000;
            var clip=AudioClip.Create("Field report",hz/2,1,hz,false);
            var samples=new float[hz/2];
            var random=new System.Random(147);
            float low=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)hz;
                float noise=(float)random.NextDouble()*2-1;
                low=Mathf.Lerp(low,noise,.26f);
                samples[i]=Mathf.Min(1,t*1500)*(.36f*noise*Mathf.Exp(-91*t)+.71f*low*Mathf.Exp(-15*t)
                    +.31f*Mathf.Sin(430*t+6*(1-Mathf.Exp(-115*t)))*Mathf.Exp(-22*t));
                if(i>3456)samples[i]+=.14f*samples[i-3456];
            }
            clip.SetData(samples,0);
            return clip;
        }

        static IEnumerator Shootout(FarmWorld world,GameManager game,Camera cam,PatrolVehicle lead,PatrolVehicle backup,ParticleSystem dust)
        {
            var stage=new GameObject("Last joint standoff").transform;
            stage.SetParent(world.transform,false);
            var steel=FarmWorld.Mat(new Color(.093f,.12f,.16f),.7f);
            var grip=FarmWorld.Mat(new Color(.33f,.13f,.052f));
            var fire=Emissive(new Color(1.6f,.78f,.16f));
            var farmer=new Actor(stage,new(-1,0,-4.9f),0,steel,grip,fire);
            var near=new Actor(stage,new(4.7f,0,-3.72f),1,steel,grip,fire);
            var far=new Actor(stage,new(6.87f,0,-7.42f),2,steel,grip,fire);
            var cast=new[]{farmer,near,far};
            var paper=FarmWorld.Mat(new Color(.96f,.92f,.76f));
            var joint=PrimitivePart(farmer.root.Find("Head"),PrimitiveType.Cylinder,"Last joint",new(.041f,-.129f,.252f),new(.019f,.076f,.019f),paper);
            joint.localRotation=Quaternion.Euler(103,17,0);
            PrimitivePart(joint,PrimitiveType.Sphere,"Ember",new(0,1,0),new(1.03f,.23f,1.03f),fire);
            var fx=stage.gameObject.AddComponent<AudioSource>();
            fx.playOnAwake=false;fx.spatialBlend=0;
            var sound=Report();
            var fill=new GameObject("Field light").AddComponent<Light>();
            fill.transform.SetParent(stage,false);
            fill.color=new(1,.72f,.46f);fill.range=8;fill.intensity=1.55f;
            stage.position=Vector3.zero;
            fill.transform.position=new(3.6f,3,-6.4f);
            var key=new GameObject("Headlamp bounce").AddComponent<Light>();
            key.transform.SetParent(stage,false);key.transform.position=new(1.2f,2.5f,-4.8f);
            key.color=new(1,.76f,.54f);key.range=9;key.intensity=2.1f;
            // The last return shot lands after the camera cuts back to the farmer.
            (float at,int who)[] shots={(3.93f,0),(4.27f,0),(4.63f,0),(5.06f,1),(5.43f,2),(5.89f,0),
                (6.21f,0),(6.64f,1),(7.08f,0),(7.45f,0),(7.86f,0),(8.23f,2),(8.56f,1)};
            int index=0;
            float t=0,shake=0;
            bool spoke=false,hit=false,landed=false;
            const float impact=8.65f;
            var start=farmer.root.position;
            var facing=Quaternion.LookRotation(near.root.position-start);
            var shade=new Material(Resources.Load<Shader>("PaletteParticles")){
                mainTexture=ProceduralArt.SoftParticleTexture,color=new Color(.061f,.032f,.04f,.83f),renderQueue=2987};
            var shadow=PrimitivePart(stage,PrimitiveType.Quad,"Landing shadow",start+Vector3.up*.014f,Vector3.one,shade);
            farmer.rig.OwnShadow(shade);
            shadow.rotation=facing*Quaternion.Euler(90,0,0);
            shadow.localScale=new(1.25f,1.1f,1);
            Vector3 gunStart=default;
            Quaternion gunRotation=default;
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            while(t<13.6f)
            {
                t+=Time.deltaTime;
                if(FarmInput.DownKey(KeyCode.Space))t=13.6f;
                float phase=.5f+.5f*Mathf.Sin(t*10);
                SetSirenLights(lead,phase);SetSirenLights(backup,1-phase);
                near.root.position=new(5.89f-1.19f*Ease(0,.86f),0,-3.72f);
                far.root.position=new(7.72f-.85f*Ease(.21f,1.02f),0,-7.42f);
                if(t<impact)farmer.root.LookAt(near.root);
                near.root.LookAt(farmer.root);far.root.LookAt(farmer.root);
                fx.volume=EffectsLevel;
                if(t>.82f && !spoke)
                {
                    spoke=true;
                    game.HUD.Speak(farmer.root.Find("Head"),"I wont go to jail over my last joint!",3.02f);
                }
                int shot=-1;
                if(t<9 && index<shots.Length && t>=shots[index].at)
                {
                    shot=shots[index++].who;
                    cast[shot].fired=t;
                    fx.pitch=shot==0?1.04f:.88f;
                    fx.PlayOneShot(sound,shot==0?.51f:.42f);
                    shake=1;
                }
                farmer.Pose(t,Ease(2.76f,3.84f),0,t>.82f && t<3.4f?Mathf.Sin(t*21):0);
                near.Pose(t,Ease(3.71f,4.88f)-.44f*Ease(9,10.1f),0,0);
                far.Pose(t,Ease(4.25f,5.21f)-.67f*Ease(9.3f,11),0,0);
                if(shot>=0)
                {
                    var muzzle=cast[shot].flash.position;
                    dust.Emit(new ParticleSystem.EmitParams{position=muzzle,velocity=Vector3.up*.57f,startLifetime=.43f,startSize=.14f,startColor=new Color(.9f,.85f,.78f,.37f)},3);
                    if(index<shots.Length)EmitDust(dust,shot==0?new(3.7f,.1f,-3.93f+index*.091f):new(-1.2f,.07f,-5.94f+.09f*index),3);
                }
                if(t>=impact)
                {
                    float age=t-impact;
                    if(!hit)
                    {
                        hit=true;
                        shake=1.8f;
                        farmer.gun.SetParent(stage,true);
                        gunStart=farmer.gun.position;
                        gunRotation=farmer.gun.rotation;
                        joint.gameObject.SetActive(false);
                        if(age<.4f)
                        {
                            Vector3 contact=farmer.chest+facing*new Vector3(-.12f,0,.19f);
                            for(int k=0;k<13;k++)
                                dust.Emit(new ParticleSystem.EmitParams{position=contact,velocity=Random.insideUnitSphere*1.2f+Vector3.up*.37f,
                                    startLifetime=.23f,startSize=.074f,startColor=new Color(.95f,.81f,.61f,.71f)},1);
                        }
                    }
                    float flinch=1-Ease(impact+.08f,impact+.42f);
                    float buckle=Ease(impact,impact+.39f)*(1-Ease(impact+.42f,impact+.86f));
                    float fall=Ease(impact+.13f,impact+.92f);
                    float rest=Ease(impact+.54f,impact+.96f);
                    float bounce=.045f*Mathf.Sin(Mathf.PI*Ease(impact+.92f,impact+1.12f));
                    farmer.root.rotation=facing*Quaternion.Euler(-13*flinch-85*fall,0,0);
                    farmer.root.position=start+facing*new Vector3(.08f*fall,.15f*fall+bounce,-.32f*fall);
                    shadow.position=start+Vector3.up*.014f-facing*Vector3.forward*(1.29f*fall);
                    shadow.localScale=new(1.24f,1.1f+2.22f*fall,1);
                    farmer.rig.Knockdown(flinch,buckle,fall,rest);
                    float flight=Mathf.Min(age,.68f);
                    Vector3 drop=gunStart+new Vector3(.42f*flight,.48f*flight-4.905f*flight*flight,1.28f*flight);
                    drop.y=Mathf.Max(.04f,drop.y);
                    farmer.gun.SetPositionAndRotation(drop,Quaternion.Slerp(gunRotation,Quaternion.Euler(0,47,90),flight/.61f));
                    if(!landed && age>=.92f)
                    {
                        landed=true;
                        if(age<1.3f)EmitDust(dust,start-facing*Vector3.forward*1.46f,7);
                        if(age<1.6f)game.HUD.Speak(near.root.Find("Head"),"Game over, Cheefa.",2.35f);
                    }
                }
                Vector3 eye,aim;
                float fov=43;
                if(t<.82f){eye=new(2,1.35f,-1.24f);aim=near.chest;}
                else if(t<3.87f){eye=farmer.chest+new Vector3(2.12f-.28f*Ease(.82f,3.87f),.2f,.92f);aim=farmer.chest+Vector3.up*.31f;}
                else if(t<4.92f || t>=6.95f && t<8.12f){eye=new(-2.38f,1.69f,-4.14f);aim=near.chest-Vector3.forward*.97f;fov=50;}
                else if(t<5.77f || t>=8.12f && t<8.59f){eye=new(2.09f,1.22f,-5.21f);aim=near.chest-Vector3.forward*.55f;fov=46;}
                else if(t<6.95f){eye=new(1.29f,1.08f,-3.47f);aim=farmer.chest;}
                else if(t<9.97f){
                    float follow=Ease(8.66f,9.64f);
                    eye=new(.35f-follow,1.57f-.46f*follow,-2.43f);
                    aim=start+new Vector3(-1.24f*follow,1.19f-.94f*follow,-.22f*follow);
                    fov=44+8*follow;
                }
                else if(t<11.87f){eye=new(2.14f,1.56f,-2.29f);aim=near.chest+Vector3.up*.32f;}
                else{eye=new(1.5f,1.58f+Ease(11.87f,13.6f),-10.4f);aim=start+Vector3.up*.42f+Vector3.right*.19f;fov=48;}
                shake=Mathf.MoveTowards(shake,0,Time.deltaTime*6.8f);
                cam.transform.position=eye+Vector3.up*(shake*.029f);
                cam.transform.rotation=Quaternion.LookRotation(aim-eye);
                cam.fieldOfView=fov;
                yield return null;
            }
            Object.Destroy(sound);
        }
    }
}
