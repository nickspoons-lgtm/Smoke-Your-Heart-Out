using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // First-person mechanical press. All distances are in the same local frame as the lever pivot.
    internal sealed class PressView
    {
        const float Bed = -.092f, Header = .482f, Stroke = .316f;
        static readonly Vector3 Pivot = new(.305f,.547f,0);
        static Mesh column, spindle, handle, disc, collar;
        readonly List<Material> finishes = new();
        readonly List<Mesh> batches = new();
        readonly Dictionary<Material,List<CombineInstance>> fixedParts = new();
        readonly Transform plate, needle, ram, lever, puck, amber;
        public Transform Root { get; }
        public Transform Grip { get; }

        Material Finish(Color tint, float metal=0)
        {
            var material = FarmWorld.Mat(tint,metal);
            finishes.Add(material);
            return material;
        }

        static Transform Group(Transform parent, string label, Vector3 position)
        {
            var result = new GameObject(label).transform;
            result.SetParent(parent,false);
            result.localPosition = position;
            return result;
        }

        static Transform Piece(Transform parent, string label, Mesh mesh, Material material, Vector3 pos, Vector3 size)
        {
            var part = Group(parent,label,pos);
            part.localScale = size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        void Cast(Mesh mesh, Material finish, Vector3 pos, Vector3 size, float pitch=0, float roll=0)
        {
            if (!fixedParts.TryGetValue(finish,out var parts)) fixedParts[finish] = parts = new();
            parts.Add(new CombineInstance { mesh=mesh, transform=Matrix4x4.TRS(pos,Quaternion.Euler(pitch,0,roll),size) });
        }

        void Bake()
        {
            foreach (var pair in fixedParts)
            {
                var mesh = new Mesh { name="Press casting " + batches.Count };
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);
                mesh.RecalculateTangents();
                batches.Add(mesh);
                Piece(Root,mesh.name,mesh,pair.Key,Vector3.zero,Vector3.one);
            }
            fixedParts.Clear();
        }

        public PressView(Transform parent)
        {
            Root = Group(parent,"Animated Farm Press",new Vector3(0,-.95f,.86f));
            Root.localScale = Vector3.one*.48f;
            Root.gameObject.SetActive(false);
            if (!column)
            {
                column = ProceduralArt.BuildLatheMesh("Turned uprights",new Vector2[] {
                    new(0,-.15f),new(.068f,-.15f),new(.068f,-.078f),new(.058f,-.055f),
                    new(.043f,-.036f),new(.037f,.018f),new(.037f,.40f),new(.048f,.435f),
                    new(.062f,.448f),new(.062f,.51f),new(0,.51f) },24);
                spindle = ProceduralArt.BuildLatheMesh("Ram",new Vector2[] {
                    new(0,0),new(.069f,0),new(.069f,.072f),new(.054f,.12f),new(.054f,1),new(0,1) },32);
                handle = ProceduralArt.BuildLatheMesh("Turned handle",new Vector2[] {
                    new(0,-.116f),new(.04f,-.116f),new(.046f,-.106f),new(.037f,-.086f),
                    new(.038f,.06f),new(.051f,.09f),new(.045f,.114f),new(.028f,.129f),new(0,.134f) },24);
                disc = ProceduralArt.BuildLatheMesh("Bevelled disc",new Vector2[] {
                    new(0,-.5f),new(.91f,-.5f),new(1,-.37f),new(1,.37f),new(.91f,.5f),new(0,.5f) },36);
                collar = ProceduralArt.BuildLatheMesh("Brass bead",new Vector2[] {
                    new(.81f,-.45f),new(.96f,-.45f),new(1,0),new(.96f,.45f),new(.81f,.45f),
                    new(.76f,0),new(.81f,-.45f) },28);
            }
            Mesh box=ProceduralArt.RoundedBoxMesh;
            var enamel=FarmWorld.PbrMat(Color.white,"equipment_enamel",.18f,.004f,Vector2.one);
            finishes.Add(enamel);
            var iron=Finish(new Color(.078f,.122f,.137f),.28f);
            var chrome=Finish(new Color(.72f,.82f,.84f),.69f);
            var brass=Finish(new Color(1f,.63f,.21f),.49f);
            var paint=Finish(new Color(.79f,.095f,.039f),.18f);
            var ivory=Finish(new Color(1,.92f,.72f));
            var heat=Finish(new Color(.98f,.31f,.04f),.1f);
            heat.EnableKeyword("_EMISSION");
            heat.SetColor("_EmissionColor",new Color(.45f,.073f,.008f));

            Cast(box,iron,new(0,-.207f,0),new(.804f,.079f,.454f));
            Cast(box,enamel,new(0,-.155f,0),new(.78f,.098f,.45f));
            Cast(box,brass,new(0,-.173f,-.224f),new(.706f,.009f,.007f));
            Cast(box,Finish(new Color(.32f,.39f,.41f),.38f),new(0,Bed-.014f,0),new(.481f,.028f,.361f));
            Cast(box,enamel,new(0,.553f,0),new(.782f,.163f,.282f));
            Cast(box,iron,new(0,.48f,0),new(.727f,.029f,.252f));
            Cast(box,brass,new(0,.611f,-.141f),new(.668f,.011f,.009f));
            Cast(disc,enamel,new(0,.438f,0),new(.101f,.109f,.101f));
            Cast(collar,brass,new(0,.391f,0),new(.106f,.028f,.106f));
            for (int side=-1; side<=1; side+=2)
            {
                float x=side*.31f;
                Cast(column,chrome,new(x,0,0),Vector3.one);
                Cast(collar,brass,new(x,-.065f,0),new(.066f,.026f,.066f));
                Cast(collar,brass,new(x,.441f,0),new(.059f,.027f,.059f));
                Cast(disc,iron,new(x,-.252f,0),new(.061f,.045f,.151f));
                Cast(disc,iron,new(x,.55f,-.145f),new(.048f,.027f,.048f),90);
                Cast(disc,brass,new(x,.55f,-.163f),new(.032f,.023f,.032f),90);
                Cast(box,iron,new(x,.55f,-.175f),new(.035f,.007f,.005f),0,side*34);
                for(int i=0;i<3;i++)
                    Cast(box,iron,new(side*(.171f+i*.032f),.547f,-.142f),new(.012f,.066f,.009f),0,-18);
            }

            Vector3 dial = new(0,.615f,-.183f);
            Cast(disc,iron,dial,new(.139f,.088f,.139f),90);
            Cast(collar,brass,dial+Vector3.back*.048f,new(.132f,.036f,.132f),90);
            Cast(disc,ivory,dial+Vector3.back*.049f,new(.112f,.015f,.112f),90);
            for (int i=0;i<=12;i++)
            {
                float angle=118-i*236f/12;
                Vector3 mark=Quaternion.Euler(0,0,angle)*Vector3.up*.085f;
                Cast(box,i<10?iron:paint,dial+mark+Vector3.back*.06f,new(.008f,i%3==0?.032f:.017f,.005f),0,angle);
            }
            needle=Group(Root,"Pressure indicator",dial+Vector3.back*.067f);
            Piece(needle,"Needle",box,paint,new(0,.03f,0),new(.013f,.106f,.009f));
            Cast(disc,iron,dial+Vector3.back*.076f,new(.017f,.014f,.017f),90);
            Bake();

            plate=Group(Root,"Sliding head",Vector3.zero);
            Piece(plate,"Pressure shoe",box,iron,new(0,.014f,0),new(.465f,.071f,.326f));
            Piece(plate,"Heated edge",box,heat,new(0,-.03f,0),new(.47f,.018f,.332f));
            Piece(plate,"Polished contact",box,chrome,new(0,-.0445f,0),new(.46f,.011f,.328f));
            ram=Piece(Root,"Hydraulic ram",spindle,chrome,Vector3.zero,Vector3.one);
            lever=Group(Root,"Lever pivot",Pivot);
            Piece(lever,"Lever arm",disc,chrome,new(0,.224f,0),new(.024f,.445f,.024f));
            Grip=Piece(lever,"Pump handle",handle,paint,new(0,.48f,0),Vector3.one);
            Piece(lever,"Handle ferrule",collar,brass,new(0,.372f,0),new(.048f,.041f,.048f));
            var flower=FarmWorld.PbrMat(new Color(.87f,1,.63f),"plant_bud",0,.005f,Vector2.one);
            finishes.Add(flower);
            puck=Piece(Root,"Pressed flower",disc,flower,Vector3.zero,Vector3.one);
            amber=Piece(Root,"Amber edge",disc,Finish(new Color(1,.63f,.025f),.17f),Vector3.zero,Vector3.one);
        }

        public float Animate(float p, float lift)
        {
            float load=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.46f,p));
            float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.83f,p));
            float force=load*(1-release);
            float rebound=Mathf.Exp(-Mathf.Abs(p-.46f)*28f)*Mathf.Sin((p-.46f)*95);
            Root.localPosition=Vector3.Lerp(new(0,-.95f,.86f),new(0,-.222f,.74f),lift)+Vector3.down*(.015f*rebound);
            Root.localRotation=Quaternion.Euler(6f+3*rebound,-7f+3*Mathf.Sin(p*6.28f),-2*rebound);
            lever.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-38,-109,force)-3*rebound);
            needle.localRotation=Quaternion.Euler(0,0,112-213*force-18*rebound);
            float y=Bed+.05f+.02f+Stroke*(1-force);
            plate.localPosition=Vector3.up*y;
            ram.localPosition=Vector3.up*(y+.049f);
            ram.localScale=new(1,Header-y-.049f,1);
            float compression=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,.99f,load));
            float h=Mathf.Min(.085f,.02f+Stroke*(1-load));
            float radius=.088f+.051f*compression;
            puck.localPosition=Vector3.up*(Bed+h*.5f);
            puck.localScale=new(radius,h,radius);
            amber.localPosition=Vector3.up*(Bed+.005f);
            amber.localScale=new(.166f*compression,.009f,.168f*compression);
            amber.gameObject.SetActive(compression>.01f);
            return force;
        }

        public void Dispose()
        {
            foreach (var mesh in batches) Object.Destroy(mesh);
            foreach (var mat in finishes) Object.Destroy(mat);
        }
    }
}
