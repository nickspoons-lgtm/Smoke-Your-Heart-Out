using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // Bench-mounted mechanical press. All distances are in the same local frame as the lever pivot.
    internal sealed partial class PressView
    {
        const float Bed = -.092f, Header = .482f, Stroke = .316f;
        static readonly Vector3 Pivot = new(.305f,.547f,0);
        static Mesh column, spindle, handle, disc, collar;
        readonly List<Material> finishes = new();
        readonly List<Mesh> batches = new();
        readonly Dictionary<Material,List<CombineInstance>> fixedParts = new();
        // Both guides share a single deforming wire mesh.
        const int Turns=8, Segments=Turns*24, Sides=8;
        readonly Mesh spring=new Mesh { name="Return spring" };
        readonly Vector3[] wire=new Vector3[(Segments+1)*Sides];
        readonly Vector3[] ring=new Vector3[(Segments+1)*Sides];

        readonly Transform[] lamps=new Transform[5];
        readonly Transform plate, needle, ram, lever;
        readonly PressCharge charge;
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

        void Bake(Transform parent)
        {
            foreach (var pair in fixedParts)
            {
                var mesh = new Mesh { name="Press casting " + batches.Count };
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);
                mesh.RecalculateTangents();
                batches.Add(mesh);
                Piece(parent,mesh.name,mesh,pair.Key,Vector3.zero,Vector3.one);
            }
            fixedParts.Clear();
        }

        void WindSpring()
        {
            var faces=new int[Segments*Sides*6];
            var normals=new Vector3[wire.Length];
            for(int i=0;i<=Segments;i++)
            {
                float a=i*Turns*Mathf.PI*2/Segments;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                for(int j=0;j<Sides;j++)
                {
                    int k=i*Sides+j;
                    float b=j*Mathf.PI*2/Sides;
                    normals[k]=radial*Mathf.Cos(b)+Vector3.up*Mathf.Sin(b);
                    ring[k]=radial*.050f+normals[k]*.0051f;
                    if(i==Segments)continue;
                    int next=i*Sides+(j+1)%Sides;
                    int f=k*6;
                    faces[f]=k; faces[f+1]=next; faces[f+2]=k+Sides;
                    faces[f+3]=next; faces[f+4]=next+Sides; faces[f+5]=k+Sides;
                }
            }
            spring.MarkDynamic();
            spring.vertices=ring;
            spring.normals=normals;
            spring.triangles=faces;
            spring.bounds=new Bounds(Vector3.zero,Vector3.one);
            batches.Add(spring);
        }

        void Tins(Mesh box,Material iron,Material brass,Material ivory,Material enamel,Material paint)
        {
            for(int i=0;i<5;i++)
            {
                Vector3 c=new(-.88f+.205f*(i%2),1.026f+.152f*(i/4),-.068f+.203f*(i/2%2));
                c=(c-Root.localPosition)/Root.localScale.x;
                var ink=i%2==0?enamel:paint;
                Cast(disc,brass,c,new(.083f,.112f,.083f));
                Cast(disc,ivory,c,new(.084f,.084f,.084f));
                if(i==1)
                {
                    OpenTin(c,iron,ivory);
                    continue;
                }
                Cast(disc,iron,c+Vector3.up*.065f,new(.086f,.026f,.086f));
                Cast(disc,ink,c+Vector3.up*.079f,new(.070f,.005f,.070f));
                Cast(collar,brass,c+Vector3.up*.081f,new(.060f,.005f,.060f));
                for(int j=0;j<24;j++)
                {
                    float a=j*Mathf.PI/12;
                    Cast(disc,iron,c+new Vector3(.085f*Mathf.Sin(a),.065f,.085f*Mathf.Cos(a)),new(.0025f,.018f,.0025f));
                }
                var seal=c+Vector3.back*.084f;
                Cast(disc,ink,seal,new(.042f,.006f,.042f),90);
                Cast(disc,brass,seal+Vector3.back*.004f,new(.031f,.005f,.031f),90);
                for(int j=-2;j<=2;j++)
                {
                    var offset=Quaternion.Euler(0,0,j*33)*Vector3.up*.013f;
                    Cast(box,iron,seal+offset+Vector3.down*.012f+Vector3.back*.008f,new(.006f,.033f-.005f*Mathf.Abs(j),.003f),0,j*33);
                }
            }
        }

        public PressView(Transform parent)
        {
            Root = Group(parent,"Animated Farm Press",new Vector3(0,1.192f,0));
            Root.localScale = Vector3.one*1.1f;
            Root.gameObject.SetActive(true);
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
            var copper=Finish(new Color(.65f,.219f,.055f),.48f);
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
            var pointer=ProceduralArt.BuildLatheMesh("Tapered hand",new Vector2[]{
                new(0,-.032f),new(.009f,-.03f),new(.008f,-.021f),new(.006f,.013f),
                new(.003f,.068f),new(0,.093f)},12);
            batches.Add(pointer);
            Piece(needle,"Needle",pointer,paint,default,new(1,1,.57f));
            var bezel=ProceduralArt.BuildLatheMesh("Hairline bezel",new Vector2[]{
                new(.955f,-.4f),new(1,-.4f),new(1,.16f),new(.988f,.5f),
                new(.96f,.5f),new(.955f,.32f),new(.955f,-.4f)},64);
            batches.Add(bezel);
            Cast(bezel,chrome,dial+Vector3.back*.064f,new(.111f,.006f,.111f),90);
            Cast(bezel,copper,dial+Vector3.back*.059f,new(.065f,.002f,.065f),90);
            Cast(disc,brass,dial+Vector3.back*.084f,new(.009f,.006f,.009f),90);
            Cast(box,iron,dial+Vector3.back*.088f,new(.011f,.002f,.001f),0,-36);
            Cast(disc,iron,dial+Vector3.back*.076f,new(.017f,.014f,.017f),90);
            for(int i=0;i<24;i++)
            {
                float angle=118-(i+.5f)*236f/24;
                Vector3 tick=Quaternion.Euler(0,0,angle)*Vector3.up*.097f;
                Cast(box,i<19?iron:paint,dial+tick+Vector3.back*.060f,new(.003f,.009f,.003f),0,angle);
            }
            Cast(box,iron,dial+new Vector3(0,-.052f,-.06f),new(.076f,.023f,.004f));
            for(int i=0;i<3;i++)
                Cast(box,brass,dial+new Vector3((i-1)*.019f,-.052f,-.063f),new(.011f,.013f,.003f),0,-20);
            Cast(box,iron,new(0,-.145f,-.227f),new(.24f,.042f,.012f));
            for(int i=0;i<lamps.Length;i++)
            {
                Vector3 p=new((i-2)*.043f,-.145f,-.236f);
                Cast(box,chrome,p,new(.034f,.019f,.006f));
                lamps[i]=Piece(Root,"Load lamp",box,heat,p+Vector3.back*.005f,new(.035f,.020f,.005f));
            }
            foreach(int side in new[]{-1,1})
                for(int i=0;i<4;i++)
                    Cast(box,iron,new(side*(.17f+i*.036f),-.145f,-.226f),new(.012f,.03f,.006f),0,-22);
            Tins(box,iron,brass,ivory,enamel,paint);
            BuildScale(box,iron,chrome,ivory,paint);
            Bake(Root);

            plate=Group(Root,"Sliding head",Vector3.zero);
            WindSpring();
            foreach(int side in new[]{-1,1})
            {
                float x=.31f*side;
                Piece(Root,"Tension coil",spring,copper,new(x,0,0),Vector3.one);
                Piece(plate,"Guide bridge",box,enamel,new(.257f*side,.014f,0),new(.111f,.048f,.085f));
                Piece(plate,"Slider sleeve",disc,iron,new(x,.014f,0),new(.060f,.056f,.060f));
                Piece(plate,"Flanged seat",disc,brass,new(x,.036f,0),new(.066f,.012f,.066f));
                Piece(plate,"Pivot",disc,brass,new(x,.011f,-.058f),new(.017f,.012f,.017f)).localRotation=Quaternion.Euler(90,0,0);
            }
            // Cooling ribs and two recessed fasteners move with the shoe.
            for(int i=-6;i<=6;i++)
                Cast(box,chrome,new(i*.024f,.014f,-.164f),new(.009f,.038f,.004f),0,-25);
            for(int side=-1;side<=1;side+=2)
            {
                Cast(disc,brass,new(.19f*side,.014f,-.164f),new(.020f,.012f,.020f),90);
                Cast(box,iron,new(.19f*side,.014f,-.171f),new(.021f,.005f,.002f),0,side*33);
            }
            Cast(disc,brass,new(0,.052f,0),new(.090f,.012f,.090f));
            Bake(plate);
            Piece(plate,"Pressure shoe",box,iron,new(0,.014f,0),new(.465f,.071f,.326f));
            Piece(plate,"Heated edge",box,heat,new(0,-.03f,0),new(.47f,.018f,.332f));
            Piece(plate,"Polished contact",box,chrome,new(0,-.0445f,0),new(.46f,.011f,.328f));
            ram=Piece(Root,"Hydraulic ram",spindle,chrome,Vector3.zero,Vector3.one);
            lever=Group(Root,"Lever pivot",Pivot);
            Piece(lever,"Lever arm",disc,chrome,new(0,.224f,0),new(.024f,.445f,.024f));
            Grip=Piece(lever,"Pump handle",handle,paint,new(0,.48f,0),Vector3.one);
            Piece(lever,"Handle ferrule",collar,brass,new(0,.372f,0),new(.048f,.041f,.048f));
            for(int i=0;i<6;i++)
                Cast(collar,copper,new(0,.407f+i*.023f,0),new(.041f,.012f,.041f));
            Cast(disc,brass,new(0,.609f,0),new(.033f,.012f,.033f));
            Bake(lever);
            charge=new PressCharge(Root,Vector3.up*Bed);
        }

        static float Load(float p) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,.46f,p));

        internal static float Force(float p)
        {
            float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.61f,.83f,p));
            return Load(p)*(1-release);
        }

        public void Animate(float p, bool working)
        {
            float force=Force(p);
            float rebound=Mathf.Exp(-Mathf.Abs(p-.46f)*28f)*Mathf.Sin((p-.46f)*95);
            lever.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-38,-109,force)-3*rebound);
            needle.localRotation=Quaternion.Euler(0,0,112-213*force-18*rebound);
            float y=Bed+.05f+.02f+Stroke*(1-force);
            plate.localPosition=Vector3.up*y;
            float seat=y+.042f;
            for(int i=0;i<wire.Length;i++)
                wire[i]=ring[i]+Vector3.up*Mathf.Lerp(seat,.433f,(i/Sides)/(float)Segments);
            spring.vertices=wire;
            for(int i=0;i<lamps.Length;i++) lamps[i].gameObject.SetActive(force>(i+.5f)/lamps.Length);
            ram.localPosition=Vector3.up*(y+.049f);
            ram.localScale=new(1,Header-y-.049f,1);
            charge.Animate(working?p:-1,y-.05f-Bed);
        }

        public void Dispose()
        {
            charge.Dispose();
            foreach (var mesh in batches) Object.Destroy(mesh);
            foreach (var mat in finishes) Object.Destroy(mat);
        }
    }
}
