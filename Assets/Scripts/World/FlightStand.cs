using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class FlightStand : MonoBehaviour
    {
        public static readonly Vector3 Site=new(-41.67f,0,-11.45f);
        public static bool Near(Vector3 p)=>(p-Site).sqrMagnitude<5.1f;
        public static readonly string[] Modes={"Double jump","0.75 s boost","1.5 s boost","2.25 s boost","3 s boost"};
        readonly List<Object> owned=new();
        readonly Transform[] lamps=new Transform[5];
        Transform needle;
        int grade = -1;

        // Bake the fixed fittings once. Only the pointer and grade lights move.
        void Batch()
        {
            var groups = new Dictionary<Material,List<CombineInstance>>();
            foreach (var part in GetComponentsInChildren<MeshFilter>())
            {
                var mat = part.GetComponent<Renderer>().sharedMaterial;
                if (!part.sharedMesh.isReadable) continue;
                if (!groups.TryGetValue(mat, out var list)) groups[mat] = list = new();
                list.Add(new CombineInstance { mesh = part.sharedMesh,
                    transform = transform.worldToLocalMatrix * part.transform.localToWorldMatrix });
                part.gameObject.SetActive(false);
                Destroy(part.gameObject);
            }
            foreach (var group in groups)
            {
                var mesh = new Mesh { name = "Flight stand casting", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(group.Value.ToArray());
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                FarmCraft.Mount(transform,mesh,group.Key,default);
            }
        }

        void Start()
        {
            transform.position=Site;
            var orange=SiloFleet.Enamel(2,.37f);var dark=FarmWorld.Mat(new Color(.08f,.117f,.13f),.34f);
            var brass=FarmWorld.Mat(new Color(.98f,.66f,.237f),.58f);
            var metal=FarmWorld.Mat(new Color(.59f,.75f,.76f),.6f);
            var wood=FarmWorld.PbrMat(new Color(1.57f,1.2f,.81f),"farm_wood",0,.011f,Vector2.one);
            owned.AddRange(new[]{orange,dark,metal,brass,wood});
            var box=gameObject.AddComponent<BoxCollider>();
            box.center=new(0,1,0);box.size=new(1.69f,2,.8f);
            RoundedPart(transform,"Plinth",new(0,.37f,0),new(1.82f,.74f,.85f),wood);
            RoundedPart(transform,"Steel rim",new(0,.735f,0),new(1.89f,.083f,.92f),dark);
            var teal=SiloFleet.Enamel(0,.24f);
            var ivory=FarmWorld.Mat(new Color(1,.83f,.51f),.23f);
            owned.Add(teal);owned.Add(ivory);
            Transform Part(string name,Vector3 p,Vector3 size,Material m,float tilt=0)
            {
                var piece=RoundedPart(transform,name,p,size,m);
                piece.localRotation=Quaternion.Euler(0,0,tilt);
                return piece;
            }
            Transform Turn(string name,Vector3 p,Material m,params Vector2[] rings)
            {
                var mesh=ProceduralArt.BuildLatheMesh(name,rings,48);
                owned.Add(mesh);
                return FarmCraft.Mount(transform,mesh,m,p);
            }
            void Collar(Vector3 p,float r,float h,Material finish) =>
                Turn("Coupling",p,finish,new(r*.87f,0),new(r,.007f),new(r,h-.007f),new(r*.87f,h));
            Part("Brass inlay",new(0,.666f,0),new(1.83f,.025f,.86f),brass);
            Part("Catalog rim",new(0,.438f,.433f),new(1.39f,.297f,.06f),brass);
            Part("Catalog face",new(0,.438f,.465f),new(1.35f,.261f,.035f),dark);
            Part("Gauge rail",new(0,.152f,.44f),new(1.14f,.129f,.04f),dark);
            Part("Backrest",new(0,1.42f,-.134f),new(.66f,1.07f,.31f),dark);
            Part("Compressor case",new(0,1.433f,.025f),new(.416f,.95f,.24f),teal);
            Part("Air intake",new(0,1.36f,.148f),new(.233f,.327f,.037f),dark);
            for(int i=0;i<6;i++)
                Part("Cooling vane",new(0,1.231f+i*.05f,.174f),new(.217f,.021f,.054f),metal).localRotation=Quaternion.Euler(-22,0,0);
            var pipes=new FarmCraft();
            var rubber=new FarmCraft();
            rubber.Tube(32,t=>new Vector3(.19f*Cos(PI*t),1.87f+.24f*Sin(PI*t),-.118f),.039f,Vector3.forward,12);
            foreach(int side in new[]{-1,1})
            {
                var p=new Vector3(side*.367f,.807f,0);
                Vector3 At(float y)=>p+Vector3.up*y;
                Part("Edge guard",new(side*.849f,.36f,.413f),new(.078f,.69f,.065f),dark);
                foreach(float y in new[]{.108f,.61f})
                    Part("Stud",new(side*.849f,y,.45f),Vector3.one*.041f,brass);
                Collar(At(-.03f),.254f,.042f,brass);
                Turn("Bell",p,dark,new(.144f,0),new(.201f,0),new(.221f,.032f),new(.181f,.078f),
                    new(.136f,.145f),new(.112f,.212f),new(.117f,.326f),new(.082f,.356f));
                Collar(At(.026f),.224f,.031f,metal);
                for(int i=0;i<5;i++) Collar(At(.154f+i*.032f),.143f-.004f*i,.02f,i==4?brass:metal);
                Turn("Spun pressure tank",p,orange,new(.089f,.29f),new(.154f,.331f),new(.193f,.387f),
                    new(.207f,.46f),new(.207f,.953f),new(.199f,1.007f),new(.169f,1.063f),
                    new(.126f,1.104f),new(.068f,1.125f),new(0,1.128f));
                foreach(float h in new[]{.441f,.897f})
                {
                    Collar(At(h),.216f,.086f,dark);
                    Collar(At(h+.016f),.22f,.052f,metal);
                    Part("Band buckle",At(h+.043f)+Vector3.forward*.219f,new(.114f,.089f,.044f),brass);
                    Part("Buckle insert",At(h+.043f)+Vector3.forward*.244f,new(.065f,.039f,.016f),dark);
                }
                for(int i=0;i<2;i++)
                foreach(int wing in new[]{-1,1})
                    Part("Flight chevron",At(.651f+i*.092f)+new Vector3(wing*.051f,0,.206f),
                        new(.122f,.038f,.021f),ivory,-wing*27);
                Collar(At(1.11f),.073f,.054f,dark);
                Collar(At(1.154f),.054f,.048f,brass);
                pipes.Tube(32,t=>At(1.183f+.126f*Sin(PI*t))+new Vector3(-side*.212f*t,-.128f*t,.05f*t),.022f,Vector3.forward,12);
                rubber.Tube(40,t=>At(.244f+.924f*t)+new Vector3(side*(.34f*Sin(PI*t)+.109f*(1-t)),0,.035f*Sin(PI*t)),.03f,Vector3.forward,12);
                Part("Feed union",At(.259f)+Vector3.right*(side*.136f),new(.099f,.083f,.095f),brass);
                Part("Manifold",At(.293f)+Vector3.right*(-side*.169f),new(.31f,.116f,.136f),teal);
            }
            foreach(var line in new[]{pipes,rubber})
            {
                var mesh=line.Bake("Braided pressure lines");
                owned.Add(mesh);
                FarmCraft.Mount(transform,mesh,line==pipes?brass:dark,default);
            }
            Vector3 dial=new(0,1.715f,.17f);
            Turn("Instrument bezel",dial,brass,new(.149f,-.071f),new(.18f,-.037f),new(.18f,.048f),
                new(.16f,.064f),new(.144f,.064f),new(.14f,.042f)).localRotation=Quaternion.Euler(90,0,0);
            Turn("Gauge face",dial,ivory,new(.144f,.038f),new(.144f,.044f),new(0,.044f)).localRotation=Quaternion.Euler(90,0,0);
            for(int j=-10;j<=10;j++)
            {
                float a=j*11;
                var offset=Quaternion.Euler(0,0,a)*Vector3.up*.112f;
                Part("Graduation",dial+offset+Vector3.forward*.048f,new(.008f,j%4==0?.033f:.019f,.006f),j>6?orange:dark,a);
            }
            Part("Spindle",dial+Vector3.forward*.07f,Vector3.one*.035f,brass);
            Batch();
            needle=new GameObject("Boost rating").transform;
            needle.SetParent(transform,false);
            needle.localPosition=dial+Vector3.forward*.058f;
            RoundedPart(needle,"Pointer",new(0,.048f,0),new(.014f,.115f,.009f),dark);
            for(int j=0;j<5;j++)lamps[j]=Part("Pack grade",new((j-2)*.2f,.152f,.465f),new(.136f,.061f,.047f),brass);
            var text=new GameObject("Flight catalog").AddComponent<TextMesh>();
            text.transform.SetParent(transform,false);text.transform.localPosition=new(0,.442f,.49f);text.transform.localRotation=Quaternion.Euler(0,180,0);
            text.font=Resources.Load<Font>("Fonts/Rye-Regular");var ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=text.font.material.mainTexture};
            owned.Add(ink);text.GetComponent<Renderer>().sharedMaterial=ink;
            text.color=Palette.Cream;text.fontSize=72;text.characterSize=.029f;text.anchor=TextAnchor.MiddleCenter;text.text="F   JETPACK";
        }
        void Update()
        {
            var g=GameManager.Instance;if(!g)return;
            if (grade==g.Data.jetpack) return;
            grade=g.Data.jetpack;
            needle.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-110,110,grade/5f));
            for(int j=0;j<5;j++)lamps[j].gameObject.SetActive(j<grade);
        }
        void OnDestroy(){foreach(var o in owned)Destroy(o);}
    }
}
