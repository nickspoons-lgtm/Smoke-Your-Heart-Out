using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // The cap overlaps the receding rim. The small ledges catch light as
    // the wrist turns, while the folded ash is free to peel off the edge.
    internal sealed class EmberCrust
    {
        public readonly Mesh Cap;
        readonly Mesh flake;
        readonly Material dust;
        readonly ParticleSystem flakes;
        int next;

        public EmberCrust(Transform hands)
        {
            const int sides=48;
            Vector2[] profile={new(.456f,-.51f),new(.5f,-.37f),new(.501f,-.12f),
                new(.47f,-.053f),new(.511f,.021f),new(.484f,.24f),new(.436f,.37f),
                new(.367f,.42f),new(.3f,.37f),new(.24f,.48f),new(.159f,.51f),new(.09f,.44f),new(0,.43f)};
            var v=new Vector3[profile.Length*sides];
            var tris=new int[(profile.Length-1)*sides*6];
            int k=0;
            for(int row=0;row<profile.Length;row++)
            for(int i=0;i<sides;i++)
            {
                float a=i*2*PI/sides;
                float r=profile[row].x*(1+.028f*Sin(7*a)+.019f*Sin(13*a+row));
                float relief=.086f*Sin(5*a+row*.31f)+.059f*Cos(13*a)+.05f*Sin(21*a+row*1.8f);
                int j=row*sides+i;
                v[j]=new Vector3(r*Cos(a),profile[row].y+relief*Min(1,r*5),r*Sin(a));
                if(row==0)continue;
                int b=row*sides+(i+1)%sides;
                tris[k++]=j-sides;tris[k++]=j;tris[k++]=b;
                tris[k++]=j-sides;tris[k++]=b;tris[k++]=b-sides;
            }
            Cap=new Mesh{name="Fractured ash rim",vertices=v,triangles=tris};
            Cap.RecalculateNormals();
            flake=new Mesh{name="Curled ash",vertices=new Vector3[]{
                new(-.5f,-.16f,.11f),new(-.23f,.38f,0),new(.37f,.26f,.2f),
                new(.5f,-.1f,.24f),new(.02f,-.42f,0),new(0,0,-.12f)},
                triangles=new[]{0,1,5,1,2,5,2,3,5,3,4,5,4,0,5}};
            dust=new Material(Resources.Load<Shader>("PaletteParticles"));
            var root=new GameObject("Drifting ash");
            root.transform.SetParent(hands,false);
            flakes=root.AddComponent<ParticleSystem>();
            flakes.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=flakes.main;
            main.playOnAwake=false;main.loop=false;main.maxParticles=14;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=.21f;
            var emission=flakes.emission;emission.enabled=false;
            var shape=flakes.shape;shape.enabled=false;
            var spin=flakes.rotationOverLifetime;spin.enabled=true;
            spin.z=new ParticleSystem.MinMaxCurve(-9f,9f);
            var shrink=flakes.sizeOverLifetime;shrink.enabled=true;
            shrink.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            var render=root.GetComponent<ParticleSystemRenderer>();
            render.renderMode=ParticleSystemRenderMode.Mesh;
            render.mesh=flake;render.sharedMaterial=dust;
        }

        public void Begin()=>next=0;
        public void Shed(Transform tip,float progress)
        {
            while(next<4 && progress>=.545f+next*.047f)
            {
                int i=next++;
                float a=i*2.4f+Time.time;
                Vector3 radial=tip.right*Cos(a)+tip.forward*Sin(a);
                flakes.Emit(new ParticleSystem.EmitParams{
                    position=tip.position+radial*.005f,
                    velocity=radial*(.086f+.018f*i)+Vector3.up*(.095f-.028f*i),
                    startLifetime=.39f+.044f*i,startSize=.0032f+.00083f*i,
                    rotation3D=new Vector3(42*i,24+12*i,65*i),
                    startColor=i==1?new Color(1,.45f,.082f,.93f):new Color(.76f,.708f,.67f,.94f)
                },1);
            }
        }
        public void Dispose()
        {
            Object.Destroy(Cap);Object.Destroy(flake);Object.Destroy(dust);
        }
    }
}
