using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class Farmhouse
    {
        public static Vector3 CardTable=>Site+new Vector3(-1.2f,5.02f,-.38f);
        public static bool NearCards(Vector3 feet)=>feet.y>3.75f && (feet+Vector3.up-CardTable).sqrMagnitude<6.76f;

        void CardRoom()
        {
            void Floor(Vector3 p,Vector3 size){deck.Timber(p,size);Solid(p,size);}
            Floor(new(-.94f,3.95f,0),new(7.52f,.18f,7));
            Floor(new(3.76f,3.95f,-2.43f),new(1.88f,.18f,2.14f));
            Floor(new(3.76f,3.95f,3.08f),new(1.88f,.18f,.84f));
            for(int i=-4;i<=2;i++)deck.Timber(new(i,3.79f,0),new(.12f,.18f,7));
            // Seventeen oak treads over a continuous walking surface.
            const float run=4.02f,rise=3.28f;
            float angle=Mathf.Atan2(rise,run)*Mathf.Rad2Deg;
            for(int i=0;i<17;i++)
            {
                float h=.76f+rise*(i+1)/17,z=2.66f-run*(i+.5f)/17;
                deck.Timber(new(3.72f,h-.106f,z),new(1.74f,.212f,.243f));
                trim.Timber(new(3.72f,h-.018f,z+.122f),new(1.74f,.036f,.025f));
                if(i%2==0)teal.Timber(new(2.9f,h+.39f,z),new(.089f,.92f,.089f));
            }
            Solid(new(2.815f,4.43f,.26f),new(.092f,.83f,3.21f));
            deck.Timber(new(2.815f,4.85f,.26f),new(.135f,.11f,3.21f));
            for(int j=0;j<11;j++)trim.Timber(new(2.815f,4.42f,-1.31f+j*.313f),new(.062f,.844f,.062f));
            float span=Mathf.Sqrt(run*run+rise*rise);
            var stairs=new GameObject("Oak staircase").transform;
            stairs.SetParent(transform,false);
            stairs.localRotation=Quaternion.Euler(angle,0,0);
            stairs.localPosition=new(3.72f,2.4f,.65f);
            var ramp=stairs.gameObject.AddComponent<BoxCollider>();
            ramp.center=new(0,-.05f,0);ramp.size=new(1.76f,.245f,span+.12f);
            deck.Timber(new(2.9f,3.33f,.65f),new(.143f,.12f,span+.09f),0,angle);
            var rail=stairs.gameObject.AddComponent<BoxCollider>();
            rail.center=new(-.82f,.38f,-.32f);rail.size=new(.105f,.72f,span);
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
                trim.Timber(knee+Vector3.up*.825f,new(size.x,.1f,.2f));
                for(int i=-4;i<=(sign>0?2:4);i++)
                    deck.Timber(new(i,6.07f,sign*2.32f),new(.12f,.135f,5.83f),0,sign*37.23f);
            }
            var lamp=new GameObject("Card room pendant").AddComponent<Light>();
            lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition=new(-1.2f,6.48f,-.38f);
            lamp.color=new(1,.77f,.51f);lamp.range=6;lamp.intensity=4;
            slate.Timber(new(-1.2f,7.29f,-.38f),new(.039f,1.1f,.039f));
            teal.Timber(new(-1.2f,6.75f,-.38f),new(1.72f,.19f,.57f));
            panes.Timber(new(-1.2f,6.62f,-.38f),new(1.54f,.102f,.44f));
            var center=CardTable-Site;
            Solid(center-Vector3.up*.49f,new(3.18f,.99f,1.56f));
            var walnut=FarmWorld.PbrMat(new(.61f,.35f,.22f),"farm_wood",.2f,0,Vector2.one);
            var baize=FarmWorld.Mat(new(.026f,.246f,.152f));
            var red=FarmWorld.Mat(Palette.BarnDark);
            var ivory=FarmWorld.Mat(Palette.Cream);
            assets.AddRange(new Object[]{walnut,baize,red,ivory});
            RoundedPart(transform,"Walnut rail",center-Vector3.up*.083f,new(3.41f,.19f,1.75f),walnut);
            RoundedPart(transform,"Green baize",center,new(3.19f,.045f,1.55f),baize);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 p=center+Vector3.right*s*1.08f;
                PrimitivePart(transform,PrimitiveType.Cylinder,"Turned pedestal",p-Vector3.up*.55f,new(.32f,.41f,.32f),walnut);
                deck.Timber(p-Vector3.up*.9f,new(.47f,.15f,1.25f));
                for(int j=0;j<4;j++)for(int i=0;i<3+j;i++)
                    PrimitivePart(transform,PrimitiveType.Cylinder,"Chip",p+new Vector3(s*.14f*j,.038f+.026f*i,-.39f),new(.127f,.013f,.127f),i%3==1?ivory:red);
            }
            void Sign(string words,Vector3 p,float width)
            {
                deck.Timber(p,new(width+.32f,.58f,.11f));
                var label=new GameObject(words).AddComponent<TextMesh>();
                label.transform.SetParent(transform,false);label.transform.localPosition=p+Vector3.forward*.061f;
                label.transform.localRotation=Quaternion.Euler(0,180,0);
                label.text=words;label.anchor=TextAnchor.MiddleCenter;label.color=Palette.Cream;
                label.font=Resources.Load<Font>("Fonts/Rye-Regular");label.fontSize=88;
                var r=label.GetComponent<MeshRenderer>();var ink=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=label.font.material.mainTexture};
                assets.Add(ink);r.sharedMaterial=ink;
                label.characterSize=width/r.localBounds.size.x;
            }
            Sign("BLACKJACK",new(-1.2f,5.32f,-2.66f),2.38f);
            Sign("BLACKJACK UPSTAIRS",new(3.57f,3.43f,2.63f),1.67f);
        }
    }
}
