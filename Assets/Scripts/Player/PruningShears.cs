using UnityEngine;

namespace SmokeYourHeartOut
{
    // Bypass pruning shears. The blade tangs and both handles turn about the same pin.
    internal sealed class PruningShears
    {
        static Mesh cutter, hook, rubber, hub;
        public Transform Fork { get; }
        readonly FieldFork forkModel;
        readonly Transform upper, lower;
        readonly ParticleSystem clippings;
        readonly Material leaf;
        readonly Material steel, polish, grip, iron, brass;
        readonly Transform topHandle,bottomHandle;
        readonly ShearSpring spring;
        public float Closure { get; private set; }
        public Transform Root { get; }
        public const float Contact = .36f;

        static Transform Group(Transform parent, string name)
        {
            var part = new GameObject(name).transform;
            part.SetParent(parent,false);
            return part;
        }

        static Transform Piece(Transform parent, Mesh shape, Material finish, Vector3 position, Vector3 scale)
        {
            var part = Group(parent,shape.name);
            part.localPosition = position;
            part.localScale = scale;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = shape;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = finish;
            return part;
        }

        // Sweep a bevelled section from the spine to the cutting edge along each blade.
        static Mesh Blade(bool cutting)
        {
            const int steps=52, sides=8;
            Vector3[] vertices=new Vector3[(steps+1)*sides];
            Vector2[] uv=new Vector2[vertices.Length];
            var colors=new Color32[vertices.Length];
            int[] body=new int[steps*sides*6+6*(sides-2)];
            int b=0;
            float sign=cutting ? -1 : 1;
            Color32 spine=new(42,75,86,255),blue=new(84,119,147,255),edgeTint=new(228,244,245,255);
            for (int i=0; i<=steps; i++)
            {
                float t=i/(float)steps;
                float y=Mathf.Lerp(-.022f,cutting?.484f:.422f,t);
                float belly=Mathf.Sin(Mathf.PI*t);
                // Convex cutting edge closes into the curved lower hook.
                float edge=cutting ? .015f+.045f*belly-.087f*t*t :
                    .003f+.061f*belly-.068f*t*t*t;
                float width=(cutting?.088f:.055f)*(1-t*t)+(cutting?.047f:.029f)*belly+.003f;
                float h=.024f*(1-.78f*t*t);
                int start=i*sides;
                void Rail(int j,float x,float z,Color c)
                {
                    vertices[start+j]=new(edge+sign*width*x,y,sign*(z*h-.0119f));
                    colors[start+j]=c;
                }
                Rail(0,1,.26f,spine);
                Rail(1,.94f,.89f,blue);
                Rail(2,.84f,1,spine);
                Rail(3,.36f,.84f,blue);
                Rail(4,.31f,.8f,edgeTint);
                Rail(5,0,0,edgeTint);
                Rail(6,.25f,0,blue);
                Rail(7,.93f,0,spine);
                for(int j=0;j<sides;j++)
                {
                    uv[start+j]=new Vector2(j/7f,t);
                    if(i==0) continue;
                    int a=start+j,c=start+(j+1)%sides;
                    body[b++]=a;body[b++]=c;body[b++]=a-sides;
                    body[b++]=c;body[b++]=c-sides;body[b++]=a-sides;
                }
            }
            for(int end=0;end<=1;end++)
            for(int j=1;j<sides-1;j++)
            {
                int a=end*steps*sides;
                body[b++]=a;body[b++]=a+j+end;body[b++]=a+j+1-end;
            }
            Mesh mesh=new() {name=cutting?"Honed blade":"Catching hook",vertices=vertices,uv=uv,colors32=colors,triangles=body};
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            return mesh;
        }

