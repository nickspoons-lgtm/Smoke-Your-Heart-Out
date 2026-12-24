using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // Local +Z faces the crops. Batch each finish separately, leaving the center aisle open.
    public sealed partial class Hayloft : MonoBehaviour
    {
        readonly TimberBatch siding=new(), battens=new(), ivory=new(), iron=new(), tin=new(), honey=new(), glass=new(){PaneUV=true};
        readonly List<Mesh> meshes=new();
        readonly List<Material> finishes=new();

        public static void Build(Transform parent, Vector3 position)
        {
            var barn=new GameObject("Red Clover Hayloft").AddComponent<Hayloft>();
            barn.transform.SetParent(parent,false);
            barn.transform.localPosition=position;
            barn.Construct();
            barn.MountTrailSign();
        }

        // Face down the footpath between the barn and the grain bins.
        void MountTrailSign()
        {
            var plate=new GameObject("Trail emblem").transform;
            plate.SetParent(transform,false);
            plate.localPosition=new(-8.056f,2.62f,-.6f);
            plate.localRotation=Quaternion.Euler(0,90,17);
            plate.localScale=Vector3.one*1.28f;
            var rust=new Material(Resources.Load<Shader>("TrailIron")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/OrchardSteel")
            };
            finishes.Add(rust);
            var border=new FarmCraft();
            var detail=new FarmCraft();
            void Stroke(FarmCraft mesh,float radius,params Vector2[] path)
            {
                for(int i=1;i<path.Length;i++)
                {
                    var a=path[i-1];var b=path[i];
                    Vector3 axis=(b-a).normalized;
                    mesh.Tube(2,t=>(Vector3)Vector2.Lerp(a,b,t)+Vector3.back*.091f+axis*((t-.5f)*radius*1.9f),radius,Vector3.forward,12);
                }
            }
            Stroke(border,.042f,new(.58f,.43f),new(-.81f,.43f),new(-.81f,-.23f),new(.58f,-.23f));
            foreach(int side in new[]{-1,1})
                for(int i=0;i<5;i++)
                {
                    float x=.58f+i*.066f,y=.1f+side*(.33f-i*.066f);
                    Stroke(border,.036f,new(x,y),new(x+.066f,y),new(x+.066f,y-side*.066f));
                }
            Coachwork.PrimitivePart(plate,PrimitiveType.Sphere,"Iron eye",new(.58f,.10f,-.101f),new(.16f,.16f,.056f),rust);
            for(int i=0;i<4;i++)
            {
                float x=-.54f+i*.37f;
                detail.Tube(16,t=>new(x+.027f*Mathf.Sin(t*6.28f+i),-.254f-t*(.36f+.04f*Mathf.Cos(i)),-.088f),.022f,Vector3.forward,10);
            }
            var outline=border.Bake("Bent iron");
            var wires=detail.Bake("Wrought tendrils");
            meshes.Add(outline);meshes.Add(wires);
            FarmCraft.Mount(plate,outline,rust,default);
            FarmCraft.Mount(plate,wires,rust,default);
            for(int i=0;i<2;i++)
            {
                var bolt=Coachwork.PrimitivePart(plate,PrimitiveType.Cylinder,"Mounting pin",
                    new(i==0?-.81f:.58f,.1f,-.062f),new(.06f,.106f,.06f),rust);
                bolt.localRotation=Quaternion.Euler(90,0,0);
            }
        }

        void Finish(string label,TimberBatch batch,Material material)
        {
            var part=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(transform,false);
            var mesh=batch.Bake(label,forCollision: batch==tin);
            meshes.Add(mesh); finishes.Add(material);
            part.GetComponent<MeshFilter>().sharedMesh=mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial=material;
            if(batch==tin)part.AddComponent<MeshCollider>().sharedMesh=mesh;
        }

        void Construct()
        {
            void Wall(Vector3 center,Vector3 size)
            {
                var box=gameObject.AddComponent<BoxCollider>();
                box.center=center;box.size=size;
                siding.Timber(center,size);
            }
            Wall(new(0,2.52f,-5.9f),new(16,5.1f,.2f));
            Wall(new(0,4.79f,5.9f),new(3.6f,.55f,.2f));
            for(int s=-1;s<=1;s+=2)
            {
                Wall(new(7.9f*s,2.52f,0),new(.2f,5.1f,12));
                Wall(new(4.9f*s,2.52f,5.9f),new(6.2f,5.1f,.22f));
                iron.Timber(new(4.92f*s,.2f,6),new(6.22f,.48f,.18f));
                ivory.Timber(new(4.91f*s,.48f,6.02f),new(6.18f,.14f,.22f));
                ivory.Timber(new(1.79f*s,2.31f,6.04f),new(.16f,4.62f,.29f));
            }
            for(int side=-1;side<=1;side+=2)
            {
                float z=side*6.02f;
                for(int i=-20;i<=20;i++)
                {
                    float x=.395f*i;
                    float top = Mathf.Abs(x)<5 ? 10.05f-.34f*Mathf.Abs(x) : 8.35f-1.11f*(Mathf.Abs(x)-5);
                    siding.Timber(new(x,(top+5)/2,z-side*.126f),new(.404f,top-5,.23f));
                    float bottom=side>0 && Mathf.Abs(x)<1.8f?4.55f:.44f;
                    battens.Timber(new(x,(top+bottom)/2,z),new(.056f,top-bottom,.067f));
                }
                for(int i=-14;i<=14;i++)
                    battens.Timber(new(side*8,2.76f,i*.4f),new(.095f,4.7f,.07f));
                ivory.Timber(new(0,5.08f,z),new(16.4f,.17f,.23f));
                if(side<0)ivory.Timber(new(0,.48f,z),new(16.25f,.14f,.22f));
                ivory.Timber(new(side*8,4.93f,0),new(.23f,.27f,12));
                for(int end=-1;end<=1;end+=2)
                    ivory.Timber(new(side*7.94f,2.75f,end*5.96f),new(.32f,4.85f,.32f));

                Vector3 eave=new(side*8.53f,4.63f,0), bend=new(side*5.01f,8.44f,0), peak=new(0,10.15f,0);
                foreach(var pair in new[]{(eave,bend),(bend,peak)})
                {
                    var (a,b)=pair;
                    tin.Beam(a,b,.2f,13.25f);
                    for(int j=-9;j<=9;j++)
                    {
                        Vector3 offset=new(side*.065f,.104f,j*.72f);
                        iron.Beam(a+offset,b+offset,.074f,.066f);
                    }
                    foreach(float end in new[]{-6.63f,6.63f})
                    {
                        Vector3 offset=new(0,-.04f,end);
                        ivory.Beam(a+offset,b+offset,.32f,.19f);
                    }
                }
                Door(side);
                Window(6.31f*side,2.88f,6.13f,1.54f,2.29f);
                Lantern(1.71f*side);
                ivory.Beam(new(side*2.2f,5.19f,6.11f),new(side*5,8.24f,6.11f),.15f,.14f);
                ivory.Beam(new(side*2.23f,5.19f,6.1f),new(side*2.23f,9.16f,6.1f),.13f,.12f);
            }
            iron.Timber(new(0,10.17f,0),new(.37f,.18f,13.46f));
            iron.Timber(new(0,4.82f,6.26f),new(11.9f,.14f,.14f));
            SupplySign();
            Window(0,7.05f,6.13f,3.5f,2.6f);
            iron.offset=ivory.offset=siding.offset=tin.offset=Vector3.forward*4.45f;
            Cupola();
            Finish("Redwashed siding",siding,FarmWorld.PbrMat(new Color(.96f,.48f,.61f),"barn_paint",0,.007f,Vector2.one));
            Finish("Raised seams",battens,FarmWorld.PbrMat(new Color(.66f,.32f,.41f),"barn_paint",0,.007f,Vector2.one));
            Finish("Painted trim",ivory,FarmWorld.Mat(new Color(.72f,.58f,.42f)));
            Finish("Forged iron",iron,FarmWorld.Mat(new Color(.105f,.13f,.17f),.36f));
            Finish("Standing seam roof",tin,FarmWorld.PbrMat(new Color(.56f,.78f,1.08f),"corrugated_metal",.31f,.009f,Vector2.one));
            var lamp=FarmWorld.Mat(Palette.Gold);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor",new Color(2.2f,.9f,.18f));
            Finish("Oil lamps",honey,lamp);
            var panes=new Material(Resources.Load<Shader>("LoftWindow"));
            Finish("Loft glazing",glass,panes);
        }

        void SupplySign()
        {
            var enamel = new TimberBatch();
            var brass = new TimberBatch();
            const float y = 4.38f;
            iron.Timber(new(0,y,6.51f),new(4.66f,.94f,.15f));
            brass.Timber(new(0,y,6.6f),new(4.57f,.86f,.055f));
            enamel.Timber(new(0,y,6.635f),new(4.49f,.79f,.046f));
            foreach(int side in new[]{-1,1})
            {
                float x = side * 1.97f;
                iron.Timber(new(x,4.83f,6.42f),new(.094f,.12f,.45f));
                brass.Timber(new(x,y,6.67f),new(.21f,.21f,.035f),45);
                enamel.Timber(new(x,y,6.69f),new(.107f,.107f,.02f),45);
                foreach(int h in new[]{-1,1})
                {
                    brass.Timber(new(2.14f*side,y+.29f*h,6.67f),new(.052f,.052f,.04f),45);
                    float height = 2.13f + 1.42f*h;
                    iron.Timber(new(4.4f*side,height,6.342f),new(.64f,.098f,.043f));
                    for(int i=0;i<3;i++)
                        brass.Timber(new((4.2f+i*.2f)*side,height,6.38f),new(.042f,.042f,.038f),45);
                }
                brass.Timber(new(2.11f*side,2.15f,6.41f),new(.074f,.24f,.081f));
            }
            Finish("Bottle green enamel",enamel,FarmWorld.Mat(new Color(.018f,.11f,.085f),.15f));
            Finish("Brass inlay",brass,FarmWorld.Mat(new Color(.95f,.54f,.12f),.42f));
            var font = Resources.Load<Font>("Fonts/Rye-Regular");
            var paint = new Material(Resources.Load<Shader>("PaintedLetters")) { mainTexture=font.material.mainTexture };
            finishes.Add(paint);
            var label = new GameObject("Supply lettering").AddComponent<TextMesh>();
            label.transform.SetParent(transform,false);
            label.transform.localPosition=new(0,y,6.67f);
            label.transform.localRotation=Quaternion.Euler(0,180,0);
            label.font=font;
            label.fontSize=112;
            label.anchor=TextAnchor.MiddleCenter;
            label.color=Palette.Cream;
            label.text="FARM SUPPLY";
            var renderer=label.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=paint;
            label.characterSize=3.37f/Mathf.Max(.01f,renderer.localBounds.size.x);
        }

        void Door(int side)
        {
            float x=3.25f*side;
            iron.Timber(new(x,2.36f,6.1f),new(2.87f,4.59f,.11f));
            for(int i=-5;i<=5;i++)
                siding.Timber(new(x+i*.25f,2.37f,6.18f),new(.243f,4.48f,.15f));
            foreach(int s in new[]{-1,1})
            {
                ivory.Timber(new(x+s*1.335f,2.37f,6.27f),new(.15f,4.48f,.11f));
                ivory.Timber(new(x,2.37f+s*2.15f,6.27f),new(2.79f,.18f,.12f));
                ivory.Beam(new(x+s*1.24f,.31f,6.266f),new(x-s*1.24f,4.43f,6.266f),.156f,.092f);
                float rail=x+s*.93f;
                iron.Timber(new(rail,4.58f,6.36f),new(.13f,.61f,.083f));
                iron.Timber(new(rail,4.9f,6.32f),new(.29f,.18f,.2f));
                iron.Timber(new(2.11f*side,2.15f+s*.18f,6.34f),new(.1f,.085f,.14f));
            }
            iron.Timber(new(2.11f*side,2.15f,6.41f),new(.064f,.42f,.073f));
        }

        void Window(float x,float y,float z,float w,float h)
        {
            iron.Timber(new(x,y,z),new(w+.24f,h+.25f,.17f));
            glass.Timber(new(x,y,z+.09f),new(w,h,.06f));
            for(int i=-2;i<=2;i++)
            {
                bool edge=Mathf.Abs(i)==2;
                ivory.Timber(new(x+i*w*.25f,y,z+.14f),new(edge?.13f:.054f,h+.14f,.102f));
                if(i%2==0)
                    ivory.Timber(new(x,y+i*h*.25f,z+.14f),new(w+.12f,edge?.144f:.054f,.11f));
            }
            if (y<4)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float sx=x+side*(w*.5f+.47f);
                    iron.Timber(new(sx,y,z-.012f),new(.59f,h+.073f,.088f));
                    for(int j=-6;j<=6;j++)
                        tin.Timber(new(sx,y+j*.171f,z+.046f),new(.505f,.116f,.117f));
                    for(int edge=-1;edge<=1;edge+=2)
                        iron.Timber(new(sx+.256f*edge,y,z+.052f),new(.066f,h+.064f,.14f));
                }
            }
            ivory.Timber(new(x,y-h*.5f-.08f,z+.16f),new(w+.38f,.11f,.39f));
        }

        void Lantern(float x)
        {
            iron.Timber(new(x,3.91f,6.29f),new(.095f,.12f,.55f));
            iron.Timber(new(x,3.82f,6.55f),new(.45f,.092f,.45f));
            honey.Timber(new(x,3.57f,6.55f),new(.29f,.43f,.29f));
            iron.Timber(new(x,3.33f,6.55f),new(.36f,.083f,.36f));
            foreach(float d in new[]{-.144f,.144f})
                iron.Timber(new(x+d,3.58f,6.7f),new(.029f,.47f,.027f));
            var light=new GameObject("Porch light").AddComponent<Light>();
            light.transform.SetParent(transform,false);
            light.transform.localPosition=new(x,3.56f,7.02f);
            light.type=LightType.Point;light.range=4.6f;light.intensity=2.4f;
            light.color=new Color(1,.53f,.16f);
        }

        void Cupola()
        {
            iron.Timber(new(0,10.7f,0),new(1.94f,2.23f,1.94f));
            for(int i=0;i<7;i++)
                ivory.Timber(new(0,10.42f+i*.19f,0),new(2.04f,.068f,2.04f));
            foreach(int s in new[]{-1,1})
            {
                foreach(int d in new[]{-1,1})
                    ivory.Timber(new(s*.96f,10.85f,d*.96f),new(.2f,1.86f,.2f));
                tin.Beam(new(s*1.44f,11.75f,0),new(0,12.67f,0),.16f,2.75f);
                ivory.Beam(new(s*1.44f,11.75f,1.37f),new(0,12.67f,1.37f),.18f,.11f);
            }
            for(int j=0;j<10;j++)
                siding.Timber(new(0,11.81f+j*.079f,0),new(2.51f-j*.25f,.089f,2.25f));
            BuildVane();
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) Destroy(mesh);
            foreach(var mat in finishes) Destroy(mat);
        }
    }
}

