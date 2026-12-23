using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class TestWorkshop : MonoBehaviour
    {
        public static readonly Vector3 Site=new(-67.57f,0,-21.4f);
        public static bool AtConsole(Vector3 p)
        {
            if (!WorkshopAccess.Allowed) return false;
            var q=p-Site;
            return Mathf.Abs(q.x)<1.32f && q.z>-.66f && q.z<1.35f && q.y<1.55f;
        }
        readonly System.Collections.Generic.List<Object> owned=new();
        T Keep<T>(T item) where T:Object {owned.Add(item);return item;}
        void Solid(Vector3 p,Vector3 size)
        {
            var c=gameObject.AddComponent<BoxCollider>();c.center=p;c.size=size;
        }
        void Label(string text,Vector3 p,float scale,Color ink)
        {
            var tag=new GameObject(text).AddComponent<TextMesh>();
            tag.transform.SetParent(transform,false);tag.transform.localPosition=p;tag.transform.localRotation=Quaternion.Euler(0,180,0);
            tag.font=Resources.Load<Font>("Fonts/Rye-Regular");tag.fontSize=86;tag.text=text;tag.characterSize=scale;
            tag.anchor=TextAnchor.MiddleCenter;tag.color=ink;
            tag.GetComponent<Renderer>().sharedMaterial=Keep(new Material(Shader.Find("UI/Default")){mainTexture=tag.font.material.mainTexture});
        }
        void Start()
        {
            transform.position=Site;
            var boards=new TimberBatch();var trim=new TimberBatch();var roof=new TimberBatch();var details=new TimberBatch();
            var wood=Keep(FarmWorld.PbrMat(new Color(1.5f,1.05f,.66f),"farm_wood",0,.006f,Vector2.one));
            var green=Keep(FarmWorld.Mat(new Color(.032f,.186f,.157f),.21f));
            var ivory=Keep(FarmWorld.Mat(new Color(.94f,.76f,.48f)));
            var bronze=Keep(FarmWorld.Mat(new Color(.66f,.286f,.072f),.45f));
            var black=Keep(FarmWorld.Mat(new Color(.033f,.044f,.051f),.31f));
            var screen=Keep(FarmWorld.Mat(new Color(.021f,.147f,.115f)));
            screen.EnableKeyword("_EMISSION");screen.SetColor("_EmissionColor",new Color(.015f,.183f,.136f));
            void Bake(TimberBatch batch,string title,Material m)
            {
                var mesh=Keep(batch.Bake(title,forCollision: batch==roof));
                var part=FarmCraft.Mount(transform,mesh,m,default);
                if(batch==roof)part.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
            Solid(new(0,.042f,0),new(3,.124f,4.26f));
            Solid(new(0,1.32f,-1.94f),new(3,2.64f,.16f));
            Solid(new(0,2.67f,0),new(3,.19f,4.3f));
            for(int j=-8;j<=8;j++)
            {
                boards.Timber(new(j*.178f,.044f,0),new(.173f,.118f,4.28f));
                boards.Timber(new(j*.178f,1.33f,-1.94f),new(.174f,2.67f,.132f));
            }
            foreach(int side in new[]{-1,1})
            {
                float x=side*1.425f;
                Solid(new(x,1.31f,0),new(.132f,2.62f,4));
                Solid(new(side*1.19f,1.35f,1.97f),new(.56f,2.67f,.147f));
                for(int j=0;j<13;j++)
                {
                    roof.Timber(new(x,.19f+.196f*j,0),new(.133f,.19f,4));
                    boards.Timber(new(x*.946f,.19f+.196f*j,0),new(.074f,.19f,3.94f));
                    roof.Timber(new(side*1.183f,.19f+.196f*j,2),new(.55f,.19f,.132f));
                }
                roof.Timber(new(.812f*side,3.044f,0),new(1.936f,.132f,4.675f),-side*28);
                for(int j=0;j<18;j++)details.Timber(new(.853f*side,3.11f,-2.28f+j*.265f),new(1.91f,.041f,.028f),-side*28);
                trim.Timber(new(.856f*side,3.046f,2.34f),new(1.985f,.16f,.128f),-side*28);
                foreach(float col in new[]{.914f,1.442f})
                {
                    trim.Timber(new(col*side,1.31f,2.035f),new(.121f,2.545f,.151f));
                    details.Timber(new(col*side,.27f,2.035f),new(.169f,.369f,.193f));
                }
                trim.Timber(new(side*1.15f,2.19f,2.122f),new(.681f,.086f,.091f),side*51);
                for(int k=0;k<3;k++)
                {
                    boards.Timber(new(x*.826f,1.17f+.461f*k,-1.26f),new(.38f,.068f,1.11f));
                    for(int b=0;b<5;b++)(b%2==0?roof:details).Timber(new(x*.83f,1.34f+.461f*k,-1.67f+.19f*b),new(.273f,.287f,.149f));
                }
            }
            for(int i=0;i<8;i++)boards.Timber(new(0,2.56f+i*.117f,2),new(2.99f-i*.39f,.112f,.105f));
            trim.Timber(new(0,2.565f,2.116f),new(3.05f,.133f,.15f));
            details.Timber(new(0,3.515f,0),new(.186f,.147f,4.7f));
            RoundedPart(transform,"Sign edging",new(0,2.697f,2.243f),new(2.25f,.54f,.102f),bronze);
            RoundedPart(transform,"Porcelain sign",new(0,2.697f,2.287f),new(2.18f,.474f,.076f),green);
            Label("DEV TOOLS",new(0,2.685f,2.331f),.034f,Palette.Cream);
            Solid(new(0,.532f,-1.22f),new(2.68f,.926f,1.15f));
            boards.Timber(new(0,.921f,-1.246f),new(2.715f,.148f,1.209f));
            roof.Timber(new(0,.457f,-1.36f),new(2.467f,.814f,.992f));
            for(int k=0;k<3;k++)for(int j=-1;j<=1;j++)
            {
                boards.Timber(new(j*.8f,.252f+.231f*k,-.84f),new(.761f,.206f,.094f));
                details.Timber(new(j*.8f,.287f+.231f*k,-.76f),new(.232f,.043f,.085f));
            }
            var crt=new GameObject("Bench terminal").transform;
            crt.SetParent(transform,false);crt.localPosition=new(0,1,-1.483f);crt.localRotation=Quaternion.Euler(0,-90,0);
            Keep(Shell(crt,"Bakelite case",ivory,new(0,-.26f,.35f,.51f,.087f),new(.07f,-.39f,.4f,.57f,.132f),
                new(.697f,-.318f,.4f,.569f,.13f),new(.784f,-.269f,.357f,.48f,.116f)));
            RoundedPart(crt,"Bezel",new(.387f,.397f,0),new(.103f,.61f,.96f),black);
            RoundedPart(crt,"Phosphor",new(.429f,.402f,0),new(.062f,.54f,.887f),screen);
            Label("F   TEST",new(0,1.415f,-1.012f),.018f,new Color(.52f,1,.71f));
            for(int row=0;row<4;row++)for(int col=-6;col<=6;col++)
                (col==-6?details:trim).Timber(new(col*.062f,1.019f,-.931f+row*.066f),new(.054f,.047f,.057f));
            for(int side=-1;side<=1;side+=2)
            {
                RoundedPart(transform,"Speaker",new(side*.781f,1.23f,-1.37f),new(.277f,.464f,.31f),green);
                for(int k=0;k<8;k++)details.Timber(new(.78f*side,1.1f+.033f*k,-1.21f),new(.206f,.013f,.026f));
            }
            Bake(boards,"Cedar",wood);Bake(roof,"Painted metal",green);Bake(details,"Copper fittings",bronze);Bake(trim,"Trim and keys",ivory);
            var lamp=new GameObject("Work light").AddComponent<Light>();
            lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new(0,2.249f,.16f);
            lamp.color=new(1,.69f,.384f);lamp.range=4;lamp.intensity=3.4f;
        }
        void OnDestroy(){foreach(var o in owned)Destroy(o);}
    }
}