        public PruningShears(Transform parent)
        {
            Root=Group(parent,"Animated Harvest Shears");
            clippings=Group(parent,"Snipped leaf tips").gameObject.AddComponent<ParticleSystem>();
            clippings.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=clippings.main;
            main.loop=false;
            main.playOnAwake=false;
            main.maxParticles=36;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.gravityModifier=.32f;
            var emission=clippings.emission;
            emission.enabled=false;
            var shape=clippings.shape;
            shape.enabled=false;
            var spin=clippings.rotationOverLifetime;
            spin.enabled=true;
            spin.z=new ParticleSystem.MinMaxCurve(-12f,12f);
            var size=clippings.sizeOverLifetime;
            size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            leaf=new Material(Resources.Load<Shader>("PaletteParticles")) { mainTexture=ProceduralArt.LeafParticleTexture };
            clippings.GetComponent<ParticleSystemRenderer>().sharedMaterial=leaf;
            Root.localScale=Vector3.one*.43f;
            if (!cutter)
            {
                cutter=Blade(true);
                hook=Blade(false);
                rubber=ProceduralArt.BuildLatheMesh("Rubber grip",new Vector2[] {
                    new(0,-.4f),new(.036f,-.397f),new(.048f,-.372f),new(.039f,-.31f),
                    new(.043f,-.21f),new(.042f,-.17f),new(.041f,-.153f),new(.032f,-.148f),new(0,-.148f)
                },24);
                hub=ProceduralArt.BuildLatheMesh("Pin",new Vector2[] {
                    new(0,-.5f),new(.87f,-.5f),new(1,-.38f),new(1,.36f),new(.86f,.5f),new(0,.5f)
                },24);
            }
            steel=new Material(Resources.Load<Shader>("ForgedSteel")) {
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/OrchardSteel")
            };
            polish=FarmWorld.Mat(new Color(.96f,.98f,1f),.28f);
            polish.EnableKeyword("_EMISSION");
            polish.SetColor("_EmissionColor",new Color(.29f,.32f,.31f));
            grip=ChainSaw.Finish(new Color(.83f,.155f,.052f),1);
            iron=ChainSaw.Finish(new Color(.16f,.21f,.235f),2);
            brass=ChainSaw.Finish(new Color(1,.62f,.16f),3);
            Transform Jaw(Mesh mesh,float side,out Transform tang)
            {
                Transform jaw=Group(Root,mesh.name+" joint");
                jaw.localPosition=Vector3.forward*(.012f*side);
                Piece(jaw,mesh,steel,Vector3.zero,Vector3.one);
                tang=Group(jaw,"Handle");
                tang.localRotation=Quaternion.Euler(0,0,-side*19);
                Piece(tang,hub,iron,new(0,-.066f,0),new(.022f,.19f,.022f));
                Piece(tang,rubber,grip,Vector3.zero,Vector3.one);
                Piece(tang,hub,brass,new(0,-.157f,0),new(.042f,.016f,.042f));
                Piece(tang,hub,iron,new(0,-.365f,0),new(.048f,.034f,.048f));
                for(int i=0;i<7;i++)
                    Piece(tang,hub,iron,new(0,-.172f-i*.024f,0),new(.044f,.005f,.044f));
                Piece(tang,hub,brass,new(0,-.34f,0),new(.045f,.012f,.045f));
                return jaw;
            }
            upper=Jaw(cutter,-1,out topHandle);
            lower=Jaw(hook,1,out bottomHandle);
            spring=new ShearSpring(Root,polish);
            Piece(Root,hub,iron,Vector3.zero,new(.075f,.074f,.075f)).localRotation=Quaternion.Euler(90,0,0);
            Piece(Root,hub,brass,new(0,0,-.044f),new(.055f,.035f,.055f)).localRotation=Quaternion.Euler(90,0,0);
            Piece(Root,hub,iron,new(0,0,-.064f),new(.035f,.012f,.035f)).localRotation=Quaternion.Euler(90,0,0);
            Piece(Root,hub,brass,new(0,0,-.071f),new(.026f,.012f,.026f)).localRotation=Quaternion.Euler(90,0,0);
            Piece(Root,ProceduralArt.RoundedBoxMesh,iron,new(0,0,-.078f),new(.038f,.009f,.005f)).localRotation=Quaternion.Euler(0,0,30);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                Piece(Root,hub,iron,new(.044f*Mathf.Cos(a),.044f*Mathf.Sin(a),-.061f),new(.005f,.009f,.005f)).localRotation=Quaternion.Euler(90,0,0);
            }
            Root.gameObject.SetActive(false);

            Fork = Group(parent,"Field fork");
            forkModel=new FieldFork(Fork);
            Fork.gameObject.SetActive(false);
        }

