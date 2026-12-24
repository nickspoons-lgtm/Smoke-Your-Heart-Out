using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class TestWorkshop : MonoBehaviour
    {
        public static readonly Vector3 Site=new(-67.57f,0,-21.4f);
        public static bool AtMirror(Vector3 p)
        {
            var q=p-Site;
            return Mathf.Abs(q.x)<1.32f && q.z>-.66f && q.z<2.06f && q.y<1.55f;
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
            tag.GetComponent<Renderer>().sharedMaterial=Keep(new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=tag.font.material.mainTexture});
        }
        void Start()
        {
            transform.position=Site;
            var boards=new TimberBatch();var trim=new TimberBatch();var roof=new TimberBatch();var details=new TimberBatch();
            var wood=Keep(FarmWorld.PbrMat(new Color(1.5f,1.05f,.66f),"farm_wood",0,.006f,Vector2.one));
            var green=Keep(FarmWorld.Mat(new Color(.032f,.186f,.157f),.21f));
            var ivory=Keep(FarmWorld.Mat(new Color(.94f,.76f,.48f)));
            var bronze=Keep(FarmWorld.Mat(new Color(.66f,.286f,.072f),.45f));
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
            foreach(float end in new[]{2f,-1.94f})
                for(int i=0;i<8;i++)boards.Timber(new(0,2.56f+i*.117f,end),new(2.99f-i*.39f,.119f,.105f));
            trim.Timber(new(0,2.565f,2.116f),new(3.05f,.133f,.15f));
            details.Timber(new(0,3.515f,0),new(.186f,.147f,4.7f));
            RoundedPart(transform,"Sign edging",new(0,2.697f,2.243f),new(2.25f,.54f,.102f),bronze);
            RoundedPart(transform,"Porcelain sign",new(0,2.697f,2.287f),new(2.18f,.474f,.076f),green);
            Label("WARDROBE",new(0,2.685f,2.331f),.034f,Palette.Cream);
            Solid(new(0,.532f,-1.22f),new(2.68f,.926f,1.15f));
            boards.Timber(new(0,.921f,-1.246f),new(2.715f,.148f,1.209f));
            roof.Timber(new(0,.457f,-1.36f),new(2.467f,.814f,.992f));
            for(int k=0;k<3;k++)for(int j=-1;j<=1;j++)
            {
                boards.Timber(new(j*.8f,.252f+.231f*k,-.84f),new(.761f,.206f,.094f));
                details.Timber(new(j*.8f,.287f+.231f*k,-.76f),new(.232f,.043f,.085f));
            }
            var glow=Keep(FarmWorld.Mat(new Color(1,.83f,.49f)));
            glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",new Color(1.5f,.98f,.46f));
            for(int i=0;i<3;i++)
            {
                int side=i-1;
                var panel=new GameObject("Dressing mirror").transform;
                panel.SetParent(transform,false);
                panel.localPosition=new(side*.627f,1.73f,side==0?-1.48f:-1.37f);
                panel.localRotation=Quaternion.Euler(0,-side*21,0);
                float w=side==0?.76f:.54f;
                RoundedPart(panel,"Walnut frame",default,new(w,1.45f,.095f),wood);
                RoundedPart(panel,"Brass lip",new(0,0,.04f),new(w-.044f,1.405f,.05f),bronze);
                var image=Keep(new RenderTexture(side==0?384:256,640,24));
                views[i]=image;
                var finish=Keep(new Material(Resources.Load<Shader>("VanityGlass")){mainTexture=image});
                PrimitivePart(panel,PrimitiveType.Cube,"Silvered glass",new(0,0,.071f),new(w-.103f,1.34f,.012f),finish);
                for(int k=-2;k<=2;k++)
                    PrimitivePart(panel,PrimitiveType.Sphere,"Vanity bulb",new(k*(w-.12f)/4,.674f,.084f),Vector3.one*.052f,glow);
            }

            Bake(boards,"Cedar",wood);Bake(roof,"Painted metal",green);Bake(details,"Copper fittings",bronze);Bake(trim,"Ivory trim",ivory);
            var lamp=new GameObject("Work light").AddComponent<Light>();
            lamp.transform.SetParent(transform,false);lamp.transform.localPosition=new(0,2.249f,.16f);
            lamp.color=new(1,.69f,.384f);lamp.range=4;lamp.intensity=3.4f;
        }
        readonly RenderTexture[] views=new RenderTexture[3];
        Farmhand mannequin;
        Camera lens;
        int lastStyle=-1;
        void LateUpdate()
        {
            var game=GameManager.Instance;
            if(!game || !game.Player || (game.Player.transform.position-Site).sqrMagnitude>144)return;
            int style=game.Data.outfit;
            if(mannequin && lastStyle==style && views[0].IsCreated())return;
            if(!mannequin)
            {
                mannequin=Farmhand.Create(transform,false,player:true).GetComponent<Farmhand>();
                mannequin.enabled=false;mannequin.gameObject.SetActive(true);
                mannequin.transform.position=Site+Vector3.down*350;
                lens=new GameObject("Fitting glass camera").AddComponent<Camera>();
                lens.enabled=false; lens.transform.SetParent(transform,false);
                lens.transform.position=mannequin.transform.position+new Vector3(0,1.02f,3);
                lens.transform.rotation=Quaternion.Euler(0,180,0);
                lens.orthographic=true;lens.orthographicSize=1.23f;lens.farClipPlane=5;
                lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=new(.54f,.69f,.69f);
                var light=lens.gameObject.AddComponent<Light>();
                light.range=5;light.intensity=4;light.color=new(.93f,.97f,1);
            }
            lastStyle=style;
            mannequin.Style(style);
            for(int i=0;i<3;i++)
            {
                mannequin.transform.rotation=Quaternion.Euler(0,(1-i)*67,0);
                lens.targetTexture=views[i];lens.aspect=(float)views[i].width/views[i].height;
                lens.Render();
            }
            lens.targetTexture=null;
        }
        void OnDestroy(){foreach(var o in owned)Destroy(o);}
    }
}
