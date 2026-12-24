using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class HarvestGarage : MonoBehaviour
    {
        static readonly Vector3 Centre=new(-53,0,-5.6f);
        public static bool Near(Vector3 p)=>Mathf.Abs(p.x+53)<5 && Mathf.Abs(p.z+5.6f)<5.6f && p.y<3;
        internal static bool Parked(Vector3 p)=>Mathf.Abs(p.x+53)<2.85f && Mathf.Abs(p.z+5.6f)<3.6f && p.y<2;
        internal static Vector3 Pad(int id)=>Centre+Vector3.right*(id==1?-7:8);
        internal static int Empty(GameData d,int id)
        {
            return d.Tank(id).Transfer(ref d.siloBud,ref d.siloLot,SiloFleet.Capacity(d.silo)-d.Stored);
        }
        internal static void Take(GameManager g,int id)
        {
            var d=g.Data;
            int n=d.Tank(id).Transfer(ref d.bud,ref d.bagLot,g.HarvestCapacity-d.bud-d.goldenBud);
            if(n>0){g.Notify();g.SavePurchase();}
            g.HUD.Toast(n>0?$"Collected {n:N0} bud":"No room in your bag");
        }
        void Update()
        {
            var g=GameManager.Instance;
            if(!g || !g.Started || g.RaidActive || g.Paused || !g.World.Pickup || g.Data.truck<=0)return;
            if(Parked(g.World.Pickup.transform.position) && Empty(g.Data,0)>0)g.Notify();
        }
        Material ink;
        void OnDestroy(){if(ink)Destroy(ink);}
        internal void Build(Material oak,Material red,Material steel,Material cream,Material dark)
        {
            var bay=new GameObject("Silo receiving garage").transform;
            bay.SetParent(transform,false);bay.localPosition=Centre;
            Transform Part(string name,Vector3 p,Vector3 size,Material mat,bool solid=false,float angle=0)
            {
                var t=PrimitivePart(bay,PrimitiveType.Cube,name,p,size,mat);
                t.localRotation=Quaternion.Euler(0,0,angle);
                if(solid)t.gameObject.AddComponent<BoxCollider>();
                return t;
            }
            void Pipe(Vector3 a,Vector3 b,float r,Material m)
            {
                var t=PrimitivePart(bay,PrimitiveType.Cylinder,"Transfer pipe",(a+b)/2,new(r,(a-b).magnitude/2,r),m);
                t.up=b-a;
            }
            void Paint(string words,Vector3 p,float w,bool front)
            {
                var label=new GameObject(words).AddComponent<TextMesh>();
                label.transform.SetParent(bay,false);label.transform.localPosition=p;
                label.transform.localRotation=Quaternion.Euler(0,front?180:0,0);
                label.font=Resources.Load<Font>("Fonts/Rye-Regular");label.fontSize=88;
                label.text=words;label.anchor=TextAnchor.MiddleCenter;label.color=Palette.Cream;
                var r=label.GetComponent<MeshRenderer>();if(!ink)ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture};
                r.sharedMaterial=ink;
                label.characterSize=w/r.localBounds.size.x;
            }
            Part("Concrete apron",new(.5f,-.12f,0),new(23,.22f,8.3f),dark);
            for(int i=0;i<3;i++)
            {
                float x=Pad(i).x-Centre.x;
                Part("Grate",new(x,.006f,0),new(4,.035f,2),steel);
                for(int j=-8;j<=8;j++)Part("Drain",new(x+j*.22f,.03f,0),new(.11f,.02f,1.91f),dark);
                foreach(int side in new[]{-1,1})Part("Bay marking",new(x+side*2.23f,.015f,0),new(.105f,.028f,7.85f),cream);
            }
            foreach(int side in new[]{-1,1})
            {
                Part("Kick wall",new(side*3.37f,.53f,0),new(.24f,1.3f,8),red,true);
                foreach(int z in new[]{-4,0,4})
                {
                    Part("Cedar column",new(3.37f*side,2.3f,z),new(.34f,4.84f,.35f),oak,true);
                    Part("Iron shoe",new(3.37f*side,.32f,z),new(.39f,.75f,.39f),steel);
                    Part("Brace",new(2.84f*side,3.94f,z),new(.18f,1.62f,.21f),oak,false,-side*45);
                }
                Part("Roof",new(1.9f*side,5.17f,0),new(4.08f,.18f,9.15f),red,true,-side*20);
                for(int k=-8;k<=8;k++)Part("Standing seam",new(side*1.95f,5.26f,k*.55f),new(4.05f,.05f,.065f),steel,false,-side*20);
                Part("Crossbeam",new(0,4.57f,4*side),new(7.3f,.32f,.32f),oak,true);
                Part("Enamel sign",new(0,4.64f,4.23f*side),new(5.78f,.86f,.15f),dark);
                Paint("SILO  •  UNLOADING",new(0,4.65f,4.32f*side),5.31f,side>0);
                for(int k=-1;k<=1;k+=2)
                    Part("Fascia",new(k*1.9f,5.17f,4.59f*side),new(4.1f,.22f,.11f),cream,false,-k*20);
                float x=side*3.76f;
                Pipe(new(x,0,0),new(x,5.81f,0),.33f,steel);
                Part("Lift",new(x,2.9f,0),new(.34f,5.81f,.34f),steel,true);
                Pipe(new(x,5.81f,0),new(x,5.81f,-17.4f),.37f,steel);
                Pipe(new(x,5.81f,-17.4f),new(3.16f,5.81f,-17.4f),.37f,steel);
                foreach(float z in new[]{0f,-4f,-8f,-12f,-16f})
                    Pipe(new(x,5.81f,z+.09f),new(x,5.81f,z-.09f),.48f,red);
            }
        }
    }
}