        public Vector3 Sweep(float p,float lift,int level,float rest)
        {
            float swing = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.61f,p));
            float pull = Mathf.Sin(swing*Mathf.PI);
            float kick=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(Contact,.58f,p));
            Fork.localPosition = Vector3.Lerp(new(.38f,-.85f,.46f),
                new(.29f-.13f*swing,-.24f-.035f*pull+.017f*kick,.49f+.12f*pull-.026f*kick),lift);
            Fork.localRotation = Quaternion.Euler(37+19*pull-4*kick, -12, -7+48*swing+3*kick);
            Fork.localPosition+=rest*new Vector3(.014f,.455f+.006f*Mathf.Sin(Time.time*2.2f),.065f);
            Fork.localRotation=Quaternion.Slerp(Fork.localRotation,Quaternion.Euler(43,-9,7),rest);
            forkModel.SetLevel(level);
            return Fork.localPosition;
        }

        public Vector3 Animate(float p,float lift,float rest)
        {
            float bite=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,Contact,p)) *
                       (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.84f,p)));
            float recoil=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(Contact,.64f,p));
            upper.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(17,-3,bite));
            lower.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-14,3,bite));
            Closure=bite;
            Vector3 Seat(Transform jaw,Transform handle) =>
                jaw.localPosition+jaw.localRotation*(handle.localRotation*Vector3.down*.115f);
            spring.Stretch(Seat(lower,bottomHandle),Seat(upper,topHandle));
            Root.localPosition=Vector3.Lerp(new(.32f,-.69f,.62f),new(.151f,-.106f,.633f),lift)
                              +new Vector3(-.025f*bite,.018f*recoil,-.037f*recoil);
            Root.localRotation=Quaternion.Euler(9,-13,42+10*bite-4*recoil);
            Root.localPosition+=rest*new Vector3(.008f,.469f+.006f*Mathf.Sin(Time.time*2.2f),-.036f);
            Root.localRotation=Quaternion.Slerp(Root.localRotation,Quaternion.Euler(19,-8,24),rest);
            Vector3 seat=Vector3.Lerp(new(-.004f,-.157f,-.062f),new(.006f,-.168f,-.053f),bite);
            return Root.localPosition + Root.localRotation*(seat+rest*new Vector3(.009f,.022f,0));
        }

        public void Snip(bool golden,Vector3? saw=null,Vector3 along=default)
        {
            Vector3 cut = Fork.gameObject.activeSelf ? Fork.localPosition + Fork.localRotation * Vector3.up * .34f : Root.localPosition + Root.localRotation*Vector3.up*.129f;
            if(saw.HasValue)cut=saw.Value;
            bool sweep=Fork.gameObject.activeSelf;
            int pieces=saw.HasValue?19:sweep?12:7;
            for(int i=0;i<pieces;i++)
            {
                float angle=(i+.35f)*2.4f;
                float fraction=(float)i/(pieces-1);
                Vector3 scatter=sweep?Fork.localRotation*new Vector3(forkModel.Span*(2*fraction-1),.04f*Mathf.Sin(angle),.02f):
                    saw.HasValue?along*(fraction-.5f):Vector3.zero;
                Vector3 speed=new(.48f*Mathf.Cos(angle),.27f+.53f*Mathf.Sin(angle),.07f*i);
                if(saw.HasValue)speed+=along.normalized*(.47f+.32f*Mathf.Cos(3*angle))+Vector3.up*.41f-Vector3.forward*.34f;
                clippings.Emit(new ParticleSystem.EmitParams {
                    position=cut+scatter,
                    velocity=speed,
                    startSize=.022f+(i%7)*.004f, startLifetime=.22f+(i%7)*.019f, rotation=angle*Mathf.Rad2Deg,
                    startColor=golden || i==1 ? Palette.Gold : Color.Lerp(Palette.LeafLight,Palette.Leaf,i*.13f)
                },1);
            }
        }

        public void Dispose()
        {
            Object.Destroy(steel);Object.Destroy(polish);Object.Destroy(iron);
            Object.Destroy(grip);Object.Destroy(brass);
            Object.Destroy(leaf); forkModel.Dispose();
        }
    }
}
