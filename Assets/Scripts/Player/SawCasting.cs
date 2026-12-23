using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    internal sealed partial class ChainSaw
    {
        readonly List<Mesh> owned=new();
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        internal static Material Finish(Color tint,int type)
        {
            var m=new Material(Resources.Load<Shader>("OrchardFinish")){color=tint};
            string map=type switch {1=>"SaddleLeather",2=>"OrchardSteel",3=>"RollerBrass",_=>"HarvestEnamel"};
            m.mainTexture=Resources.Load<Texture2D>("Textures/Generated/"+map);
            m.SetFloat("_Type",type);
            return m;
        }

        // Bake fixed parts by finish while retaining live tier paint.
        void Batch(Transform parent)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var part in parent.GetComponentsInChildren<MeshFilter>(true))
            {
                var finish=part.GetComponent<Renderer>().sharedMaterial;
                if(!groups.TryGetValue(finish,out var pieces))groups[finish]=pieces=new();
                pieces.Add(new CombineInstance{mesh=part.sharedMesh,transform=parent.worldToLocalMatrix*part.transform.localToWorldMatrix});
                part.gameObject.SetActive(false);
                Object.Destroy(part.gameObject);
            }
            foreach(var group in groups)
            {
                var mesh=new Mesh{name="Orchard casting",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray());
                mesh.RecalculateTangents();
                owned.Add(mesh);
                FarmCraft.Mount(parent,mesh,group.Key,default);
            }
        }
        void Disc(Transform parent,Vector3 pos,float radius,float width,Material finish)
        {
            PrimitivePart(parent,PrimitiveType.Cylinder,"Turned face",pos,
                new(2*radius,width/2,2*radius),finish).localRotation=Quaternion.Euler(0,0,90);
        }
        void Tube(Transform parent,string name,Material finish,float radius,Vector3 guide,params Vector3[] path)
        {
            // Spline handles use rounded corners through the grip anchors.
            var craft=new FarmCraft();
            Vector3 At(int i)=>path[Clamp(i,0,path.Length-1)];
            craft.Tube((path.Length-1)*9,u=>{
                float v=u*(path.Length-1);
                int i=Min((int)v,path.Length-2);
                float t=v-i;
                Vector3 a=At(i-1),b=At(i),c=At(i+1),d=At(i+2);
                return b+.5f*t*((c-a)+t*((2*a-5*b+4*c-d)+t*(3*(b-c)+d-a)));
            },radius,guide,12);
            var mesh=craft.Bake(name);
            owned.Add(mesh);
            FarmCraft.Mount(parent,mesh,finish,default);
        }
        void Engine()
        {
            owned.Add(Shell(Root,"Crankcase",paint,
                new(-.096f,-.089f,.089f,.117f,.03f),new(-.088f,-.113f,.113f,.139f,.041f),
                new(-.059f,-.126f,.126f,.158f,.045f),new(.036f,-.125f,.125f,.156f,.046f),
                new(.071f,-.117f,.117f,.149f,.05f),new(.09f,-.098f,.098f,.136f,.046f),
                new(.096f,-.076f,.076f,.108f,.043f)));
            RoundedPart(Root,"Sump",new(0,-.093f,0),new(.196f,.026f,.23f),rubber);
            var cap=Shell(Root,"Intake shroud",rubber,
                new(.084f,-.11f,.11f,.105f,.034f),new(.105f,-.111f,.111f,.104f,.033f),
                new(.123f,-.096f,.096f,.092f,.035f),new(.13f,-.078f,.078f,.078f,.029f));
            owned.Add(cap);
            Root.Find("Intake shroud").localPosition=-.028f*Z;
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=-4;i<=4;i++)
                {
                    float w=.068f-.0013f*i*i;
                    var slat=RoundedPart(Root,"Intake louvre",new(side*(.009f+w/2),.134f-.00009f*i*i,i*.016f-.026f),
                        new(w,.007f,.009f),Abs(i)%3==1?metal:paint);
                    slat.localRotation=Quaternion.Euler(16,side*9,0);
                }
                var axle=X*side;
                var origin=new Vector3(0,-.006f,-.023f);
                Disc(Root,origin+axle*.124f,.087f,.022f,rubber);
                Disc(Root,origin+axle*.137f,.079f,.012f,ivory);
                Disc(Root,origin+axle*.144f,.072f,.009f,rubber);
                Disc(Root,origin+axle*.15f,.034f,.016f,paint);
                Disc(Root,origin+axle*.16f,.021f,.009f,brass);
                Disc(Root,origin+axle*.166f,.01f,.007f,rubber);
                for(int j=0;j<20;j++)
                {
                    var q=Quaternion.Euler(j*18,0,0);
                    RoundedPart(Root,"Recoil vent",origin+axle*.151f+q*Y*.053f,new(.008f,.037f,.006f),
                        j%5==0?brass:paint).localRotation=q*Quaternion.Euler(24,0,0);
                }
                for(int j=0;j<3;j++)
                {
                    var center=new Vector3(side*.126f,.034f-.034f*j,.097f);
                    Disc(Root,center,.013f,.012f,rubber);
                    Disc(Root,center+axle*.008f,.008f,.009f,metal);
                }
                RoundedPart(Root,"Tank stripe",new(side*.124f,.054f,-.018f),new(.007f,.009f,.189f),ivory);
                RoundedPart(Root,"Heel trim",new(side*.057f,.019f,-.157f),new(.065f,.009f,.008f),ivory);
            }
            RoundedPart(Root,"Intake rib",new(0,.134f,-.027f),new(.013f,.008f,.156f),brass);
            for(int s=-1;s<=1;s+=2)
                PrimitivePart(Root,PrimitiveType.Cylinder,"Intake screw",new(0,.139f,-.027f+.057f*s),new(.011f,.003f,.011f),metal);
            Tube(Root,"Top handle",rubber,.021f,Z,new(-.105f,-.061f,.09f),new(-.163f,.018f,.089f),
                new(-.18f,.112f,.084f),new(-.153f,.143f,.084f),new(-.07f,.144f,.084f),
                new(.09f,.144f,.084f),new(.137f,.132f,.084f),new(.147f,.081f,.084f),new(.107f,-.043f,.078f));
            for(int i=0;i<23;i++)
                Disc(Root,new(-.143f+.011f*i,.146f,.084f),.0225f,.003f,i==0||i==22?brass:rubber);
            Tube(Root,"Rear loop",rubber,.024f,X,new(0,.051f,-.12f),new(0,.06f,-.202f),new(0,.059f,-.303f),
                new(0,.029f,-.34f),new(0,-.069f,-.309f),new(0,-.079f,-.241f),new(0,-.069f,-.132f));
            Tube(Root,"Heel bumper",paint,.026f,X,new(0,-.077f,-.297f),new(0,-.079f,-.216f),new(0,-.071f,-.131f));
            RoundedPart(Root,"Trigger",new(0,.031f,-.204f),new(.026f,.017f,.067f),brass).localRotation=Quaternion.Euler(16,0,0);
            for(int i=0;i<12;i++)
                PrimitivePart(Root,PrimitiveType.Cylinder,"Grip rib",new(0,.06f,-.182f-i*.011f),
                    new(.052f,.002f,.052f),i==0?brass:rubber).localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<3;i++)
                PrimitivePart(Root,PrimitiveType.Cylinder,"Filler cap",new(.068f,.065f+i*.013f,-.124f),
                    new(.065f-i*.006f,.008f,.065f-i*.006f),i==1?brass:rubber);
            RoundedPart(Root,"Cap fin",new(.068f,.101f,-.124f),new(.044f,.012f,.01f),metal);
            Tube(Root,"Brake hoop",rubber,.012f,Z,new(-.102f,.022f,.112f),new(-.104f,.148f,.164f),
                new(-.069f,.174f,.167f),new(.081f,.174f,.167f),new(.106f,.142f,.162f),new(.1f,.031f,.11f));
            RoundedPart(Root,"Muffler",new(.122f,.065f,.104f),new(.054f,.054f,.074f),metal);
            Disc(Root,new(.155f,.076f,.105f),.016f,.041f,metal);
            Disc(Root,Outlet,.012f,.003f,rubber);
            RoundedPart(Root,"Brake paddle",new(0,.145f,.161f),new(.197f,.044f,.017f),paint);
            for(int i=-3;i<=3;i++)
                RoundedPart(Root,"Brake vent",new(i*.025f,.146f,.151f),new(.014f,.025f,.004f),rubber)
                    .localRotation=Quaternion.Euler(0,0,-18);
        }
    }
}
