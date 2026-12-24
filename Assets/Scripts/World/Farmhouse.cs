using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class Farmhouse : MonoBehaviour
    {
        readonly TimberBatch siding=new(), trim=new(), deck=new(), tile=new(), slate=new(),
            brick=new(), teal=new(), greenery=new(), blooms=new(), panes=new(){ PaneUV=true };
        readonly List<Object> assets=new();

        public static readonly Vector3 Site=new(-61,0,-23.6f);
        public static readonly Vector3 Table=Site+new Vector3(0,.76f,-.45f);

        public static void Build(Transform parent,Vector3 position)
        {
            var home=new GameObject("Production Farmhouse").AddComponent<Farmhouse>();
            home.transform.SetParent(parent,false);
            home.transform.localPosition=position;
            home.Construct();
        }

        void Finish(TimberBatch batch,string name,Material finish)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            var mesh=batch.Bake(name,forCollision: batch==tile);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=finish;
            if(batch==tile)go.AddComponent<MeshCollider>().sharedMesh=mesh;
            assets.Add(mesh);
            assets.Add(finish);
        }

        void Solid(Vector3 center,Vector3 size)
        {
            var solid=gameObject.AddComponent<BoxCollider>();
            solid.center=center;solid.size=size;
        }

        void Construct()
        {
            Solid(new(0,.33f,0),new(9.75f,.86f,7.34f));
            Solid(new(0,2.8f,-3.5f),new(9.6f,4.2f,.2f));
            Solid(new(0,3.26f,3.5f),new(1.5f,.4f,.4f));
            slate.Timber(new(0,.32f,0),new(9.75f,.78f,7.34f));
            for(int i=0;i<18;i++)
            {
                float y=.78f+i*.247f;
                siding.Timber(new(0,y,-3.5f),new(9.6f,.252f,.2f));
                siding.Timber(new(0,y-.098f,-3.614f),new(9.6f,.049f,.048f));
                for(int side=-1;side<=1;side+=2)
                {
                    siding.Timber(new(side*4.7f,y,0),new(.2f,.252f,7.2f));
                    float gap=i<10?.72f:0;
                    float x=side*(4.8f+gap)*.5f;
                    siding.Timber(new(x,y,3.5f),new(4.8f-gap,.252f,.2f));
                    siding.Timber(new(x,y-.098f,3.614f),new(4.8f-gap,.049f,.048f));
                }
            }
            Parlor();
            for(int side=-1;side<=1;side+=2)
            {
                trim.Timber(new(0,5.1f,3.64f*side),new(10.1f,.23f,.19f));
                trim.Timber(new(0,.68f,3.64f*side),new(9.78f,.117f,.19f));
                for(int end=-1;end<=1;end+=2)
                {
                    trim.Timber(new(side*4.78f,2.91f,end*3.57f),new(.192f,4.59f,.201f));
                    Window(new(side*4.84f,2.12f,end*1.84f),1.36f,1.81f,side*90);
                }
                Window(new(side*2.81f,2.08f,3.65f),1.69f,1.79f,0);
                Window(new(side*2.66f,2.32f,-3.65f),1.82f,1.6f,180);
                Window(new(side*4.84f,5.76f,0),1.18f,1.35f,side*90);
                for(int j=0;j<15;j++)
                    siding.Timber(new(side*4.7f,5.17f+j*.185f,0),new(.2f,.19f,7.27f-j*.49f));
                // Stepped slate courses extend past the gables.
                for(int j=0;j<16;j++)
                {
                    float d=.14f+j*.259f;
                    tile.Timber(new(0,8.02f-.76f*d,side*d),new(10.58f,.162f,.387f),0,side*37.23f);
                    for(int k=-7;k<=7;k++)
                        slate.Timber(new(.674f*k+(j%2)*.337f,8.099f-.76f*d,side*d),new(.022f,.058f,.33f),0,side*37.23f);
                }
                trim.Timber(new(side*5.29f,6.443f,2.08f),new(.15f,.25f,5.36f),0,37.23f);
                trim.Timber(new(side*5.29f,6.443f,-2.08f),new(.15f,.25f,5.36f),0,-37.23f);
                slate.Timber(new(0,4.89f,side*4.19f),new(10.78f,.175f,.164f));
                Dormer(side*2.49f);
            }
            slate.Timber(new(0,8.068f,0),new(10.71f,.204f,.294f));
            Porch();
            Picnic();
            Chimney();
            Finish(siding,"Buttercream siding",FarmWorld.Mat(new Color(.76f,.56f,.283f)));
            Finish(trim,"Ivory carpentry",FarmWorld.Mat(new Color(.79f,.742f,.599f)));
            Finish(deck,"Cedar floor",FarmWorld.PbrMat(new Color(1.66f,1.19f,.85f),"farm_wood",0,.009f,Vector2.one));
            Finish(tile,"Slate shingles",FarmWorld.Mat(new Color(.093f,.207f,.247f),.15f));
            Finish(slate,"Eaves and stone",FarmWorld.Mat(new Color(.058f,.086f,.112f)));
            Finish(brick,"Terracotta",FarmWorld.PbrMat(new Color(1,.83f,.72f),"barn_paint",0,.008f,Vector2.one));
            Finish(teal,"Painted shutters",FarmWorld.Mat(new Color(.026f,.259f,.238f)));
            Finish(greenery,"Window herbs",FarmWorld.Mat(new Color(.205f,.422f,.057f)));
            Finish(blooms,"Geraniums",FarmWorld.Mat(new Color(.94f,.086f,.163f)));
            Finish(panes,"Lamplit rooms",new Material(Resources.Load<Shader>("LoftWindow")));
        }

        void Dormer(float x)
        {
            siding.Timber(new(x,6.04f,3.015f),new(2.23f,1.85f,1.11f));
            for(int j=0;j<8;j++)
                siding.Timber(new(x,6.985f+j*.091f,2.67f),new(2.22f-.276f*j,.098f,1.8f));
            for(int side=-1;side<=1;side+=2)
            {
                tile.Beam(new(x,7.787f,2.1f),new(x+side*1.43f,6.822f,2.1f),.169f,3.55f);
                trim.Beam(new(x,7.787f,3.887f),new(x+side*1.43f,6.822f,3.887f),.17f,.13f);
                trim.Timber(new(x+side*1.083f,6.15f,3.58f),new(.118f,1.58f,.14f));
            }
            Window(new(x,6.15f,3.629f),1.33f,1.287f,0);
        }

        void Window(Vector3 center,float width,float height,int yaw)
        {
            Quaternion q=Quaternion.Euler(0,yaw,0);
            void Frame(TimberBatch finish,float x,float y,float z,float w,float h,float d)
            {
                finish.Timber(center+q*new Vector3(x,y,z),new(w,h,d),0,0,yaw);
            }
            Frame(slate,0,0,0,width+.23f,height+.24f,.137f);
            Frame(panes,0,0,.074f,width,height,.064f);
            for(int side=-1;side<=1;side+=2)
            {
                Frame(trim,side*width*.5f,0,.148f,.098f,height+.13f,.12f);
                Frame(trim,0,side*height*.5f,.15f,width+.25f,.117f,.198f);
                Frame(trim,0,side*height/6,.142f,width,.042f,.067f);
                if(center.y>5) continue;
                float sx=side*(width*.5f+.341f);
                Frame(teal,sx,0,.04f,.491f,height+.113f,.134f);
                for(int j=-4;j<=4;j++)
                    Frame(teal,sx,j*height*.104f,.138f,.41f,.103f,.059f);
            }
            Frame(trim,0,0,.143f,.064f,height,.097f);
            if(center.y>5 || yaw!=0) return;
            Vector3 p=center+new Vector3(0,-height*.5f-.17f,.23f);
            brick.Timber(p,new(2.04f,.259f,.39f));
            for(int j=0;j<22;j++)
            {
                float a=j*2.4f;
                Vector3 sprig=p+new Vector3((j-10.5f)*.083f,.18f,.128f*Mathf.Sin(a));
                greenery.Timber(sprig,new(.135f,.337f,.132f),49*Mathf.Cos(a),31*Mathf.Sin(a));
                if(j%3!=0) blooms.Timber(sprig+Vector3.up*(.158f+.062f*Mathf.Sin(a)),new(.129f,.122f,.13f),a*20,22);
            }
        }

        void Parlor()
        {
            for(int i=-18;i<=18;i++)
                deck.Timber(new(i*.26f,.727f,0),new(.256f,.066f,7.3f));
            CardRoom();
            for(int side=-1;side<=1;side+=2)
            {
                Solid(new(side*4.7f,2.8f,0),new(.2f,4.2f,7.2f));
                Solid(new(side*2.76f,2.8f,3.5f),new(4.08f,4.2f,.2f));
                teal.Timber(new(side*4.57f,1.19f,0),new(.08f,.88f,6.8f));
                deck.Timber(new(side*4.54f,1.65f,0),new(.14f,.08f,6.8f));
                teal.Timber(new(side*2.7f,1.19f,3.36f),new(3.88f,.88f,.08f));
                deck.Timber(new(side*2.7f,1.65f,3.32f),new(3.88f,.08f,.14f));
                Window(new(side*2.7f,2.55f,-3.36f),1.43f,1.45f,0);
                if(side<0)Window(new(side*4.55f,2.55f,0),1.55f,1.44f,-side*90);
                // Continuous reveal between both casings, proud of the siding on all sides.
                trim.Timber(new(side*.797f,1.93f,3.544f),new(.222f,2.44f,.45f));
                trim.Timber(new(side*.808f,1.92f,3.322f),new(.255f,2.41f,.088f));
                var lamp=new GameObject("Parlor pendant").AddComponent<Light>();
                lamp.transform.SetParent(transform,false);
                lamp.transform.localPosition=new(side*1.52f,3.02f,.5f);
                lamp.range=5.7f;lamp.intensity=3.4f;lamp.color=new Color(1,.73f,.46f);
                var pos=lamp.transform.localPosition;
                slate.Timber(pos+Vector3.up*.57f,new(.036f,.67f,.036f));
                teal.Timber(pos+Vector3.up*.22f,new(.68f,.13f,.68f));
                panes.Timber(pos+Vector3.up*.06f,new(.33f,.23f,.33f));
            }
            teal.Timber(new(0,1.19f,-3.36f),new(9.2f,.88f,.08f));
            deck.Timber(new(0,1.65f,-3.32f),new(9.2f,.08f,.14f));
            brick.Timber(new(0,.77f,-.45f),new(5.1f,.016f,4.4f));
            trim.Timber(new(0,.78f,-.45f),new(4.94f,.008f,4.24f));
            teal.Timber(new(0,.786f,-.45f),new(4.84f,.007f,4.14f));
        }

        void Porch()
        {
            Solid(new(0,.325f,4.89f),new(9.73f,.65f,2.58f));
            deck.Timber(new(0,.31f,4.89f),new(9.72f,.61f,2.58f));
            for(int j=-18;j<=18;j++)
                deck.Timber(new(j*.262f,.613f,4.89f),new(.253f,.11f,2.59f));
            for(int j=0;j<3;j++)
            {
                Vector3 p=new(0,.083f*(j+1),7.18f-j*.39f),size=new(2.39f,p.y*2,.42f);
                deck.Timber(p,size);
                trim.Timber(new(0,size.y, p.z+.188f),new(2.43f,.04f,.088f));
                Solid(p,size);
            }
            tile.Timber(new(0,3.814f,5.09f),new(10.28f,.18f,3.46f),0,13);
            for(int j=-9;j<=9;j++)
                slate.Timber(new(j*.56f,3.918f,5.09f),new(.038f,.062f,3.48f),0,13);
            trim.Timber(new(0,3.43f,6.76f),new(10.31f,.236f,.146f));
            trim.Timber(new(0,3.36f,5.98f),new(9.75f,.241f,.223f));
            trim.Timber(new(0,3.146f,3.823f),new(1.93f,.187f,.21f));
            trim.Timber(new(0,3.162f,3.529f),new(1.88f,.174f,.48f));
            for(int side=-1;side<=1;side+=2)
            {
                trim.Timber(new(side*.79f,1.9f,3.812f),new(.143f,2.48f,.192f));
                Solid(new(side*2.975f,1.14f,5.98f),new(3.53f,1,.14f));
                foreach(float x in new[]{side*1.28f,side*4.65f})
                {
                    trim.Timber(new(x,2,5.98f),new(.16f,2.83f,.16f));
                    trim.Timber(new(x,1,5.98f),new(.261f,.78f,.261f));
                    trim.Timber(new(x,1.39f,5.98f),new(.312f,.085f,.312f));
                    trim.Timber(new(x,3.166f,5.98f),new(.297f,.126f,.297f));
                    trim.Beam(new(x,2.64f,5.98f),new(x+(Mathf.Abs(x)<2?side:-side)*.61f,3.297f,5.98f),.104f,.106f);
                }
                for(int j=0;j<12;j++)
                    trim.Timber(new(side*(1.52f+j*.261f),1.157f,5.98f),new(.068f,.809f,.068f));
                foreach(float y in new[]{.797f,1.559f})
                    trim.Timber(new(2.97f*side,y,5.98f),new(3.44f,.08f,.161f));
                var pos=new Vector3(side*1.29f,2.56f,3.95f);
                panes.Timber(pos,new(.246f,.393f,.24f));
                slate.Timber(pos+Vector3.up*.22f,new(.371f,.11f,.38f));
                slate.Timber(pos-Vector3.up*.22f,new(.31f,.08f,.32f));
                var lamp=new GameObject("Front porch").AddComponent<Light>();
                lamp.transform.SetParent(transform,false);
                lamp.transform.localPosition=pos+Vector3.forward*.28f;
                lamp.range=3.9f;lamp.intensity=2;lamp.color=new Color(1,.49f,.18f);
            }
        }

        void Picnic()
        {
            var table=new Vector3(-4,0,9.8f);
            // Rotate the planks together so the splayed trestles stay under the seats.
            const float yaw=-18;
            var q=Quaternion.Euler(0,yaw,0);
            void Board(TimberBatch finish, Vector3 p, Vector3 size,float pitch=0)
                => finish.Timber(table+q*p,size,0,pitch,yaw);
            var collider=gameObject.AddComponent<BoxCollider>();
            collider.center=table+Vector3.up*.42f;
            collider.size=new(2.72f,.87f,1.8f);
            for(int i=-2;i<=2;i++)
                Board(deck,new(0,.861f,i*.19f),new(2.74f,.084f,.181f));
            for(int s=-1;s<=1;s+=2)
            {
                Board(deck,new(0,.479f,.767f*s),new(2.7f,.089f,.36f));
                Board(teal,new(.884f*s,.39f,0),new(.117f,.136f,1.832f));
                Board(teal,new(.884f*s,.772f,0),new(.131f,.115f,.918f));
                for(int d=-1;d<=1;d+=2)
                {
                    Board(teal,new(.884f*s,.406f,.457f*d),new(.121f,.955f,.153f),-d*31);
                    Board(slate,new(.959f*s,.406f,.457f*d),new(.032f,.061f,.063f));
                }
                for(int j=-2;j<=2;j++)
                    Board(slate,new(.884f*s,.906f,j*.19f),new(.037f,.011f,.037f));
            }
            Board(teal,new(0,.326f,0),new(1.762f,.155f,.108f));
            // Folded checked runner, pot of flowers and a pair of mugs.
            for(int i=-3;i<=3;i++)
            for(int j=-5;j<=5;j++)
                Board((i+j)%2==0 ? brick:trim,new(.43f+i*.085f,.911f,j*.085f),new(.086f,.011f,.086f));
            void Turned(string name,Vector3 p,Vector2[] profile,Material material)
            {
                var mesh=ProceduralArt.BuildLatheMesh(name,profile,32);
                var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                assets.Add(mesh);assets.Add(material);
                go.transform.SetParent(transform,false);
                go.transform.localPosition=table+q*p;
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial=material;
            }
            Turned("Bud vase",new(.44f,.92f,0),new Vector2[]{
                new(.068f,0),new(.103f,.045f),new(.104f,.132f),new(.055f,.191f),
                new(.042f,.261f),new(.05f,.284f),new(.033f,.284f),new(.03f,.197f)},FarmWorld.Mat(new Color(.069f,.315f,.362f),.28f));
            for(int i=-2;i<=2;i++)
            {
                Board(greenery,new(.44f,1.25f,i*.047f),new(.012f,.297f,.012f),i*14);
                Board(blooms,new(.44f,1.36f-.021f*Mathf.Abs(i),i*.107f),new(.082f,.091f,.089f),i*29);
            }
            foreach(int side in new[]{-1,1})
            {
                var p=new Vector3(side*.23f-.466f,.908f,.247f*side);
                Turned("Enamel mug",p,new Vector2[]{
                    new(.06f,0),new(.08f,.016f),new(.08f,.147f),new(.084f,.158f),new(.073f,.16f),new(.073f,.025f),new(0,.025f)
                },FarmWorld.Mat(new Color(.817f,.68f,.471f),.18f));
                Board(trim,p+new Vector3(.126f,.08f,0),new(.024f,.092f,.026f));
                foreach(float y in new[]{.04f,.12f})
                    Board(trim,p+new Vector3(.097f,y,0),new(.078f,.019f,.026f));
            }
        }

        void Chimney()
        {
            Vector3 p=new(-3.87f,8.94f,.67f);
            Solid(p-Vector3.up*.46f,new(.86f,3.44f,.89f));
            slate.Timber(p-Vector3.up*.62f,new(.831f,2.93f,.853f));
            for(int i=-4;i<12;i++)
                brick.Timber(p+Vector3.up*(.183f*i-1.26f),new(.85f,.175f,.877f));
            slate.Timber(p+Vector3.up*.855f,new(1.04f,.154f,1.07f));
            brick.Timber(p+Vector3.up*1.087f,new(.591f,.346f,.603f));
            var go=new GameObject("Woodsmoke");
            go.transform.SetParent(transform,false);
            go.transform.localPosition=p+Vector3.up*1.25f;
            var smoke=go.AddComponent<ParticleSystem>();
            var main=smoke.main; main.loop=true; main.startLifetime=5.8f; main.startSpeed=0;
            main.maxParticles=36; main.startSize=new ParticleSystem.MinMaxCurve(.73f,1.35f);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
            main.startColor=new Color(1,.832f,.773f,.29f);
            var emission=smoke.emission; emission.rateOverTime=4.3f;
            var shape=smoke.shape; shape.enabled=false;
            var speed=smoke.velocityOverLifetime; speed.enabled=true;
            speed.x=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.14f,1,2.11f));
            speed.y=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1.45f,1,.32f));
            speed.z=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,0,1,.49f));
            var size=smoke.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.42f,1,3.38f));
            var fade=smoke.colorOverLifetime;fade.enabled=true;
            var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.87f,.71f,.94f),1)},
                new[]{new GradientAlphaKey(.12f,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(0,1)});
            fade.color=grad;
            var mat=new Material(Resources.Load<Shader>("PaletteParticles")) {mainTexture=ProceduralArt.SoftParticleTexture};
            assets.Add(mat);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial=mat;
            smoke.Play();
        }

        void OnDestroy()
        {
            foreach(var o in assets) Destroy(o);
        }
    }
}

