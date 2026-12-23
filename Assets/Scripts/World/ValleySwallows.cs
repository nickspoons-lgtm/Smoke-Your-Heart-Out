using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Each flock follows a fixed circuit in the field. As the camera travels
    // the nine surrounding circuits reuse the same mesh and renderer pool.
    internal sealed class ValleySwallows
    {
        const int GroupSize=5;
        const float Grid=112;
        readonly Mesh mesh;
        readonly Mesh hawk;
        readonly MeshRenderer[] soarers=new MeshRenderer[9];
        readonly Material finish;
        readonly Transform[] birds=new Transform[9*GroupSize];
        readonly MaterialPropertyBlock state=new();
        readonly MeshRenderer[] renderers=new MeshRenderer[9*GroupSize];
        readonly float[] startled=new float[9];
        readonly Vector2Int[] homes=new Vector2Int[9];
        static readonly int Stroke=Shader.PropertyToID("_Stroke");
        static readonly int Visibility=Shader.PropertyToID("_Visibility");
        float clock;

        internal ValleySwallows(Transform parent)
        {
            mesh=Build();
            hawk=Build(true);
            finish=new Material(Resources.Load<Shader>("Swallow")){mainTexture=Resources.Load<Texture2D>("Textures/Generated/Feathers")};
            var group=new GameObject("Barn swallows").transform;
            group.SetParent(parent,false);
            for(int i=0;i<birds.Length;i++)
            {
                var t=FarmCraft.Mount(group,mesh,finish,default);
                t.gameObject.SetActive(false);
                birds[i]=t;
                renderers[i]=t.GetComponent<MeshRenderer>();
                renderers[i].shadowCastingMode=ShadowCastingMode.Off;
                renderers[i].receiveShadows=false;
            }
            var thermals=new GameObject("Red-tailed hawks").transform;
            thermals.SetParent(parent,false);
            for(int i=0;i<9;i++)
            {
                startled[i]=-100;
                var t=FarmCraft.Mount(thermals,hawk,finish,default);
                t.localScale=Vector3.one*3.12f;
                soarers[i]=t.GetComponent<MeshRenderer>();
                soarers[i].shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        internal void Dispose()
        {
            Object.Destroy(mesh);Object.Destroy(hawk);Object.Destroy(finish);
        }
        internal void Scatter(Vector3 point)
        {
            for(int k=0;k<birds.Length;k++)
            {
                if(!birds[k].gameObject.activeSelf || clock-startled[k/GroupSize]<8)continue;
                if((birds[k].position-point).sqrMagnitude<225)startled[k/GroupSize]=clock;
            }
        }
        static Vector3 Flight(float t,float since,int member,float seed)
        {
            float n=member-2;
            float turn=t*.38f+seed+n*.107f+.057f*Sin(t*1.17f+member);
            float lean=Sin(t*.84f+seed+member*1.4f);
            float flare=SmoothStep(0,1,Clamp01(since*.96f))*(1-SmoothStep(0,1,Clamp01((since-1.24f)*.34f)));
            float side=n*(.91f+flare*1.24f);
            return new((23+side)*Sin(turn)+3.7f*Sin(.72f*t+seed),
                6.8f+2.25f*Sin(turn*2+.7f)+1.15f*lean+flare*(5.2f+.8f*n),
                -(17+side)*Cos(turn)+1.12f*lean);
        }
        // Fixed thermals across the valley. Even at the closest point on
        // an orbit a recycled cell is outside the visible radius.
        void Soar(Vector3 eye,float light)
        {
            int col=RoundToInt((eye.x-14)/Grid),row=RoundToInt((eye.z-65)/Grid);
            for(int z=row-1;z<=row+1;z++)
            for(int x=col-1;x<=col+1;x++)
            {
                var r=soarers[((z%3+3)%3)*3+(x%3+3)%3];
                float seed=x*7.13f+z*4.81f;
                float rate=((x+z)%2==0?1:-1)*(.225f+.033f*Sin(seed));
                float a=clock*rate+seed;
                float c=Cos(a),s=Sin(a),lift=a*2+seed;
                Vector3 pos=new(14+x*Grid+31*c,22+4*Sin(seed)+3*Sin(lift),65+z*Grid+27*s);
                float range=(pos-eye).magnitude;
                float fade=light*SmoothStep(0,1,InverseLerp(1,4,range))*(1-SmoothStep(0,1,InverseLerp(93,133,range)));
                bool visible=fade>.008f;
                if(visible!=r.gameObject.activeSelf)r.gameObject.SetActive(visible);
                if(!visible)continue;
                Vector3 velocity=new Vector3(-31*s,6*Cos(lift),27*c)*rate;
                Vector3 bank=Vector3.up*9.81f-new Vector3(31*c,12*Sin(lift),27*s)*(rate*rate);
                r.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(velocity,bank));
                float beat=clock*13+seed;
                float effort=.58f*SmoothStep(0,1,InverseLerp(.74f,.98f,Sin(lift+.8f)));
                state.SetFloat(Visibility,fade);
                state.SetVector(Stroke,new Vector4(Sin(beat),Sin(beat-.83f),effort,velocity.y*.021f));
                r.SetPropertyBlock(state);
            }
        }
        internal void Tick(Vector3 eye,float dt,float darkness,float wet)
        {
            clock+=dt;
            int col=RoundToInt(eye.x/Grid),row=RoundToInt((eye.z-30)/Grid);
            float sunlight=(1-SmoothStep(0,1,InverseLerp(.49f,.83f,darkness)))*(1-SmoothStep(0,1,wet));
            Soar(eye,sunlight);
            for(int z=row-1;z<=row+1;z++)
            for(int x=col-1;x<=col+1;x++)
            {
                int slot=((z%3+3)%3)*3+(x%3+3)%3;
                var cell=new Vector2Int(x,z);
                if(cell!=homes[slot]){homes[slot]=cell;startled[slot]=-100;}
                Vector3 home=new(x*Grid,0,30+z*Grid);
                float light=Abs(home.x)>FarmWorld.FieldWidth*.5f-36 || z<0 || home.z>FarmWorld.FieldDepth-33 ? 0:sunlight;
                float seed=x*3.71f+z*2.43f;
                for(int i=0;i<GroupSize;i++)
                {
                    int index=slot*GroupSize+i;
                    var t=birds[index];
                    if(light<=.008f){if(t.gameObject.activeSelf)t.gameObject.SetActive(false);continue;}
                    float age=clock-startled[slot]-.057f*i;
                    Vector3 offset=Flight(clock,age,i,seed);
                    Vector3 pos=home+offset;
                    float range=(pos-eye).sqrMagnitude;
                    float fade=light*SmoothStep(0,1,InverseLerp(.52f,3.4f,range))*(1-SmoothStep(0,1,InverseLerp(76*76,119*119,range)));
                    bool visible=fade>.008f;
                    if(visible!=t.gameObject.activeSelf)t.gameObject.SetActive(visible);
                    if(!visible)continue;
                    const float h=.09f;
                    Vector3 before=Flight(clock-h,age-h,i,seed),after=Flight(clock+h,age+h,i,seed);
                    Vector3 velocity=(after-before)/(2*h);
                    Vector3 acceleration=(after+before-2*offset)/(h*h);
                    Vector3 bank=Vector3.up*9.81f+Vector3.ClampMagnitude(acceleration,9);
                    float beat=clock*(27+i*.92f)+seed+i*1.77f;
                    float effort=age<1.55f?1:SmoothStep(0,1,InverseLerp(-.51f,.25f,Sin(clock*2.2f+seed+i)));
                    t.SetPositionAndRotation(pos+Vector3.up*(.012f*effort*Sin(beat)),Quaternion.LookRotation(velocity,bank));
                    t.localScale=Vector3.one*(1.35f+.067f*i);
                    state.SetFloat(Visibility,fade);
                    state.SetVector(Stroke,new Vector4(Sin(beat),Sin(beat-.94f),effort,velocity.y*.027f));
                    renderers[index].SetPropertyBlock(state);
                }
            }
        }

        // Sweep a spindle through the breast, separate head and tapering bill.
        static Mesh Build(bool raptor=false)
        {
            var vertices=new List<Vector3>();var uv=new List<Vector2>();
            var colors=new List<Color>();var triangles=new List<int>();
            Color back=new(.054f,.128f,.211f),bib=new(.815f,.243f,.07f),cream=new(.98f,.786f,.488f);
            void Skin(int steps,int around,System.Func<float,float,Vector3> point,System.Func<float,float,Color> paint,float joint=0)
            {
                for(int i=0;i<=steps;i++)
                for(int j=0;j<=around;j++)
                {
                    float u=(float)i/steps,v=(float)j/around;
                    var c=paint(u,v);c.a=joint;
                    int k=vertices.Count;
                    vertices.Add(point(u,v));colors.Add(c);uv.Add(new(u,v));
                    if(i*j==0)continue;
                    bool invert=joint==0 || (joint>0 && vertices[k].x<0);
                    int b=invert?k-around-1:k-1,d=invert?k-1:k-around-1;
                    triangles.Add(k-around-2);triangles.Add(b);triangles.Add(k);
                    triangles.Add(k-around-2);triangles.Add(k);triangles.Add(d);
                }
            }
            void Body(Vector3 center,Vector3 size,Color top,Color belly)
            {
                Skin(14,16,(u,v)=>{
                    float w=Sin(PI*u);
                    return center+Vector3.Scale(size,new Vector3(w*Cos(2*PI*v),w*Sin(2*PI*v),-Cos(PI*u)));
                },(u,v)=>Color.Lerp(belly,top,SmoothStep(0,1,InverseLerp(-.41f,.07f,Sin(2*PI*v)))));
            }
            if(raptor){back=new(.21f,.104f,.064f);bib=new(.59f,.35f,.15f);cream=new(.86f,.672f,.46f);}
            Body(default,new(.034f,.035f,.099f),back,cream);
            Body(new(0,.015f,.072f),new(.032f,.031f,.039f),back,bib);
            Skin(3,10,(u,v)=>new(.018f*(1-u)*Cos(v*2*PI),.011f+.007f*(1-u)*Sin(v*2*PI),.097f+.032f*u),(u,v)=>new Color(.139f,.084f,.043f));
            for(int s=-1;s<=1;s+=2)
            {
                Body(new(s*.026f,.02f,.089f),Vector3.one*.006f,Color.black,Color.black);
                Body(new(s*.029f,.022f,.092f),Vector3.one*.0025f,Color.white,Color.white);
                if(raptor)
                {
                    // Broad secondaries, slotted primary feathers and a barred russet fan.
                    Skin(40,24,(u,v)=>{
                        float fingers=Pow(Abs(Sin(PI*6*v)),.52f);
                        float tip=SmoothStep(0,1,InverseLerp(.67f,1,u));
                        float span=.241f*u+tip*(.032f*fingers-.041f*Pow(2*v-1,2));
                        float chord=.116f+.025f*Sin(PI*u)-.034f*tip;
                        return new(s*(.018f+span),.008f+.02f*Sin(PI*u)+.012f*Sin(PI*v),
                            .062f+.019f*Sin(PI*u)-.035f*tip-v*chord);
                    },(u,v)=>Color.Lerp(cream,back,Clamp01(.32f+.12f*Cos(u*95)+SmoothStep(0,1,InverseLerp(.57f,.94f,u))+.46f*Pow(v,4))),1);
                    Skin(18,16,(u,v)=>new(s*v*(.021f+.052f*u),.005f+.01f*u*u,
                        -.054f-u*(.107f-.026f*v*v+.003f*Abs(Sin(PI*6*v)))),
                        (u,v)=>Color.Lerp(new Color(.74f,.209f,.053f),back,.17f+.73f*Exp(-Pow(21*(u-.87f),2))),.5f);
                    continue;
                }
                // Cambered wings with a notched trailing edge and pointed primaries.
                Skin(36,8,(u,v)=>{
                    float span=.246f*u;
                    float chord=(.083f+.025f*Sin(PI*u))*(1-Pow(u,2.3f));
                    float scallop=.005f*Sin(PI*u*12)*Sin(PI*u*12)*Pow(v,4);
                    return new(s*(.018f+span),.008f+.013f*Sin(PI*v)*(1-u)+.014f*Sin(PI*u),
                        .055f+.03f*Sin(PI*u)-.122f*u*u-chord*v+scallop);
                },(u,v)=>Color.Lerp(new Color(.126f,.26f,.37f),back,Clamp01(.78f*u+v*.44f)),1);
                Skin(15,4,(u,v)=>new(s*(.032f*v+u*(.049f-.027f*v)),.005f+.012f*u*u,
                    -.052f-u*(.057f+.082f*v*v)),(u,v)=>Color.Lerp(back,cream,.72f*Exp(-Pow(15*(u-.72f),2))*v*(1-v)*4),.5f);
            }
            var m=new Mesh{name=raptor?"Red-tailed hawk":"Fork-tailed swallow"};
            m.SetVertices(vertices);m.SetColors(colors);m.SetUVs(0,uv);m.SetTriangles(triangles,0);
            m.RecalculateNormals();m.bounds=new Bounds(default,Vector3.one*.66f);
            return m;
        }
    }
}
