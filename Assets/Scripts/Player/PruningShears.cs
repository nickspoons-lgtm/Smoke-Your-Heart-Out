using UnityEngine;

namespace SmokeYourHeartOut
{
    // Bypass pruning shears. The blade tangs and both handles turn about the same pin.
    internal sealed class PruningShears
    {
        static Mesh cutter, hook, rubber, hub, tine;
        public Transform Fork { get; }
        readonly Transform forkHead;
        readonly Material ash;
        readonly Transform upper, lower;
        readonly ParticleSystem clippings;
        readonly Material leaf;
        readonly Material steel, polish, grip, iron, brass;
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
            const int steps=20, sides=6;
            Vector3[] vertices=new Vector3[(steps+1)*sides];
            Vector2[] uv=new Vector2[vertices.Length];
            int[] body=new int[steps*4*6+24], bevel=new int[steps*2*6];
            int b=0,e=0;
            float sign=cutting ? -1 : 1;
            for (int i=0; i<=steps; i++)
            {
                float t=i/(float)steps;
                float y=Mathf.Lerp(-.022f, cutting ? .51f:.436f,t);
                float belly=Mathf.Sin(Mathf.PI*t);
                float edge=sign*(cutting ? -.012f-.013f*belly : .004f+.026f*belly)-.035f*t*t;
                float width=(cutting ? .086f:.063f)*(1-t*t)+.023f*belly+.003f;
                float h=.012f*(1-.85f*t*t);
                int start=i*sides;
                vertices[start]=new(edge+sign*width,y,0);
                vertices[start+1]=new(edge+sign*width*.91f,y,-h);
                vertices[start+2]=new(edge+sign*width*.25f,y,-h);
                vertices[start+3]=new(edge,y,0);
                vertices[start+4]=new(edge+sign*width*.25f,y,h);
                vertices[start+5]=new(edge+sign*width*.91f,y,h);
                for(int j=0;j<sides;j++)
                {
                    uv[start+j]=new Vector2(j/5f,t);
                    if(i==0) continue;
                    int a=start+j, c=start+(j+1)%sides;
                    if(!cutting) (a,c)=(c,a);
                    bool shine=j==2 || j==3;
                    int[] dst=shine?bevel:body;
                    int k=shine?e:b;
                    dst[k++]=a;dst[k++]=c;dst[k++]=a-sides;
                    dst[k++]=c;dst[k++]=c-sides;dst[k++]=a-sides;
                    if(shine) e=k; else b=k;
                }
            }
            for(int end=0;end<=1;end++)
            for(int j=1;j<5;j++)
            {
                int a=end*steps*sides;
                bool reverse=(end==0)==cutting;
                body[b++]=a;body[b++]=a+j+(reverse?1:0);body[b++]=a+j+(reverse?0:1);
            }
            Mesh mesh=new() { name=cutting?"Honed blade":"Catching hook", vertices=vertices, uv=uv, subMeshCount=2 };
            mesh.SetTriangles(body,0);mesh.SetTriangles(bevel,1);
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
                    new(.043f,-.21f),new(.036f,-.14f),new(.048f,-.115f),new(.044f,-.091f),new(0,-.09f)
                },24);
                hub=ProceduralArt.BuildLatheMesh("Pin",new Vector2[] {
                    new(0,-.5f),new(.87f,-.5f),new(1,-.38f),new(1,.36f),new(.86f,.5f),new(0,.5f)
                },24);
            }
            steel=FarmWorld.Mat(new Color(.47f,.58f,.62f),.54f);
            polish=FarmWorld.Mat(new Color(.96f,.98f,1f),.28f);
            polish.EnableKeyword("_EMISSION");
            polish.SetColor("_EmissionColor",new Color(.29f,.32f,.31f));
            grip=FarmWorld.Mat(new Color(.91f,.122f,.036f),.1f);
            iron=FarmWorld.Mat(new Color(.075f,.127f,.16f),.34f);
            brass=FarmWorld.Mat(new Color(1,.62f,.13f),.45f);
            Transform Jaw(Mesh mesh,float side)
            {
                Transform jaw=Group(Root,mesh.name+" joint");
                jaw.localPosition=Vector3.forward*(.012f*side);
                var blade=Piece(jaw,mesh,steel,Vector3.zero,Vector3.one);
                blade.GetComponent<MeshRenderer>().sharedMaterials=new[]{steel,polish};
                var tang=Group(jaw,"Handle");
                tang.localRotation=Quaternion.Euler(0,0,-side*9);
                Piece(tang,hub,iron,new(0,-.066f,0),new(.035f,.16f,.035f));
                Piece(tang,rubber,grip,Vector3.zero,Vector3.one);
                Piece(tang,hub,brass,new(0,-.125f,0),new(.047f,.014f,.047f));
                Piece(tang,hub,iron,new(0,-.365f,0),new(.048f,.034f,.048f));
                return jaw;
            }
            upper=Jaw(cutter,-1);
            lower=Jaw(hook,1);
            Piece(Root,hub,iron,Vector3.zero,new(.075f,.074f,.075f)).localRotation=Quaternion.Euler(90,0,0);
            Piece(Root,hub,brass,new(0,0,-.044f),new(.055f,.035f,.055f)).localRotation=Quaternion.Euler(90,0,0);
            Piece(Root,ProceduralArt.RoundedBoxMesh,iron,new(0,0,-.063f),new(.052f,.012f,.006f)).localRotation=Quaternion.Euler(0,0,30);
            Root.gameObject.SetActive(false);

            Fork = Group(parent,"Field fork");
            ash = FarmWorld.Mat(Color.white, .1f, ProceduralArt.PaintedTexture("Ash handle",
                new Color(.45f,.16f,.04f), new Color(.96f,.56f,.19f), 213));
            Piece(Fork,hub,ash,new(0,-.06f,0),new(.021f,.53f,.021f));
            Piece(Fork,hub,grip,new(0,-.22f,0),new(.025f,.21f,.025f));
            for (int i=0;i<5;i++)
                Piece(Fork,hub,iron,new(0,-.125f-.024f*i,0),new(.026f,.006f,.026f));
            Piece(Fork,hub,iron,new(0,.152f,0),new(.028f,.109f,.028f));
            foreach(float y in new[]{.102f,.18f})
                Piece(Fork,hub,brass,new(0,y,0),new(.03f,.014f,.03f));
            forkHead = Group(Fork,"Forged crown");
            forkHead.localPosition = new(0,.212f,0);
            Piece(forkHead,ProceduralArt.RoundedBoxMesh,iron,default,new(.308f,.038f,.038f));
            Piece(forkHead,hub,brass,new(0,0,-.02f),new(.015f,.012f,.015f)).localRotation=Quaternion.Euler(90,0,0);
            if (!tine) tine = ProceduralArt.BuildLatheMesh("Tempered point",new Vector2[]{
                new(0,0),new(.016f,.004f),new(.014f,.038f),new(.009f,.171f),new(0,.216f)},16);
            for(int i=-2;i<=2;i++)
            {
                float x=i*.068f;
                Piece(forkHead,hub,brass,new(x,.023f,0),new(.018f,.017f,.018f));
                Piece(forkHead,tine,steel,new(x,.028f,0),Vector3.one).localRotation=Quaternion.Euler(16,0,-i*2);
            }
            Fork.gameObject.SetActive(false);
        }

        public Vector3 Sweep(float p,float lift,int level)
        {
            float swing = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.61f,p));
            float pull = Mathf.Sin(swing*Mathf.PI);
            Fork.localPosition = Vector3.Lerp(new(.38f,-.85f,.46f),new(.29f-.13f*swing,-.31f-.035f*pull,.49f+.12f*pull),lift);
            Fork.localRotation = Quaternion.Euler(37+19*pull, -12, -7+48*swing);
            forkHead.localScale = new(1+.072f*(level-1),1,1);
            return Fork.localPosition;

        }

        public Vector3 Animate(float p,float lift)
        {
            float bite=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,Contact,p)) *
                       (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.84f,p)));
            float recoil=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(Contact,.64f,p));
            upper.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(17,-3,bite));
            lower.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-14,3,bite));
            Root.localPosition=Vector3.Lerp(new(.32f,-.69f,.62f),new(.151f,-.135f,.66f),lift)
                              +new Vector3(-.025f*bite,.018f*recoil,-.037f*recoil);
            Root.localRotation=Quaternion.Euler(9,-13,42+10*bite-4*recoil);
            return Root.localPosition + Root.localRotation*new Vector3(.019f,-.151f,-.024f);
        }

        public void Snip(bool golden)
        {
            Vector3 cut = Fork.gameObject.activeSelf ? Fork.localPosition + Fork.localRotation * Vector3.up * .34f : Root.localPosition + Root.localRotation*Vector3.up*.129f;
            for(int i=0;i<7;i++)
            {
                float angle=(i+.35f)*2.4f;
                clippings.Emit(new ParticleSystem.EmitParams {
                    position=cut,
                    velocity=new Vector3(.48f*Mathf.Cos(angle),.27f+.53f*Mathf.Sin(angle),.07f*i),
                    startSize=.022f+i*.004f, startLifetime=.22f+i*.019f, rotation=angle*Mathf.Rad2Deg,
                    startColor=golden || i==1 ? Palette.Gold : Color.Lerp(Palette.LeafLight,Palette.Leaf,i*.13f)
                },1);
            }
        }

        public void Dispose()
        {
            Object.Destroy(steel);Object.Destroy(polish);Object.Destroy(iron);
            Object.Destroy(grip);Object.Destroy(brass);
            Object.Destroy(leaf); Object.Destroy(ash);
        }
    }
}
