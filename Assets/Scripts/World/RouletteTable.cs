using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed class RouletteTable : YardMesh
    {
        static readonly int[] Order={0,32,15,19,4,21,2,25,17,34,6,27,13,36,11,30,8,23,10,5,24,16,33,1,20,14,31,9,22,18,29,7,28,12,35,3,26};
        static readonly Color Gold=new(.94f,.52f,.115f), Wood=new(.61f,.226f,.097f,.4f),
            Dark=new(.045f,.028f,.04f,.7f), Felt=new(.021f,.241f,.157f,.75f),
            Cream=new(1,.86f,.52f), Scarlet=new(.81f,.043f,.032f,.8f);
        public static int PocketCount=>Order.Length;
        static readonly float Step=360f/PocketCount;
        public static int DrawPocket()=>Random.Range(0,PocketCount);
        public static int WinningPockets(int color)=>color==2?1:(PocketCount-1)/2;
        Material signInk;
        Transform wheel,ball,dealerHead;
        bool greeted;
        public Vector3 Center=>wheel.position;
        public bool Near(Vector3 p)=>(p-(Center-Y)).sqrMagnitude<6.76f;
        public static int Number(int slot)=>Order[slot];
        public static int ColorIndex(int slot)=>slot==0?2:(slot%2==1?0:1);
        public static int Multiplier(int color)=>color==2?36:2;
        public static int Net(int slot,int color,int stake)=>ColorIndex(slot)==color?stake*(Multiplier(color)-1):-stake;
        static Vector3 Radial(float degrees)=>new(Sin(degrees*Deg2Rad),0,Cos(degrees*Deg2Rad));

        void Band(Vector3 center,float r0,float y0,float r1,float y1,Color tint,int count=96,float start=0,float angle=360)
        {
            int a=vertices.Count;
            for(int i=0;i<=count;i++)
            {
                float u=i/(float)count;
                var dir=Radial(start+u*angle);
                Point(center+dir*r0+Y*y0,tint,u,0);
                Point(center+dir*r1+Y*y1,tint,u,1);
                int k=a+2*i;
                if(i>0)Quad(k-2,k-1,k+1,k);
            }
        }

        TextMesh Label(Transform parent,string value,Vector3 position,Quaternion rotation,float width,float height)
        {
            var text=new GameObject(value).AddComponent<TextMesh>();
            text.transform.SetParent(parent,false);
            text.transform.localPosition=position;
            text.transform.localRotation=rotation;
            text.font=Resources.Load<Font>("Fonts/Rye-Regular");
            text.fontSize=72;text.anchor=TextAnchor.MiddleCenter;text.color=Palette.Cream;
            var renderer=text.GetComponent<Renderer>();
            if(!signInk)signInk=new Material(Resources.Load<Shader>("PaintedLetters")){mainTexture=text.font.material.mainTexture};
            renderer.sharedMaterial=signInk;
            text.text=value;
            var size=renderer.localBounds.size;
            text.characterSize*=Min(width/Max(.001f,size.x),height/Max(.001f,size.y));
            return text;
        }

        public void Build()
        {
            finish=new Material(Resources.Load<Shader>("WagonFinish"));
            finish.mainTexture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            finish.SetTexture("_Wood",Resources.Load<Texture2D>("Textures/Generated/CedarGrain"));
            Vector3 origin=Farmhouse.Table;
            StartBatch("The Lucky Harvest",origin,0);
            var basis=root.transform;
            var dealer=Farmhand.Create(basis,true,true,dealer:true);
            dealer.name="House dealer";
            dealer.localPosition=new(.51f,.03f,-1.36f);
            dealer.localRotation=Quaternion.Euler(0,-14,0);
            dealerHead=dealer.Find("Head");
            var body=dealer.gameObject.AddComponent<CapsuleCollider>();
            body.center=Y*.86f;body.height=1.72f;body.radius=.3f;
            dealer.gameObject.SetActive(true);
            var collider=root.AddComponent<BoxCollider>();
            collider.center=Y*.52f;collider.size=new(2.12f,1.055f,2.12f);
            for(int j=0;j<4;j++)
            {
                Vector3 foot=.747f*Radial(45+90*j);
                Band(foot,.098f,.14f,.135f,0,Gold,20);
                Band(foot,.121f,.6f,.073f,.14f,Wood,20);
                Band(foot,.144f,.7f,.122f,.59f,Gold,20);
            }
            Band(default,1.05f,.89f,.88f,.683f,Wood);
            Band(default,1.08f,.91f,1.05f,.89f,Gold);
            Band(default,1.1f,1.02f,1.08f,.91f,Wood);
            Band(default,1.045f,1.062f,1.1f,1.02f,Gold);
            for(int k=0;k<48;k++)
            {
                float angle=7.5f*k;
                Band(default,1.083f,.926f,1.1f,1.011f,k%2==0?Wood:Dark,4,angle,7.3f);
                Band(default,1.094f,.964f,1.098f,.981f,Gold,4,angle+1.9f,3.7f);
            }
            Band(default,1.085f,.918f,1.089f,.931f,Gold);
            Band(default,1.101f,1.008f,1.103f,1.018f,Gold);
            Band(default,.01f,1.062f,1.045f,1.062f,Felt);
            for(int k=0;k<64;k++)
            {
                Band(default,1.022f,1.063f,1.03f,1.063f,Cream,3,5.625f*k,3.75f);
                Band(default,.787f,1.063f,.792f,1.063f,Gold,3,5.625f*k,3.75f);
            }
            Band(default,.99f,1.063f,.998f,1.063f,Cream);
            Band(default,.75f,1.063f,.77f,1.063f,Gold);
            Band(default,.72f,1.105f,.75f,1.063f,Wood);
            Band(default,.69f,1.107f,.72f,1.105f,Gold);
            Band(default,.616f,1.062f,.69f,1.107f,Wood);
            for(int j=0;j<12;j++)
            {
                Vector3 pos=.89f*Radial(30*j+15);
                if(j<2 || j>9)
                {
                    int count=3+j%4;
                    for(int i=0;i<count;i++)
                        Band(pos,.059f,1.079f+.016f*i,.059f,1.063f+.016f*i,i%2==0?Scarlet:Cream,20);
                    Band(pos,0,1.063f+.016f*count,.059f,1.063f+.016f*count,Scarlet,20);
                    for(int edge=0;edge<8;edge++)
                        Band(pos,.046f,1.064f+.016f*count,.059f,1.064f+.016f*count,Cream,3,edge*45,16);
                    Band(pos,.029f,1.064f+.016f*count,.034f,1.064f+.016f*count,Cream,20);
                }
                else Beam(pos+Y*1.064f,new(.045f,.004f,.045f),Gold,Quaternion.Euler(0,45+30*j,0));
            }
            // Mount the sign on the parlor wall, clear of the dealer's face.
            Beam(new(0,2.35f,-2.875f),new(2.92f,.58f,.08f),Gold);
            Beam(new(0,2.35f,-2.823f),new(2.861f,.531f,.04f),Felt);
            Label(basis,"ROULETTE",new(0,2.35f,-2.794f),Quaternion.Euler(0,180,0),2.48f,.361f);
            Label(basis,"F   PLAY",new(0,.873f,1.095f),Quaternion.Euler(0,180,0),.532f,.135f);
            Flush();

            StartBatch("Single zero wheel",origin+Y*1.063f,0);
            wheel=root.transform;
            Band(default,.01f,0,.617f,0,Dark);
            for(int i=0;i<PocketCount;i++)
            {
                float angle=Step*i;
                Color tint=ColorIndex(i) switch {2=>new Color(.025f,.65f,.216f),0=>Scarlet,_=>Dark};
                Band(default,.371f,.003f,.614f,.003f,tint,4,angle-Step*.5f,Step);
                Beam(.428f*Radial(angle-Step*.5f)+Y*.013f,new(.007f,.02f,.126f),Gold,Quaternion.Euler(0,angle-Step*.5f,0));
                Label(wheel,Order[i].ToString(),.552f*Radial(angle)+Y*.006f,Quaternion.Euler(90,180+angle,0),.079f,.057f);
            }
            Band(default,.489f,.008f,.497f,.008f,Gold);
            Band(default,.3f,.054f,.374f,.01f,Gold);
            Band(default,.086f,.133f,.3f,.054f,Wood);
            Band(default,.046f,.169f,.086f,.133f,Gold);
            Band(default,.026f,.27f,.046f,.169f,Gold);
            Band(default,.11f,.127f,.121f,.122f,Cream);
            Band(default,.231f,.082f,.24f,.078f,Gold);
            Band(default,0,.312f,.049f,.27f,Cream,32);
            for(int i=0;i<2;i++)Beam(Y*.231f,new(.383f,.025f,.027f),Gold,Quaternion.Euler(0,90*i,0));
            Flush();
            ball=Coachwork.PrimitivePart(basis,PrimitiveType.Sphere,"Ivory ball",Y*1.105f+Z*.438f,Vector3.one*.066f,FarmWorld.Mat(Color.white));
            ReleaseBuffers();
        }

        float start,travel,ballStart,ballTravel,startRadius,startHeight;
        void Update()
        {
            var game=GameManager.Instance;
            if(!dealerHead || !game || !game.Started || game.Paused || game.RaidActive || !game.Player)return;
            Vector3 p=game.Player.transform.position-Farmhouse.Table;
            if(Abs(p.x)>4.6f || p.z>4 || p.z< -3 || p.y>2.8f){greeted=false;return;}
            if(greeted || p.z>3.27f || game.HUD.PlayingRoulette || game.HUD.Visiting)return;
            greeted=true;
            var d=game.Data;
            game.HUD.Speak(dealerHead,CounterLines.Casino[d.casinoVisits%CounterLines.Casino.Length],4.5f);
            d.casinoVisits=(d.casinoVisits+1)%CounterLines.Casino.Length;
        }

        public void BeginSpin(int slot)
        {
            var from=ball.position-Center;
            startRadius=new Vector2(from.x,from.z).magnitude;
            startHeight=from.y;
            ballStart=Atan2(from.x,from.z)*Rad2Deg;
            // The result determines the relative angle only. Change the table
            // position independently so even a repeated number lands elsewhere.
            float finish=ballStart+Random.Range(38f,322f);
            start=wheel.localEulerAngles.y;
            travel=1080+DeltaAngle(start,finish-slot*Step);
            ballTravel=-1800+DeltaAngle(ballStart,finish);
        }
        public void AnimateSpin(float t)
        {
            float launch=SmoothStep(0,1,InverseLerp(0,.105f,t));
            float settle=SmoothStep(0,1,InverseLerp(.57f,.95f,t));
            wheel.localRotation=Quaternion.Euler(0,start+travel*(1-Pow(1-t,3)),0);
            float bounce=Abs(Sin(t*68))*.03f*4*settle*(1-settle);
            float radius=Lerp(Lerp(startRadius,.643f,launch),.434f,settle);
            float height=Lerp(Lerp(startHeight,.086f,launch),.039f,settle);
            ball.position=Center+Radial(ballStart+ballTravel*(1-Pow(1-t,2.6f)))*radius+Y*(height+bounce);
        }
        protected override void OnDestroy()
        {
            if(ball)Destroy(ball.GetComponent<Renderer>().sharedMaterial);
            if(signInk)Destroy(signInk);
            base.OnDestroy();
        }
    }
}
