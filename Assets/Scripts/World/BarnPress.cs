using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed class BarnPress : MonoBehaviour
    {
        public const float Duration=.8f;
        public bool Busy => elapsed<Duration;
        internal float CyclePhase => Busy ? elapsed/Duration : -1;
        float elapsed=Duration;
        PressView machine;
        Material wood, trim, paint, brass, lettering;

        internal void Build(Transform parent,Vector3 location)
        {
            transform.SetParent(parent,false);
            transform.position=location;
            transform.rotation=Quaternion.Euler(0,180,0);
            wood=FarmWorld.PbrMat(new Color(.94f,.63f,.32f),"farm_wood",0,.005f,new(2,1));
            trim=FarmWorld.Mat(new Color(.063f,.11f,.114f),.26f);
            paint=FarmWorld.PbrMat(new Color(.12f,.53f,.5f),"farm_wood",0,.004f,new(1,2));
            brass=FarmWorld.Mat(new Color(.96f,.53f,.15f),.4f);
            void Part(string label,Vector3 p,Vector3 size,Material mat) =>
                RoundedPart(transform,label,p,size,mat);
            for(int j=-1;j<=1;j++)
                Part("Butcher block",new(0,.844f,.31f*j),new(2.31f,.15f,.306f),wood);
            foreach(int side in new[]{-1,1})
            {
                foreach(int end in new[]{-1,1})
                {
                    Part("Trestle",new(.94f*side,.41f,.334f*end),new(.16f,.82f,.15f),paint);
                    Part("Iron boot",new(.94f*side,.06f,.334f*end),new(.177f,.12f,.165f),trim);
                }
                Part("Apron",new(0,.659f,.353f*side),new(2.14f,.24f,.12f),paint);
                Part("Shelf",new(0,.235f,.15f*side),new(2,.067f,.295f),wood);
                Part("Brass corner",new(1.132f*side,.844f,0),new(.058f,.159f,.935f),brass);
                Part("Rivet",new(.935f*side,.658f,-.42f),new(.062f,.062f,.018f),brass);
            }
            Part("Brass rim",new(0,.652f,-.434f),new(1.59f,.29f,.05f),brass);
            Part("Enamel",new(0,.652f,-.466f),new(1.55f,.25f,.035f),trim);
            var label=new GameObject("Press lettering").AddComponent<TextMesh>();
            label.transform.SetParent(transform,false);
            label.transform.localPosition=new(0,.65f,-.49f);
            label.font=Resources.Load<Font>("Fonts/Rye-Regular");
            label.anchor=TextAnchor.MiddleCenter;
            label.fontSize=96; label.color=Palette.Cream; label.text="FARM PRESS";
            var renderer=label.GetComponent<MeshRenderer>();
            lettering=new Material(Resources.Load<Shader>("PaintedLetters")) {mainTexture=label.font.material.mainTexture};
            renderer.sharedMaterial=lettering;
            label.characterSize=1.33f/Mathf.Max(.01f,renderer.localBounds.size.x);
            // A tray of capped concentrate tins.
            Part("Tin tray",new(-.772f,.942f,.038f),new(.59f,.047f,.5f),trim);
            for(int i=0;i<5;i++)
            {
                Vector3 c=new(-.88f+.205f*(i%2),1.026f+.152f*(i/4),-.068f+.203f*(i/2%2));
                PrimitivePart(transform,PrimitiveType.Cylinder,"Amber tin",c,new(.181f,.062f,.181f),brass);
                PrimitivePart(transform,PrimitiveType.Cylinder,"Tin lid",c+Vector3.up*.073f,new(.187f,.015f,.187f),trim);
                PrimitivePart(transform,PrimitiveType.Cylinder,"Stamped lid",c+Vector3.up*.09f,new(.126f,.004f,.126f),paint);
            }
            var box=gameObject.AddComponent<BoxCollider>();
            box.center=new(0,.46f,0); box.size=new(2.3f,.92f,.93f);
            var head=gameObject.AddComponent<BoxCollider>();
            head.center=new(0,1.42f,0); head.size=new(.9f,1,.52f);
            machine=new PressView(transform);
            machine.Animate(0,false);
        }

        internal void StartCycle()
        {
            elapsed=0;
            machine.Animate(0,true);
        }

        void Update()
        {
            if(!Busy) return;
            elapsed=Mathf.Min(Duration,elapsed+Time.deltaTime*(GameManager.Instance.AdrenalineSeconds>0?1.5f:1));
            machine.Animate(elapsed/Duration,Busy);
        }

        void OnDestroy()
        {
            machine?.Dispose();
            Destroy(wood); Destroy(trim); Destroy(paint); Destroy(brass); Destroy(lettering);
        }
    }
}
