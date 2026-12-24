using System.Collections.Generic;
using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class OrchardTruck : MonoBehaviour
    {
        readonly List<Object> owned=new();
        public static OrchardTruck Park(Transform parent,Vector3 center)
        {
            var truck=new GameObject("Detailed Farm Pickup").AddComponent<OrchardTruck>();
            truck.transform.SetParent(parent,false);
            truck.transform.localPosition=center;
            truck.transform.localRotation=Quaternion.Euler(0,-33,0);
            truck.Build(false,FarmCoop.Guest);
            truck.StartMotor();
            truck.cutter=truck.gameObject.AddComponent<TruckCutter>();
            truck.cutter.Build();
            return truck;
        }

        // Sweep a rolled sheet-metal section over each wheel in a continuous arc.
        Mesh Fender()
        {
            Vector2[] section={new(.503f,-.097f),new(.514f,-.107f),new(.588f,-.068f),
                new(.616f,.019f),new(.606f,.108f),new(.574f,.169f),
                new(.538f,.188f),new(.511f,.183f),new(.501f,.169f),new(.5f,.081f)};
            const int steps=40;
            int n=section.Length;
            var vertices=new Vector3[(steps+1)*n];
            var triangles=new List<int>();
            for(int i=0;i<=steps;i++)
            {
                float a=(i/(float)steps-.5f)*Mathf.PI;
                for(int j=0;j<n;j++)
                {
                    int k=i*n+j;
                    float r=section[j].x;
                    vertices[k]=new Vector3(Mathf.Sin(a)*r,Mathf.Cos(a)*r,section[j].y);
                    if(i==0)continue;
                    int l=i*n+(j+1)%n;
                    triangles.Add(k-n);triangles.Add(l-n);triangles.Add(k);
                    triangles.Add(l-n);triangles.Add(l);triangles.Add(k);
                }
            }
            var arch=new Mesh{name="Rolled wheel arch",vertices=vertices,triangles=triangles.ToArray()};
            arch.RecalculateNormals();
            return arch;
        }

        void Cabin(Material cream,Material rubber,Material chrome,Material saddle)
        {
            Transform Bar(string name,Vector3 a,Vector3 b,float width,Material material)
            {
                var part=RoundedPart(transform,name,(a+b)*.5f,new(width,Vector3.Distance(a,b),width),material);
                part.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                return part;
            }
            RoundedPart(transform,"Headliner",new(.14f,2.062f,0),new(1.16f,.058f,1.59f),saddle);
            RoundedPart(transform,"Dash pad",new(.825f,1.389f,0),new(.402f,.128f,1.693f),rubber);
            RoundedPart(transform,"Radio fascia",new(.627f,1.405f,0),new(.03f,.076f,1.59f),cream);
            RoundedPart(transform,"Bench seat",new(-.132f,1.397f,0),new(.353f,.182f,1.666f),saddle);
            RoundedPart(transform,"Bench back",new(-.273f,1.584f,0),new(.166f,.412f,1.58f),saddle)
                .localRotation=Quaternion.Euler(0,0,8);
            for(int j=-8;j<=8;j++)
                Bar("Fluted upholstery",new(-.163f,1.48f,j*.086f),new(-.2f,1.739f,j*.086f),.046f,saddle);
            Bar("Seat piping",new(-.284f,1.778f,-.744f),new(-.284f,1.778f,.744f),.024f,cream);
            var hub=new Vector3(.427f,1.559f,.431f);
            var tilt=Quaternion.Euler(0,0,56);
            Bar("Steering column",new(.65f,1.389f,.431f),hub,.066f,rubber);
            Vector3 Rim(float a)=>hub+tilt*new Vector3(.199f*Mathf.Cos(a),0,.199f*Mathf.Sin(a));
            for(int j=0;j<40;j++)
            {
                var a=Rim(j*Mathf.PI/20);
                var b=Rim((j+1)*Mathf.PI/20);
                Bar("Bakelite wheel",Vector3.LerpUnclamped(a,b,-.15f),Vector3.LerpUnclamped(a,b,1.15f),.033f,rubber);
                if(j==10 || j==30 || j==20)Bar("Wheel spoke",hub,a,.024f,chrome);
            }
            PrimitivePart(transform,PrimitiveType.Sphere,"Horn button",hub,new(.103f,.073f,.103f),cream).localRotation=tilt;
            Bar("Mirror bracket",new(.58f,2.04f,0),new(.555f,1.926f,0),.023f,chrome);
            RoundedPart(transform,"Rear view",new(.555f,1.918f,0),new(.043f,.096f,.278f),rubber);
            RoundedPart(transform,"Mirror silver",new(.533f,1.918f,0),new(.009f,.077f,.244f),chrome);
            foreach(int side in new[]{-1,1})
            {
                float z=side*.33f;
                Bar("Wiper arm",new(1.173f,1.413f,z+.211f),new(1.133f,1.48f,z),.022f,chrome);
                Bar("Wiper blade",new(1.155f,1.44f,z+.24f),new(1.104f,1.523f,z-.24f),.024f,rubber);
                Bar("Vent bar",new(.682f,1.377f,side*.951f),new(.444f,2.04f,side*.835f),.038f,chrome);
                Bar("Glass seal",new(-.356f,1.394f,side*.958f),new(.988f,1.394f,side*.958f),.037f,rubber);
                Bar("Belt moulding",new(-.441f,1.369f,side*.97f),new(1.03f,1.369f,side*.97f),.037f,chrome);
                RoundedPart(transform,"Sun visor",new(.608f,1.973f,side*.404f),new(.045f,.115f,.455f),saddle)
                    .localRotation=Quaternion.Euler(0,0,17);
                PrimitivePart(transform,PrimitiveType.Sphere,"Mirror face",new(.89f,1.466f,side*1.23f),new(.104f,.157f,.22f),chrome);
            }
        }

        // A partner's truck only mirrors motion and equipment. It never handles
        // input, charges the local wallet or runs a second harvesting pass.
        internal static OrchardTruck Partner(Transform parent,bool blue)
        {
            var t=new GameObject("Partner pickup").AddComponent<OrchardTruck>();
            t.enabled=false;
            t.transform.SetParent(parent,false);
            t.Build(false,blue);
            t.shell=t.GetComponent<BoxCollider>();
            t.cutter=t.gameObject.AddComponent<TruckCutter>();
            t.cutter.Build();
            t.tailpipe=EngineSmoke.Fit(t.transform,new(-2.72f,.391f,.70f),new(-1,.16f,0),false);
            return t;
        }
        internal void Mirror(Vector3 p,Quaternion q,int level,int tires,bool driving,bool cutting,float blend)
        {
            Vector3 old=transform.position;
            // Snap barn trips on the remote farm instead of crossing the intervening rows.
            if((p-old).sqrMagnitude>64)blend=1;
            transform.SetPositionAndRotation(Vector3.Lerp(old,p,blend),Quaternion.Slerp(transform.rotation,q,blend));
            float travel=blend>=1?0:Vector3.Dot(transform.position-old,transform.right);
            foreach(var wheel in wheels)wheel.Rotate(0,0,-travel/.49f*Mathf.Rad2Deg);
            cutter.Equip(level);
            cutter.FitTires(tires,wheels);
            cutter.Animate(cutting && driving,travel);
            tailpipe.SetLoad(driving,travel/Mathf.Max(.001f,Time.unscaledDeltaTime));
        }
        internal static OrchardTruck Customer(Transform parent,bool blue)
        {
            var t=new GameObject("Farm stand customer").AddComponent<OrchardTruck>();
            t.enabled=false;
            t.transform.SetParent(parent,false);
            t.Build(true,blue);
            t.GetComponent<BoxCollider>().enabled=true;
            return t;
        }
        internal Transform driverSeat;
        Material truckPaint,driverShirt,driverSkin,driverCap;
        internal void DressDriver(Color paint,Color shirt,Color skin,Color cap)
        {
            truckPaint.color=paint;
            driverShirt.color=shirt;
            driverSkin.color=skin;
            driverCap.color=cap;
        }
        internal void DriveRoute(Vector3 at,float yaw,float distance)
        {
            transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
            foreach(var hub in wheels)hub.localRotation=Quaternion.Euler(0,0,-distance/.49f*Mathf.Rad2Deg);
        }
        void Build(bool customer=false,bool blue=false)
        {
            var body=gameObject.AddComponent<BoxCollider>();
            body.center=new(0,1,0);body.size=new(5.26f,2,2.25f);
            Material Finish(float r,float g,float b,float metal=0)
            {
                var finish=FarmWorld.Mat(new Color(r,g,b),metal);
                owned.Add(finish);
                return finish;
            }
            var jade=customer && !blue?Finish(.84f,.21f,.047f,.31f):blue?Finish(.062f,.24f,.68f,.34f):Finish(.025f,.33f,.306f,.32f);
            var cream=Finish(.91f,.73f,.47f,.16f);
            var glass=new Material(Resources.Load<Shader>("PickupGlass"));
            owned.Add(glass);
            glass.SetTexture("_Valley",Resources.Load<Texture2D>("Textures/ApricotValley"));
            glass.SetTexture("_Billows",Resources.Load<Texture2D>("Textures/SunsetBillows"));
            var rubber=Finish(.058f,.052f,.077f);
            var chrome=Finish(.68f,.73f,.76f,.62f);
            var steel=Finish(.29f,.255f,.208f,.57f);
            var amber=Finish(.93f,.265f,.015f);
            var lamp=Finish(1,.82f,.48f);
            lamp.EnableKeyword("_EMISSION");lamp.SetColor("_EmissionColor",new Color(.95f,.47f,.09f));

            Shell(transform,"Enamel chassis",jade,
                new(.35f,-2.32f,2.35f,.88f,.19f),new(.51f,-2.52f,2.56f,1.01f,.24f),
                new(.88f,-2.52f,2.56f,1.027f,.24f));
            Shell(transform,"Curved hood",jade,
                new(.79f,-.52f,2.57f,1.023f,.24f),new(1.18f,-.52f,2.51f,.995f,.25f),
                new(1.34f,-.49f,2.34f,.95f,.29f),new(1.39f,-.46f,2.11f,.84f,.26f));
            Cabin(cream,rubber,chrome,Finish(.53f,.205f,.067f));
            Shell(transform,"Cab windows",glass,
                new(1.32f,-.52f,1.2f,.96f,.21f),new(2.1f,-.45f,.73f,.827f,.22f));
            Shell(transform,"Ivory roof",cream,
                new(2.045f,-.53f,.82f,.896f,.23f),new(2.16f,-.49f,.77f,.858f,.24f),
                new(2.233f,-.34f,.65f,.731f,.27f));
            RoundedPart(transform,"Tailgate",new(-2.44f,1.06f,0),new(.16f,.6f,1.96f),jade);
            RoundedPart(transform,"Tailgate latch",new(-2.54f,1.16f,0),new(.065f,.074f,.34f),chrome);
            for(int j=-4;j<=4;j++)
                RoundedPart(transform,"Bed plank",new(-1.46f,.914f,j*.191f),new(1.85f,.08f,.18f),rubber);
            RoundedPart(transform,"Grille",new(2.562f,.909f,0),new(.096f,.556f,1.78f),rubber);
            for(int j=-2;j<=2;j++)
                RoundedPart(transform,"Chrome slat",new(2.63f,.926f+j*.088f,0),new(.047f,.031f,1.02f),chrome);
            RoundedPart(transform,"Bonnet strip",new(1.73f,1.395f,0),new(1.12f,.022f,.048f),chrome);
            RoundedPart(transform,"Bumper",new(2.57f,.536f,0),new(.19f,.171f,2.08f),chrome);

            var tire=ProceduralArt.BuildLatheMesh("Rounded tire",new Vector2[]{
                new(.26f,-.15f),new(.41f,-.154f),new(.475f,-.129f),new(.49f,-.077f),
                new(.49f,.077f),new(.475f,.129f),new(.41f,.154f),new(.286f,.155f),new(.256f,.14f)},36);
            var arch=Fender();
            var trim=ProceduralArt.BuildLatheMesh("Whitewall",new Vector2[]{
                new(.408f,.151f),new(.399f,.16f),new(.322f,.162f),new(.304f,.157f)},56);
            var rim=ProceduralArt.BuildLatheMesh("Recessed rim",new Vector2[]{
                new(.316f,.148f),new(.312f,.177f),new(.299f,.187f),new(.281f,.178f),
                new(.267f,.132f),new(.239f,.123f),new(.181f,.144f),new(.154f,.167f),new(.001f,.167f)},56);
            var bead=ProceduralArt.BuildLatheMesh("Brightwork",new Vector2[]{
                new(.316f,.176f),new(.313f,.187f),new(.303f,.192f),new(.294f,.184f)},56);
            var cap=ProceduralArt.BuildLatheMesh("Dished hub",new Vector2[]{
                new(.165f,.151f),new(.158f,.174f),new(.142f,.184f),new(.116f,.178f),
                new(.088f,.203f),new(.06f,.215f),new(.001f,.217f)},40);
            owned.AddRange(new Object[]{tire,arch,trim,rim,bead,cap});
            foreach(int side in new[]{-1,1})
            {
                RoundedPart(transform,"Cargo wall",new(-1.49f,1.06f,side*.966f),new(2.02f,.56f,.127f),jade);
                RoundedPart(transform,"Bed lip",new(-1.49f,1.34f,side*.966f),new(2.1f,.078f,.19f),chrome);
                RoundedPart(transform,"Coach line",new(-.16f,1.162f,side*1.026f),new(4.56f,.099f,.04f),cream);
                foreach(float x in new[]{-.41f,.989f})
                {
                    RoundedPart(transform,"Door reveal",new(x,.811f,side*1.029f),new(.014f,.599f,.008f),rubber);
                    RoundedPart(transform,"Window gasket",new(x,1.256f,side*1.009f),new(.014f,.101f,.013f),rubber);
                }
                RoundedPart(transform,"Sill trim",new(.285f,.496f,side*1.016f),new(1.41f,.028f,.031f),chrome);
                RoundedPart(transform,"Door recess",new(-.14f,1.236f,side*1.031f),new(.274f,.081f,.036f),rubber);
                RoundedPart(transform,"Door handle",new(-.14f,1.237f,side*1.061f),new(.22f,.05f,.044f),chrome);
                RoundedPart(transform,"Running board",new(0,.41f,side*1.11f),new(2.16f,.098f,.24f),rubber);
                RoundedPart(transform,"Mirror stalk",new(.91f,1.41f,side*1.065f),new(.054f,.066f,.34f),chrome);
                PrimitivePart(transform,PrimitiveType.Sphere,"Mirror",new(.91f,1.466f,side*1.23f),new(.111f,.189f,.255f),jade);
                foreach(float x in new[]{-.399f,1.1f})
                {
                    var a=new Vector3(x,1.297f,side*.928f);
                    var b=new Vector3(x>0?.623f:-.359f,2.09f,side*.805f);
                    RoundedPart(transform,"Cab pillar",(a+b)/2,new(x>0?.097f:.236f,(b-a).magnitude,.135f),cream)
                        .localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                }
                float z=side*.714f;
                PrimitivePart(transform,PrimitiveType.Sphere,"Headlamp bezel",new(2.556f,1.023f,z),new(.28f,.413f,.413f),chrome);
                PrimitivePart(transform,PrimitiveType.Sphere,"Sealed beam",new(2.643f,1.023f,z),new(.169f,.321f,.321f),lamp);
                RoundedPart(transform,"Turn signal",new(2.605f,.744f,z),new(.078f,.102f,.232f),amber);
                RoundedPart(transform,"Tail light",new(-2.51f,1.012f,side*.866f),new(.086f,.285f,.154f),amber);

                foreach(float axle in new[]{-1.67f,1.695f})
                {
                    var center=new Vector3(axle,.49f,side*1.026f);
                    var hub=new GameObject("Axle").transform;
                    hub.SetParent(transform,false);
                    hub.localPosition=center;
                    wheels.Add(hub);
                    var wheel=new GameObject("Tire",typeof(MeshFilter),typeof(MeshRenderer));
                    wheel.transform.SetParent(hub,false);
                    wheel.transform.localPosition=Vector3.zero;
                    wheel.transform.localRotation=Quaternion.Euler(90,0,0);
                    wheel.GetComponent<MeshFilter>().sharedMesh=tire;
                    wheel.GetComponent<MeshRenderer>().sharedMaterial=rubber;
                    void Fitting(Mesh shape,Material mat,bool radial=true)
                    {
                        var part=new GameObject(shape.name,typeof(MeshFilter),typeof(MeshRenderer));
                        part.transform.SetParent(radial?hub:transform,false);
                        part.transform.localPosition=radial?Vector3.zero:center;
                        part.transform.localRotation=radial ? Quaternion.Euler(90*side,0,0)
                            : Quaternion.Euler(0,side==1?0:180,0);
                        part.GetComponent<MeshFilter>().sharedMesh=shape;
                        part.GetComponent<MeshRenderer>().sharedMaterial=mat;
                    }
                    Fitting(arch,jade,false);
                    Fitting(trim,cream);
                    Fitting(rim,jade);
                    Fitting(bead,chrome);
                    Fitting(cap,chrome);
                    for(int j=0;j<10;j++)
                    {
                        float a=j*Mathf.PI/5;
                        Vector3 axis=new(Mathf.Cos(a),Mathf.Sin(a),0);
                        var vent=center+axis*.221f+Vector3.forward*(side*.132f);
                        RoundedPart(hub,"Rim vent",vent-center,new(.049f,.076f,.022f),rubber)
                            .localRotation=Quaternion.Euler(0,0,j*36);
                        if(j%2==0)
                        {
                            var bolt=center+axis*.119f+Vector3.forward*(side*.184f);
                            RoundedPart(hub,"Lug",bolt-center,new(.028f,.028f,.03f),steel)
                                .localRotation=Quaternion.Euler(0,0,j*36);
                        }
                    }
                }
            }
            var exhaustTip=ProceduralArt.BuildLatheMesh("Exhaust tip",new Vector2[]{
                new(.071f,-.24f),new(.071f,.21f),new(.067f,.23f),new(.052f,.23f),new(.052f,-.24f)},28);
            owned.Add(exhaustTip);
            var pipe=new GameObject("Chrome exhaust tip",typeof(MeshFilter),typeof(MeshRenderer));
            pipe.transform.SetParent(transform,false);
            pipe.transform.localPosition=new(-2.48f,.391f,.70f);
            pipe.transform.localRotation=Quaternion.Euler(0,0,90);
            pipe.GetComponent<MeshFilter>().sharedMesh=exhaustTip;
            pipe.GetComponent<MeshRenderer>().sharedMaterial=chrome;
            PrimitivePart(transform,PrimitiveType.Sphere,"Tailpipe lining",new(-2.664f,.391f,.70f),new(.048f,.114f,.114f),rubber);
            if(customer)
            {
                driverSeat=new GameObject("Seat").transform;
                driverSeat.SetParent(transform,false);
                var skin=driverSkin=Finish(.66f,.341f,.21f);
                truckPaint=jade;
                driverShirt=Finish(.33f,.44f,.55f);
                driverCap=Finish(.33f,.44f,.55f);
                RoundedPart(driverSeat,"Driver",new(.083f,1.56f,.36f),new(.33f,.48f,.41f),driverShirt);
                PrimitivePart(driverSeat,PrimitiveType.Sphere,"Driver",new(.13f,1.841f,.36f),new(.294f,.348f,.27f),skin);
                PrimitivePart(driverSeat,PrimitiveType.Sphere,"Cap",new(.13f,1.966f,.36f),new(.32f,.16f,.31f),driverCap);
                RoundedPart(driverSeat,"Visor",new(.30f,1.933f,.36f),new(.18f,.03f,.24f),driverCap);
            }
            foreach(var hub in wheels) Batch(hub);
            Batch(transform);
        }

        void Batch(Transform parent)
        {
            var parts=new Dictionary<Material,List<CombineInstance>>();
            foreach(var filter in parent.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.transform.parent!=parent) continue;
                var mesh=filter.sharedMesh;
                if(!mesh.isReadable) continue;
                var mat=filter.GetComponent<Renderer>().sharedMaterial;
                if(!parts.TryGetValue(mat,out var group)) parts[mat]=group=new();
                group.Add(new CombineInstance {mesh=mesh,transform=parent.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                if(filter.name=="Enamel chassis" || filter.name=="Curved hood" || filter.name=="Cab windows" || filter.name=="Ivory roof")
                    owned.Add(mesh);
                filter.gameObject.SetActive(false);
                Destroy(filter.gameObject);
            }
            foreach(var pair in parts)
            {
                var mesh=new Mesh {name="Pickup finish"};
                mesh.CombineMeshes(pair.Value.ToArray());
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                var part=new GameObject("Truck finish",typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(parent,false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }

        void OnDestroy()
        {
            foreach(var asset in owned) Destroy(asset);
        }
    }
}

