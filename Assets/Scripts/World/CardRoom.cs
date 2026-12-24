using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class Farmhouse
    {
        public static Vector3 CardTable=>Site+new Vector3(-2.21f,5.02f,-.48f);
        public static bool NearCards(Vector3 feet)=>feet.y>3.75f && (feet+Vector3.up-CardTable).sqrMagnitude<6.76f;

        void DressParlor(Material velvet,Material gold,Material wood)
        {
            // Keep the landing and walking side of the doorway clear.
            teal.Timber(new(-4.545f,4.43f,-.56f),new(.158f,.78f,4.34f));
            deck.Timber(new(-4.44f,4.804f,-.56f),new(.115f,.096f,4.37f));
            for(int j=0;j<=10;j++)
                deck.Timber(new(-4.458f,4.42f,-2.68f+j*.422f),new(.064f,.737f,.044f));
            var cloth=new FarmCraft();
            var cord=new FarmCraft();
            var pole=new FarmCraft();
            pole.Tube(1,u=>new Vector3(-4.11f,6.59f,2.19f*u-1.095f),.027f,Vector3.up,16);
            for(int sign=-1;sign<=1;sign+=2)
            {
                float side=sign;
                Vector3 Fold(float u,float v)
                {
                    float tie=Mathf.Exp(-Mathf.Pow((v-.66f)*5.1f,2));
                    float width=.471f+.181f*(1-v)-.372f*tie;
                    float flute=2*Mathf.PI*(u*5+.17f*v);
                    float z=side*(.918f-width*(1-u)-.095f*tie);
                    return new(-4.113f+.057f*Mathf.Sin(flute)*(1-.66f*tie)+.067f*Mathf.Sin(6.283f*v),
                        6.57f-1.94f*v+.019f*Mathf.Cos(flute)*v*v,z);
                }
                cloth.Skin(60,36,Fold,sign<0);
                cloth.Skin(60,36,Fold,sign>0);
                foreach(float height in new[]{.648f,.664f,.68f,.968f})
                    cord.Tube(64,u=>Fold(u,height)+Vector3.right*.011f,.011f,Vector3.up);
                cord.Tube(42,u=>Fold(.015f,u)+Vector3.right*.012f,.009f,Vector3.forward);
                for(int i=0;i<6;i++)
                {
                    var at=Fold(i*.2f,0);
                    cord.Tube(16,u=>at+new Vector3(.067f*Mathf.Sin(u*6.283f),.07f*Mathf.Cos(u*6.283f),0),.009f,Vector3.forward);
                }
                deck.Timber(new(-4.486f,5.43f,side*1.43f),new(.119f,2.73f,.111f));
                PrimitivePart(transform,PrimitiveType.Sphere,"Finial",new(-4.11f,6.59f,side*1.099f),new(.112f,.112f,.162f),gold);
            }
            void Install(FarmCraft shape,string name,Material finish)
            {
                var mesh=shape.Bake(name);assets.Add(mesh);
                FarmCraft.Mount(transform,mesh,finish,default);
            }
            Install(cloth,"Pleated curtains",velvet);
            Install(cord,"Braided tiebacks",gold);
            Install(pole,"Curtain pole",wood);
        }

        void CardRoom()
        {
            void Floor(Vector3 p,Vector3 size){deck.Timber(p,size);Solid(p,size);}
            // Cut an L out of the loft. The last flight faces the room, away from the eaves.
            Floor(new(-2.01f,3.95f,0),new(5.38f,.18f,7));
            Floor(new(1.75f,3.95f,1.325f),new(2.14f,.18f,4.35f));
            Floor(new(2.69f,3.95f,-2.975f),new(4.02f,.18f,1.05f));
            Floor(new(3.76f,3.95f,2.875f),new(1.88f,.18f,1.25f));
            Floor(new(3.71f,2.67f,-1.65f),new(1.78f,.18f,1.6f));
            for(int i=-4;i<=0;i++)deck.Timber(new(i,3.79f,0),new(.12f,.18f,7));
            void Flight(Vector3 foot,float yaw,float run,float rise,int count)
            {
                var turn=Quaternion.Euler(0,yaw,0);
                float step=run/count,h=rise/count;
                for(int i=0;i<count;i++)
                {
                    Vector3 p=foot+turn*new Vector3(0,(i+.5f)*h,-(i+.5f)*step);
                    deck.Timber(p,new(1.61f,h+.008f,step+.006f),0,0,yaw);
                    trim.Timber(p+turn*new Vector3(0,h*.5f-.015f,step*.5f),new(1.61f,.03f,.025f),0,0,yaw);
                    if(i%2==0)teal.Timber(p+turn*new Vector3(-.775f,.485f,0),new(.07f,1,.07f));
                }
                float angle=Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
                float length=Mathf.Sqrt(run*run+rise*rise);
                Vector3 mid=foot+turn*new Vector3(0,rise*.5f,-run*.5f);
                var ramp=new GameObject("Oak staircase").transform;
                ramp.SetParent(transform,false);
                ramp.localRotation=Quaternion.Euler(angle,yaw,0);
                ramp.localPosition=mid;
                var walk=ramp.gameObject.AddComponent<BoxCollider>();
                walk.center=new(0,-.081f,0);
                walk.size=new(1.74f,.21f,length+.08f);
                for(int side=-1;side<=1;side+=2)
                {
                    deck.Timber(mid+turn*new Vector3(side*.731f,-.137f,0),new(.115f,.236f,length),0,angle,yaw);
                    deck.Timber(mid+turn*new Vector3(side*.775f,.945f,0),new(.114f,.102f,length),0,angle,yaw);
                }
                var guard=ramp.gameObject.AddComponent<BoxCollider>();
                guard.center=Quaternion.Inverse(Quaternion.Euler(angle,0,0))*new Vector3(-.775f,.48f,0);
                guard.size=new(.1f,.87f,length-.42f);
            }
            Flight(new(3.68f,.76f,2.25f),0,3.1f,2,11);
            Flight(new(2.82f,2.76f,-1.65f),90,2.14f,1.28f,7);
            void Rail(Vector3 start,Vector3 end)
            {
                Vector3 span=end-start,mid=(start+end)*.5f;
                Vector3 width=new(Mathf.Abs(span.x)+.095f,0,Mathf.Abs(span.z)+.095f);
                Solid(mid+Vector3.up*.44f,width+Vector3.up*.88f);
                deck.Timber(mid+Vector3.up*.9f,width+Vector3.up*.09f);
                int count=Mathf.CeilToInt(span.magnitude/.26f);
                for(int j=0;j<=count;j++)
                    trim.Timber(Vector3.Lerp(start,end,(float)j/count)+Vector3.up*.45f,new(.058f,.9f,.058f));
            }
            Rail(new(.68f,4.04f,-.82f),new(2.8f,4.04f,-.82f));
            Rail(new(2.8f,4.04f,-.82f),new(2.8f,4.04f,1.61f));
            Rail(new(2.86f,2.76f,-2.46f),new(4.49f,2.76f,-2.46f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                // Knee walls keep the roof and dormers clear of the player.
                Vector3 end=new(sign*4.66f,5.66f,0);
                Solid(end,new(.19f,3.4f,6.8f));
                Window(new(sign*4.54f,5.66f,0),1.28f,1.49f,-sign*90);
                float z=sign>0?1.66f:-2.78f;
                Vector3 knee=new(sign>0?-.94f:0,4.87f,z);
                Vector3 size=new(sign>0?7.52f:9.4f,1.66f,.14f);
                teal.Timber(knee,size);Solid(knee,size);
                for(float x=-4.49f;x<size.x*.5f+knee.x;x+=.48f)
                    deck.Timber(new(x,4.865f,z-sign*.089f),new(.047f,1.59f,.038f));
                deck.Timber(knee+new Vector3(0,-.737f,-sign*.09f),new(size.x,.18f,.08f));
                trim.Timber(knee+Vector3.up*.825f,new(size.x,.1f,.2f));
                for(int i=-4;i<=(sign>0?2:4);i++)
                    deck.Timber(new(i,6.07f,sign*2.32f),new(.12f,.135f,5.83f),0,sign*37.23f);
            }
            // Close the exposed eave and fasten the stair sign to the floor header.
            // The trim stops outside the walking ramp and the turn on the landing.
            teal.Timber(new(3.71f,4.97f,2.31f),new(1.79f,1.89f,.132f));
            teal.Timber(new(2.868f,4.97f,1.967f),new(.105f,1.89f,.654f));
            for(int i=0;i<5;i++)
                deck.Timber(new(2.86f+i*.419f,4.96f,2.216f),new(.054f,1.85f,.063f));
            trim.Timber(new(3.69f,4.084f,2.216f),new(1.824f,.105f,.106f));
            trim.Timber(new(3.69f,5.81f,2.216f),new(1.824f,.105f,.106f));
            deck.Timber(new(3.688f,3.887f,2.249f),new(1.823f,.31f,.165f));
            for(int side=-1;side<=1;side+=2)
            {
                float x=3.685f+side*.799f;
                deck.Timber(new(x,3.534f,2.247f),new(.109f,.708f,.149f));
                trim.Timber(new(x,3.221f,2.247f),new(.143f,.092f,.18f));
            }
            var lamp=new GameObject("Card room pendant").AddComponent<Light>();
            lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition=new(-2.21f,6.48f,-.38f);
            lamp.color=new(1,.77f,.51f);lamp.range=6;lamp.intensity=1.94f;
            slate.Timber(new(-2.21f,7.29f,-.38f),new(.039f,1.1f,.039f));
            teal.Timber(new(-2.21f,6.75f,-.38f),new(.57f,.19f,1.72f));
            panes.Timber(new(-2.21f,6.62f,-.38f),new(.44f,.102f,1.54f));
            BuildBlackjack();
            void Sign(string words,Vector3 p,float width,bool reverse=false)
            {
                if(!reverse)deck.Timber(p,new(width+.32f,.58f,.11f));
                var label=new GameObject(words).AddComponent<TextMesh>();
                label.transform.SetParent(transform,false);label.transform.localPosition=p+Vector3.forward*(reverse?-.061f:.061f);
                label.transform.localRotation=Quaternion.Euler(0,reverse?0:180,0);
                label.text=words;label.anchor=TextAnchor.MiddleCenter;label.color=Palette.Cream;
                label.font=Resources.Load<Font>("Fonts/Rye-Regular");label.fontSize=88;
                var r=label.GetComponent<MeshRenderer>();var ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture};
                assets.Add(ink);r.sharedMaterial=ink;
                label.characterSize=width/r.localBounds.size.x;
            }
            Sign("BLACKJACK",new(-1.58f,5.24f,-2.59f),2.28f);
            Sign("BLACKJACK UPSTAIRS",new(3.685f,3.512f,2.247f),1.39f);
            Sign("ROULETTE",new(3.685f,3.512f,2.247f),1.15f,true);
        }
    }
}
