using System.Collections.Generic;
using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class TractorCoachwork : MonoBehaviour
    {
        static Mesh tyre, tread, rim, hub;

        static Transform Part(Transform parent, string name, Mesh mesh, Material material, Vector3 pos, Vector3 scale)
        {
            GameObject part = new(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pos;
            part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        static Mesh Chevron()
        {
            var parts = new List<CombineInstance>();
            for (int i = 0; i < 20; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion rotation = Quaternion.Euler(i * 18f + side * 2, 0, 0);
                parts.Add(new CombineInstance {
                    mesh = ProceduralArt.RoundedBoxMesh,
                    transform = Matrix4x4.TRS(rotation * new Vector3(side * .127f,.944f,0),
                        rotation * Quaternion.Euler(0, side * 34, 0), new Vector3(.32f,.092f,.105f))
                });
            }
            Mesh mesh = new() { name = "V tread" };
            mesh.CombineMeshes(parts.ToArray());
            return mesh;
        }

        readonly List<Object> owned=new();

        public static Transform[] Fit(Transform body, Material paint,bool loader=false)
        {
            return body.gameObject.AddComponent<TractorCoachwork>().Assemble(paint,loader);
        }

        Material Paint(float r,float g,float b,float metal=0)
        {
            var mat=FarmWorld.Mat(new Color(r,g,b),metal);
            owned.Add(mat);
            return mat;
        }

        void Batch(Transform group)
        {
            var batches=new Dictionary<Material,List<CombineInstance>>();
            foreach(var part in group.GetComponentsInChildren<MeshFilter>())
            {
                if(!part.sharedMesh.isReadable) continue;
                var finish=part.GetComponent<Renderer>().sharedMaterial;
                if(!batches.TryGetValue(finish,out var list)) batches[finish]=list=new();
                list.Add(new CombineInstance {mesh=part.sharedMesh,transform=group.worldToLocalMatrix*part.transform.localToWorldMatrix});
                part.gameObject.SetActive(false);
                Destroy(part.gameObject);
            }
            foreach(var pair in batches)
            {
                var mesh=new Mesh {name="Tractor casting"};
                mesh.CombineMeshes(pair.Value.ToArray());
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                Part(group,"Tractor finish",mesh,pair.Key,Vector3.zero,Vector3.one);
            }
        }

        void OnDestroy()
        {
            foreach(var item in owned) Destroy(item);
        }

        public static Transform[] FitCombine(Transform frame,int tier,out Transform reel)
        {
            var shop=frame.gameObject.AddComponent<TractorCoachwork>();
            var enamel=shop.Salvage(new Color(.78f,.52f,.186f),.85f);
            enamel.SetColor("_Stripe",new Color(.71f,.58f,.34f));
            var result=shop.Assemble(enamel,false,tier);
            reel=frame.Find("Pickup reel");
            return result;
        }

        Material Salvage(Color paint,float wear)
        {
            var finish=SiloFleet.Enamel(1,wear);
            finish.color=paint;
            finish.SetColor("_Stripe",paint);
            finish.SetFloat("_Antique",.82f);
            finish.SetFloat("_Salvage",1);
            owned.Add(finish);
            return finish;
        }

        void Harvester(int tier,Material yellow,Material dark,Material glass,Material chrome,Material white,Material light)
        {
            var shell=new GameObject("Separator").transform;
            shell.SetParent(transform,false);
            shell.localRotation=Quaternion.Euler(0,-90,0);
            void Cast(Material m,params Ring[] rings)=>owned.Add(Shell(shell,"Pressing",m,rings));
            Cast(dark,new(.74f,-2.6f,2,.81f,.22f),new(1.48f,-2.86f,2.12f,1,.27f));
            Cast(yellow,new(1.42f,-2.8f,1.83f,1.1f,.24f),new(2.24f,-3,1.82f,1.38f,.26f),new(2.99f,-2.8f,.43f,1.34f,.24f));
            Cast(dark,new(2.99f,-2.32f,.24f,1.18f,.14f),new(3.63f,-2.65f,.31f,1.47f,.17f));
            Cast(yellow,new(3.6f,-2.66f,.32f,1.48f,.17f),new(3.72f,-2.66f,.32f,1.48f,.17f));
            Cast(glass,new(2.06f,.33f,2.1f,1.14f,.24f),new(3.63f,.28f,2.42f,1.24f,.29f));
            Cast(white,new(3.62f,.14f,2.53f,1.33f,.28f),new(3.81f,.25f,2.4f,1.27f,.25f));
            void Bar(Material m,Vector3 p,Vector3 size,float angle=0)=>RoundedPart(shell,"Trim",p,size,m).localRotation=Quaternion.Euler(0,0,angle);
            float half=3.1f+.68f*tier;
            Bar(dark,new(2.96f,.44f,0),new(1.93f,.25f,2*half));
            Bar(yellow,new(2.43f,.8f,0),new(.17f,.84f,2*half));
            Bar(chrome,new(3.95f,.51f,0),new(.18f,.09f,2*half));
            for(float x=-half+.14f;x<half;x+=.23f)
                Bar(dark,new(4.02f,.51f,x),new(.33f,.071f,.082f),-8);
            Bar(dark,new(2.33f,3.49f,0),new(.078f,.085f,2.09f));
            Bar(dark,new(2.28f,2.855f,0),new(.081f,1.53f,.054f),-11);
            Bar(chrome,new(2.33f,2.64f,.43f),new(.042f,.061f,.884f));
            Bar(dark,new(-1.6f,3.46f,1.15f),new(.18f,1.32f,.18f));
            Bar(chrome,new(-1.6f,4.03f,1.15f),new(.21f,.12f,.21f));
            Bar(white,new(-1,2.85f,-1.64f),new(4.92f,.32f,.32f));
            Bar(dark,new(-3.51f,2.59f,-1.64f),new(.38f,.83f,.41f),-25);
            foreach(int side in new[]{-1,1})
            {
                // Repaired access panel, rivet heads and rolled lower sill.
                Bar(dark,new(-1.45f,1.975f,1.31f*side),new(1.36f,.51f,.058f));
                Bar(yellow,new(-1.45f,1.975f,1.345f*side),new(1.309f,.46f,.042f));
                for(int k=0;k<5;k++)
                foreach(float y in new[]{1.798f,2.15f})
                    Bar(chrome,new(-2.03f+.29f*k,y,1.383f*side),Vector3.one*.044f);
                Bar(dark,new(-1.45f,2.064f,1.385f*side),new(.28f,.051f,.052f));
                Bar(chrome,new(-1.36f,1.59f,1.177f*side),new(2.77f,.075f,.09f));
                Bar(yellow,new(3.18f,.89f,half*side),new(2.56f,.56f,.19f),-17);
                Bar(dark,new(2.14f,2.9f,side*1.05f),new(.11f,1.7f,.1f),-11);
                Bar(dark,new(1.29f,3.037f,side*1.237f),new(.1f,1.17f,.1f));
                Bar(chrome,new(2.14f,3.47f,side*1.46f),new(.066f,.066f,.74f));
                Bar(dark,new(2.19f,3.27f,side*1.8f),new(.117f,.44f,.22f));
                Bar(light,new(2.5f,3.65f,side*.78f),new(.13f,.15f,.51f));
                Bar(white,new(-1.2f,2.32f,1.374f*side),new(3.05f,.125f,.056f));
                for(int j=0;j<9;j++)Bar(dark,new(-2.57f+j*.134f,2.64f,1.36f*side),new(.07f,.36f,.06f),-14);
            }
            for(int j=0;j<7;j++)Bar(chrome,new(.13f,.43f+j*.29f,1.48f),new(.61f,.06f,.29f));
            for(int j=1;j<=tier;j++)
                foreach(int side in new[]{-1,1})Bar(white,new(-.18f-.21f*j,2.64f,side*1.367f),new(.089f,.33f,.073f),-21);
            if(tier>=3)
            {
                var blower=ProceduralArt.BuildLatheMesh("Turbo separator",new Vector2[]{new(.32f,0),new(.34f,.072f),new(.26f,.14f),new(.24f,.49f),new(.31f,.51f),new(.34f,.57f),new(0,.66f)},32);
                owned.Add(blower);FarmCraft.Mount(transform,blower,chrome,new(.69f,3.71f,-1.65f));
            }
            if(tier==4)for(int j=-4;j<=4;j++)Bar(light,new(2.17f,3.893f,.234f*j),new(.231f,.164f,.19f));
            var tubing=new FarmCraft();
            for(int sign=-1;sign<=1;sign+=2)
            {
                int s=sign;
                tubing.Tube(16,t=>new Vector3(s*1.59f,2.05f+.39f*Mathf.Sin(3.14159f*t),1.82f*t+.24f),.041f,Vector3.right);
                tubing.Tube(20,t=>new Vector3(s*1.3f,1.32f+.7f*t,2.31f+.78f*t*t),.062f,Vector3.right);
            }
            var rails=tubing.Bake("Safety rails");owned.Add(rails);FarmCraft.Mount(transform,rails,chrome,default);
            var screw=FarmCraft.Auger(half);owned.Add(screw);
            FarmCraft.Mount(transform,screw,dark,new(0,.884f,2.836f));
            Batch(shell);
            var rotor=new GameObject("Pickup reel").transform;
            rotor.SetParent(transform,false);
            rotor.localPosition=new(0,1.16f,3.775f);
            RoundedPart(rotor,"Hub",Vector3.zero,new(2*half,.22f,.22f),yellow);
            for(int j=0;j<6;j++)
            {
                var q=Quaternion.Euler(60*j,0,0);
                RoundedPart(rotor,"Slat",q*(Vector3.up*.59f),new(2*half,.09f,.09f),dark).localRotation=q;
                for(int i=-2;i<=2;i++)
                    RoundedPart(rotor,"Spoke",q*new Vector3(i*(half-.18f)*.5f,.31f,0),new(.076f,.63f,.073f),yellow).localRotation=q;
                for(float x=-half+.2f;x<half;x+=.39f)
                    RoundedPart(rotor,"Finger",q*new Vector3(x,.68f,0),new(.03f,.23f,.04f),chrome).localRotation=q;
            }
            Batch(rotor);
        }

        Transform[] Assemble(Material paint,bool loader,int tier=0)
        {
            if (!tyre)
            {
                tyre = ProceduralArt.BuildLatheMesh("Pneumatic tyre", new Vector2[] {
                    new(.42f,-.23f),new(.53f,-.28f),new(.73f,-.29f),new(.85f,-.26f),
                    new(.92f,-.19f),new(.95f,0),new(.92f,.19f),new(.85f,.26f),
                    new(.73f,.29f),new(.53f,.28f),new(.42f,.23f),new(.42f,-.23f)},48);
                rim = ProceduralArt.BuildLatheMesh("Dished rim",new Vector2[] {
                    new(0,-.24f),new(.26f,-.22f),new(.41f,-.29f),new(.47f,-.29f),
                    new(.48f,-.24f),new(.48f,.24f),new(.47f,.29f),new(.41f,.29f),
                    new(.26f,.22f),new(0,.24f)},40);
                hub = ProceduralArt.BuildLatheMesh("Axle cap",new Vector2[] {
                    new(0,-.32f),new(.15f,-.32f),new(.19f,-.29f),new(.19f,.29f),
                    new(.15f,.32f),new(0,.32f)},24);
                tread = Chevron();
            }
            var rubber=Paint(.056f,.046f,.066f);
            var cream=tier>0?Salvage(new Color(.69f,.595f,.411f),.61f):Paint(.925f,.78f,.522f,.19f);
            var iron=tier>0?Salvage(new Color(.192f,.198f,.171f),.73f):Paint(.104f,.126f,.145f,.28f);
            var silver=tier>0?Paint(.355f,.309f,.244f,.38f):Paint(.586f,.676f,.684f,.63f);
            var glass=Paint(.061f,.194f,.263f,.46f);
            var lamp=Paint(1,.792f,.428f);
            lamp.EnableKeyword("_EMISSION"); lamp.SetColor("_EmissionColor",new Color(1.44f,.71f,.231f));
            var marker=Paint(.94f,.209f,.025f,.11f);
            var wheels = new List<Transform>();
            foreach (bool rear in new[] { true, false })
            for (int side = -1; side <= 1; side += 2)
            {
                float radius = rear ? .87f : .565f;
                if(tier>0)radius=rear?.72f:1.02f;
                Transform axle = new GameObject("Axle").transform;
                axle.SetParent(transform,false);
                axle.localPosition = new Vector3(side * (rear ? .956f : .867f), radius, rear ? -.77f : 1.485f);
                if(tier>0)axle.localPosition=new(side*1.23f,radius,rear?-1.88f:1.14f);
                axle.localScale = Vector3.one * radius;
                wheels.Add(axle);
                Part(axle,"Tread",tread,rubber,Vector3.zero,Vector3.one);
                foreach (var mesh in new[] { tyre, rim, hub })
                    Part(axle,mesh.name,mesh,mesh == tyre ? rubber : mesh == rim ? cream : paint,
                        Vector3.zero,Vector3.one).localRotation = Quaternion.Euler(0,0,90);
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI/4;
                    var p=new Vector3(side*.276f,.31f*Mathf.Sin(a),.31f*Mathf.Cos(a));
                    RoundedPart(axle,"Wheel nut",p,new(.092f,.067f,.067f),iron).localRotation=Quaternion.Euler(j*45,0,0);
                }
                Batch(axle);
            }

            if(tier>0){Harvester(tier,paint,iron,glass,silver,cream,lamp);return wheels.ToArray();}
            // Coachwork profiles run rear to front on X. The tractor drives along +Z.
            var body=new GameObject("Castings").transform;
            body.SetParent(transform,false);
            body.localRotation=Quaternion.Euler(0,-90,0);
            void Cast(string label,Material finish,params Ring[] rings) => owned.Add(Shell(body,label,finish,rings));
            Transform Box(string label,Material mat,Vector3 p,Vector3 size,float roll=0)
            {
                var part=RoundedPart(body,label,p,size,mat);
                part.localRotation=Quaternion.Euler(0,0,roll);
                return part;
            }
            void Rod(string label,Material mat,Vector3 a,Vector3 b,float diameter)
            {
                var part=PrimitivePart(body,PrimitiveType.Cylinder,label,(a+b)/2,new(diameter,(b-a).magnitude*.5f,diameter),mat);
                part.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            }
            Box("Chassis",iron,new(0,.71f,0),new(4.04f,.42f,1.23f));
            Rod("Rear drive",iron,new(-.77f,.87f,-1),new(-.77f,.87f,1),.279f);
            Rod("Steering axle",iron,new(1.485f,.565f,-.84f),new(1.485f,.565f,.84f),.176f);
            Cast("Engine block",iron,new(.66f,-.26f,2.11f,.49f,.15f),new(1.27f,-.24f,2.19f,.638f,.158f));
            Cast("Bonnet",paint,new(1.134f,.12f,2.25f,.711f,.22f),new(1.37f,.12f,2.28f,.732f,.235f),
                new(1.69f,.18f,2.235f,.716f,.23f),new(1.825f,.182f,2.091f,.615f,.227f),new(1.87f,.253f,1.947f,.49f,.19f));
            Cast("Cab sill",paint,new(.9f,-1.67f,.31f,.667f,.14f),new(1.826f,-1.628f,.346f,.827f,.183f));
            Cast("Safety glass",glass,new(1.793f,-1.63f,.325f,.832f,.157f),new(3.055f,-1.533f,.104f,.773f,.129f));
            Cast("Cab seal",iron,new(3.01f,-1.58f,.15f,.812f,.182f),new(3.119f,-1.65f,.234f,.875f,.21f));
            Cast("Visor",cream,new(3.101f,-1.738f,.337f,.961f,.237f),new(3.223f,-1.723f,.344f,.981f,.211f));
            Cast("Canopy",paint,new(3.21f,-1.71f,.337f,.96f,.202f),new(3.329f,-1.596f,.22f,.857f,.251f),
                new(3.365f,-1.4f,.066f,.69f,.18f));
            Box("Radiator shell",iron,new(2.245f,1.338f,0),new(.148f,.695f,.859f));
            for(int i=-5;i<=5;i++)
                Box("Polished grille",silver,new(2.332f,1.332f,i*.066f),new(.033f,.54f,.029f));
            Box("Bumper",iron,new(2.245f,.834f,0),new(.298f,.22f,1.429f));
            for(int i=-2;i<=2;i++) Box("Nose weight",rubber,new(2.384f,.78f,i*.136f),new(.28f,.324f,.118f));
            Rod("Stack",iron,new(.724f,1.729f,.47f),new(.724f,2.847f,.47f),.118f);
            Rod("Chrome heat shield",silver,new(.724f,1.854f,.47f),new(.724f,2.44f,.47f),.172f);
            Rod("Outlet",iron,new(.724f,2.825f,.47f),new(.612f,2.968f,.47f),.117f);
            for(int i=0;i<4;i++)
                Rod("Shield groove",iron,new(.724f,2.047f+i*.074f,.47f),new(.724f,2.07f+i*.074f,.47f),.177f);
            Box("Wiper blade",iron,new(.251f,2.253f,0),new(.06f,.045f,1.096f)).localRotation=Quaternion.Euler(16,0,9);
            Rod("Wiper arm",iron,new(.33f,1.892f,.29f),new(.257f,2.252f,0),.036f);
            Rod("Beacon mount",iron,new(-1.23f,3.265f,-.544f),new(-1.23f,3.416f,-.544f),.215f);
            PrimitivePart(body,PrimitiveType.Sphere,"Amber beacon",new(-1.23f,3.468f,-.544f),new(.194f,.28f,.194f),marker);

            foreach(int side in new[]{-1,1})
            {
                float s=side;
                Rod("Front pillar",iron,new(.269f,1.786f,s*.769f),new(.073f,3.071f,s*.737f),.129f);
                Rod("Rear pillar",iron,new(-1.58f,1.788f,s*.767f),new(-1.47f,3.071f,s*.74f),.121f);
                Box("Door edge",iron,new(-1.053f,2.423f,s*.803f),new(.078f,1.257f,.069f));
                Box("Door rail",iron,new(-.633f,1.849f,s*.847f),new(1.662f,.078f,.076f));
                Box("Latch",silver,new(-.843f,1.969f,s*.847f),new(.19f,.05f,.06f));
                Rod("Mirror stalk",iron,new(.083f,2.903f,s*.73f),new(.31f,2.975f,s*1.113f),.041f);
                Box("Wing mirror",iron,new(.311f,2.858f,s*1.152f),new(.107f,.356f,.229f),-9);
                Box("Cab light",iron,new(.346f,3.141f,s*.573f),new(.093f,.152f,.347f));
                Box("Flood lens",lamp,new(.404f,3.146f,s*.573f),new(.035f,.084f,.271f));
                Box("Headlamp",iron,new(2.207f,1.495f,s*.533f),new(.17f,.264f,.282f));
                PrimitivePart(body,PrimitiveType.Sphere,"Fresnel lens",new(2.288f,1.501f,s*.531f),new(.097f,.201f,.206f),lamp);
                Box("Side stripe",cream,new(1.243f,1.595f,s*.724f),new(1.519f,.049f,.043f));
                for(int i=0;i<9;i++)
                    Box("Louvre",iron,new(1.237f+i*.089f,1.388f,s*.727f),new(.045f,.225f,.034f),-17);
                for(int i=0;i<3;i++)
                {
                    Box("Access step",iron,new(.516f,.438f+i*.237f,s*(1.009f-i*.068f)),new(.489f,.063f,.263f));
                    Box("Step trim",cream,new(.516f,.452f+i*.237f,s*(1.132f-i*.068f)),new(.49f,.036f,.042f));
                }
                Rod("Step support",iron,new(.31f,.421f,s*.988f),new(.31f,1.29f,s*.702f),.075f);
                Rod("Rear light",marker,new(-1.596f,1.55f,s*.94f),new(-1.673f,1.55f,s*.94f),.126f);
                for(int j=-5;j<=5;j++)
                {
                    float a=j*.182f;
                    Box("Arched mudguard",paint,new(-.77f+Mathf.Sin(a)*.986f,.87f+Mathf.Cos(a)*.986f,s*.986f),
                        new(.223f,.087f,.589f),-a*Mathf.Rad2Deg);
                }
                if(loader)
                {
                    Box("Loader bracket",iron,new(.122f,1.355f,s*.871f),new(.247f,.785f,.166f));
                    Box("Hydraulic boom",paint,new(1.436f,1.167f,s*.906f),new(3.068f,.176f,.155f),-22);
                    Rod("Lift cylinder",iron,new(.195f,1.023f,s*.984f),new(1.24f,1.303f,s*.984f),.148f);
                    Rod("Lift piston",silver,new(1.238f,1.303f,s*.984f),new(1.64f,1.33f,s*.984f),.079f);
                    Rod("Pivot",cream,new(.125f,1.696f,s*.817f),new(.125f,1.696f,s*1.042f),.183f);
                    Box("Bucket flange",iron,new(3.129f,.389f,s*.989f),new(.706f,.43f,.082f),-21);
                }
            }
            if(loader)
            {
                Box("Scoop",iron,new(2.967f,.446f,0),new(.129f,.779f,2.09f),-14);
                Box("Wear edge",silver,new(3.27f,.116f,0),new(.929f,.09f,2.09f),-5);
                for(int i=-4;i<=4;i++)
                    Box("Bucket tooth",iron,new(3.725f,.072f,i*.239f),new(.25f,.084f,.092f),-9);
            }
            Batch(body);
            return wheels.ToArray();
        }
    }
}
