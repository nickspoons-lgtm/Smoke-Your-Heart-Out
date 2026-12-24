using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Local X is the pickup's direction of travel. The reel spins about Z.
    public sealed class TruckCutter : YardMesh
    {
        static readonly Color Jade=new(.028f,.34f,.285f), Brass=new(.96f,.485f,.051f),
            Cream=new(.94f,.77f,.46f), Iron=new(.046f,.059f,.074f),
            Red=new(.71f,.052f,.012f), Chrome=new(.56f,.65f,.7f), Wood=new(.82f,.64f,.41f,.4f);
        Transform rack,head,reel,beacon;
        readonly List<Transform> sections=new(),rotors=new();
        int rank;
        int tireLevel;
        readonly List<GameObject> tires=new();
        internal void FitTires(int tier,List<Transform> wheels)
        {
            if(tireLevel==tier)return;
            tireLevel=tier;
            if(tires.Count==0)
            {
                foreach(var hub in wheels)
                {
                    var tire=new GameObject("Field tread",typeof(MeshFilter),typeof(MeshRenderer));
                    tire.transform.SetParent(hub,false);
                    tire.GetComponent<MeshRenderer>().sharedMaterial=finish;
                    tires.Add(tire);
                }
            }
            foreach(var tire in tires)tire.SetActive(tier>0);
            if(tier==0)return;
            // Both halves of each chevron share the same axle and steering transform.
            int count=16+3*tier;
            for(int i=0;i<count;i++)
            {
                var q=Quaternion.Euler(0,0,i*360f/count);
                for(int side=-1;side<=1;side+=2)
                {
                    var tread=new Color(.036f,.033f,.045f,.7f);
                    Beam(q*Y*.481f+Z*(side*.069f),new(.057f,.026f+.005f*tier,.15f),tread,
                        q*Quaternion.Euler(0,side*(10+4*tier),0));
                    if(tier>=3)
                        Beam(q*Y*.446f+Z*(side*.136f),new(.051f,.082f,.022f),tread,q);
                }
            }
            root=tires[0];
            var old=root.GetComponent<MeshFilter>().sharedMesh;
            Flush();
            var mesh=root.GetComponent<MeshFilter>().sharedMesh;
            foreach(var tire in tires)tire.GetComponent<MeshFilter>().sharedMesh=mesh;
            if(old){meshes.Remove(old);Destroy(old);}
            ReleaseBuffers();
        }
        float angle;
        public bool Active {get; private set;}

        void Axle(Vector3 c,float radius,float length,Color color,int sides=20)
        {
            int start=vertices.Count;
            for(int i=0;i<=sides;i++)
            {
                float a=i*PI*2/sides;
                var p=c+new Vector3(Cos(a),Sin(a),0)*radius;
                Point(p-Z*.5f*length,color,0,0);
                Point(p+Z*.5f*length,color,1,1);
                int j=start+i*2;
                if(i>0)Quad(j-2,j,j+1,j-1);
                if(i<2)continue;
                indices.Add(start);indices.Add(j);indices.Add(j-2);
                indices.Add(start+1);indices.Add(j-1);indices.Add(j+1);
            }
        }
        internal void Build()
        {
            finish=new Material(Resources.Load<Shader>("WagonFinish"));
            finish.SetTexture("_Wood",Resources.Load<Texture2D>("Textures/Generated/CedarGrain"));
            StartBatch("Pickup hopper",Vector3.zero,0);
            rack=root.transform;
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<2;i++)
                    Beam(new(-1.49f,1.468f+i*.172f,.869f*s),new(1.85f,.158f,.084f),Wood);
                foreach(float x in new[]{-2.29f,-1.42f,-.66f})
                {
                    Beam(new(x,1.5f,.926f*s),new(.093f,.447f,.057f),Jade);
                    Axle(new(x,1.61f,.964f*s),.024f,.025f,Brass,8);
                    Axle(new(x,1.42f,.964f*s),.024f,.025f,Brass,8);
                }
                Beam(new(-1.49f,1.69f,.876f*s),new(1.92f,.054f,.108f),Brass);
                Beam(new(-1.48f,1.46f,s*.55f),new(.12f,.92f,.116f),Iron);
                Beam(new(-2.27f,1.36f,.625f*s),new(.319f,.074f,.068f),Cream);
            }
            Beam(new(-1.48f,1.91f,0),new(.17f,.106f,1.304f),Jade);
            Beam(new(-1.48f,1.98f,0),new(.245f,.052f,.352f),Iron);
            Axle(new(-1.23f,1.148f,0),.21f,1.54f,Red);
            for(int i=0;i<7;i++)Axle(new(-1.23f,1.148f,(i-3)*.204f),.219f,.031f,Iron);
            Flush();
            StartBatch("Pickup warning lamp",new(-1.48f,2.072f,0),0);
            beacon=root.transform;
            Beam(Vector3.zero,new(.157f,.153f,.209f),Brass);
            Beam(Vector3.zero,new(.172f,.102f,.121f),Cream);
            Flush();

            StartBatch("Rear crop cutter",Vector3.zero,0);
            head=root.transform;
            Beam(new(.175f,0,0),new(.14f,.299f,1.97f),Iron);
            Beam(new(.14f,.173f,0),new(.245f,.071f,1.98f),Jade);
            Beam(new(.174f,-.133f,0),new(.189f,.028f,2),Brass);
            for(int i=-12;i<=12;i++)
            {
                var c=new Vector3(.12f,.04f,i*.078f);
                Beam(c,new(.126f,.191f,.032f),i%2==0?Red:Cream,Quaternion.Euler(32,0,0));
                Beam(new(-.087f,-.207f,i*.078f),new(.36f,.032f,.043f),Chrome,Quaternion.Euler(0,4,0));
            }
            for(int s=-1;s<=1;s+=2)
            {
                Axle(Z*(s*.969f),.247f,.062f,Red,36);
                Axle(Z*(s*1.006f),.184f,.026f,Iron);
                Axle(Z*(s*1.022f),.133f,.019f,Brass);
                Axle(Z*(s*1.036f),.066f,.022f,Iron,8);
                Beam(new(.253f,.062f,.807f*s),new(.324f,.114f,.073f),Iron,Quaternion.Euler(0,0,17));
            }
            Flush();
            StartBatch("Spinning pickup reel",Vector3.zero,0);
            reel=root.transform;
            reel.SetParent(head,false);
            Axle(Vector3.zero,.097f,1.866f,Iron);
            for(int i=0;i<6;i++)
            {
                var q=Quaternion.Euler(0,0,i*60);
                Beam(q*X*.167f,new(.033f,.04f,1.866f),i%2==0?Brass:Red,q);
                for(int j=-10;j<=10;j++)
                    Beam(q*X*.2f+Z*(j*.088f),new(.057f,.017f,.012f),Chrome,q);
                for(int j=-2;j<=2;j++)
                    Beam(q*X*.106f+Z*(j*.453f),new(.134f,.041f,.034f),Red,q);
            }
            Flush();
            ReleaseBuffers();
            sections.Add(head);rotors.Add(reel);
            rank=-1;
            Equip(GameManager.Instance.Data.truck);
        }
        internal void Equip(int level)
        {
            if(rank==level)return;
            rank=level;
            rack.gameObject.SetActive(level>=2);
            int count=level<2?0:Mathf.CeilToInt(OrchardTruck.CutWidth(level)/3f);
            // Share the steelwork and reel meshes instead of stretching the teeth.
            while(sections.Count<count)
            {
                var wing=Instantiate(head,head.parent,false);
                sections.Add(wing);
                rotors.Add(wing.Find(reel.name));
            }
            for(int i=0;i<sections.Count;i++)sections[i].gameObject.SetActive(i==0 && count>0);
            Active=false;
            beacon.gameObject.SetActive(level>=2);
            Animate(false,0);
        }
        internal void Animate(bool engaged,float distance)
        {
            if(rank<2)return;
            Active=engaged;
            if(engaged)angle=Repeat(angle+distance*Rad2Deg/.22f,360);
            float width=OrchardTruck.CutWidth(rank);
            int count=engaged?CeilToInt(width/3f):1;
            for(int i=0;i<sections.Count;i++)
            {
                var unit=sections[i];
                if(unit.gameObject.activeSelf!=(i<count))unit.gameObject.SetActive(i<count);
                if(i>=count)continue;
                unit.localScale=new(1,1,engaged?width/count*.48f:.976f);
                float z=(i-(count-1)*.5f)*width/count;
                unit.localPosition=engaged?new(-2.94f,.346f,z):new(-2.74f,.625f,0);
                rotors[i].localRotation=Quaternion.Euler(0,0,angle+17*i);
            }
            beacon.localRotation=Quaternion.Euler(0,angle*.5f,0);
        }
    }
}
