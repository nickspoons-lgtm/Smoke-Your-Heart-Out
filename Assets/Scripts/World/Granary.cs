using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class Granary : MonoBehaviour
    {
        readonly List<Object> owned=new();
        readonly TimberBatch rails=new(), ladder=new(), rivets=new(), hatches=new();

        public static void Build(Transform parent,Vector3 position)
        {
            var yard=new GameObject("Production Grain Silos").AddComponent<Granary>();
            yard.transform.SetParent(parent,false);
            yard.transform.localPosition=position;
            yard.Assemble();
        }

        void Draw(string label,Mesh mesh,Material finish,Vector3 pos)
        {
            owned.Add(mesh);
            var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            go.transform.localPosition=pos;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=finish;
        }

        void Assemble()
        {
            var zinc=FarmWorld.PbrMat(new Color(1.63f,1.73f,2.13f),"corrugated_metal",.27f,.004f,new(3,3));
            var dark=FarmWorld.Mat(new Color(.091f,.135f,.167f),.31f);
            var red=FarmWorld.PbrMat(new Color(.98f,.78f,.72f),"barn_paint",.14f,.004f,new(2,2));
            var gold=FarmWorld.Mat(new Color(.978f,.51f,.099f),.14f);
            var chalk=FarmWorld.Mat(new Color(.81f,.793f,.66f),.27f);
            owned.AddRange(new Object[]{zinc,dark,red,gold,chalk});
            foreach(int side in new[]{-1,1})
            {
                float x=side*2.32f;
                Vector3 p=new(x,0,0);
                var shell=new List<Vector2>{new(1.83f,.07f),new(1.83f,.277f)};
                const float h=7.28f;
                for(int j=0;j<40;j++)
                {
                    float y=.28f+j*.175f;
                    shell.Add(new(1.801f,y));
                    shell.Add(new(1.831f,y+.048f));
                    shell.Add(new(1.822f,y+.121f));
                    shell.Add(new(1.8f,y+.165f));
                }
                Draw("Galvanised ribs",ProceduralArt.BuildLatheMesh("Grain bin",shell.ToArray(),64),zinc,p);
                Draw("Rolled roof",ProceduralArt.BuildLatheMesh("Tin cap",new Vector2[]{
                    new(1.785f,h-.061f),new(1.978f,h-.061f),new(1.989f,h+.045f),
                    new(1.954f,h+.101f),new(.39f,h+1.14f),new(.29f,h+1.15f),new(0,h+1.15f)},64),red,p);
                Draw("Breather",ProceduralArt.BuildLatheMesh("Breather",new Vector2[]{
                    new(.37f,8.32f),new(.38f,8.42f),new(.275f,8.459f),new(.275f,8.793f),
                    new(.47f,8.804f),new(.465f,8.873f),new(.093f,9.005f),new(0,9.007f)},40),dark,p);
                Draw("Footing",ProceduralArt.BuildLatheMesh("Stone",new Vector2[]{
                    new(1.92f,-.08f),new(1.924f,.244f),new(1.86f,.312f),new(1.72f,.312f)},64),dark,p);
                foreach(float y in new[]{.42f,2.03f,3.78f,5.53f,7.197f})
                    Draw("Compression hoop",ProceduralArt.BuildLatheMesh("Tie",new Vector2[]{
                        new(1.79f,y-.056f),new(1.861f,y-.047f),new(1.861f,y+.047f),new(1.79f,y+.058f)},64),dark,p);
                for(int j=0;j<16;j++)
                {
                    float a=j*22.5f;
                    Vector3 rad=Quaternion.Euler(0,a,0)*Vector3.forward;
                    rails.Timber(p+rad*1.163f+Vector3.up*7.933f,new(.042f,.056f,1.91f),0,33.5f,a);
                    rails.Timber(p+rad*1.831f+Vector3.up*3.835f,new(.046f,6.798f,.025f),0,0,a);
                    for(int k=0;k<4;k++)
                        rivets.Timber(p+rad*1.869f+Vector3.up*(2.03f+1.75f*k),new(.085f,.078f,.053f),0,0,a);
                }
                var solid=gameObject.AddComponent<CapsuleCollider>();
                solid.center=p+Vector3.up*4.03f;solid.radius=1.876f;solid.height=8.45f;
                // Service hatches, wheel latches and safety ladders.
                rails.Timber(p+new Vector3(0,1.208f,1.81f),new(1.22f,1.62f,.184f));
                hatches.Timber(p+new Vector3(0,1.208f,1.921f),new(1.11f,1.51f,.071f));
                for(int j=0;j<8;j++)
                {
                    float a=j*Mathf.PI/4;
                    ladder.Timber(p+new Vector3(.22f*Mathf.Sin(a),1.28f+.22f*Mathf.Cos(a),2.045f),new(.204f,.044f,.043f),-45*j);
                    if(j%2==0) rails.Timber(p+new Vector3(0,1.28f,2.035f),new(.458f,.03f,.03f),j*45);
                }
                // The west ladder faces away from the dispatch desk and pipe.
                float lx=x+.928f;
                FarmLadder.Fit(transform,new(lx,0,side*1.946f),7.44f,side<0?180:0);
                rails.Timber(new(lx,7.38f,side*1.713f),new(1.12f,.12f,.79f));
                var landing=gameObject.AddComponent<BoxCollider>();
                landing.center=new(lx,7.38f,side*1.713f);landing.size=new(1.12f,.12f,.79f);
                var climb=gameObject.AddComponent<BoxCollider>();
                climb.center=new(lx,3.65f,side*1.946f);climb.size=new(.6f,7.3f,.076f);
                for(int s=-1;s<=1;s+=2)
                {
                    ladder.Timber(new(lx+s*.286f,4.4f,side*1.946f),new(.053f,7.97f,.066f));
                    for(int k=0;k<6;k++)
                        rails.Timber(new(lx+s*.286f,.889f+1.23f*k,side*1.51f),new(.052f,.069f,.886f));
                }
                for(int j=0;j<24;j++)
                    ladder.Timber(new(lx,.579f+j*.309f,side*1.946f),new(.576f,.04f,.056f));
            }
            var bridge=gameObject.AddComponent<BoxCollider>();
            bridge.center=new(0,7.3f,1.634f);bridge.size=new(3.11f,.19f,.726f);
            rails.Timber(new(0,7.3f,1.634f),new(3.11f,.19f,.726f));
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=-1;j<=1;j++)
                    ladder.Timber(new(j*1.4f,7.8f,1.634f+side*.35f),new(.059f,.955f,.053f));
                ladder.Timber(new(0,8.249f,1.634f+side*.35f),new(2.87f,.067f,.065f));
            }
            Draw("Steel supports",rails.Bake("Steelwork"),dark,Vector3.zero);
            Draw("Safety yellow",ladder.Bake("Ladders"),gold,Vector3.zero);
            Draw("Bolts",rivets.Bake("Fasteners"),chalk,Vector3.zero);
            Draw("Access doors",hatches.Bake("Hatches"),red,Vector3.zero);
        }

        void OnDestroy()
        {
            foreach(var item in owned) Destroy(item);
        }
    }
}

