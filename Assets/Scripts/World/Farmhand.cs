using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed class Farmhand : MonoBehaviour
    {
        readonly Transform[] hips=new Transform[2], knees=new Transform[2], feet=new Transform[2];
        readonly Transform[] shoulders=new Transform[2], elbows=new Transform[2], eyes=new Transform[2];
        readonly List<Object> resources=new();
        internal void OwnShadow(Material material)=>resources.Add(material);
        Transform head,torso;
        public Transform Grip {get;private set;}
        Vector3 last;
        bool attendant;
        Material shirtFabric,trousers,complexion,locks,hatFabric;
        Transform strawHat,cap,bib,rotor,lashes;
        Material boots,trim;
        readonly Transform[] hats=new Transform[8],styles=new Transform[8],faces=new Transform[8],layers=new Transform[8];
        internal void Style(int id)
        {
            int hat=(id>>9)&7,cut=(id>>12)&7,top=(id>>15)&7,face=(id>>24)&7;
            DressVisitor(FarmerStyle.Shirt(id),FarmerStyle.Skin(id),FarmerStyle.Hair(id),
                FarmerStyle.Pants(id),hat==1,top==0 || top==2,1);
            bool woman=(id&FarmerStyle.Female)!=0;
            transform.localScale=woman?new(.91f,.98f,1):Vector3.one;
            torso.localScale=woman?new(.94f,1,.96f):Vector3.one;
            head.localScale=woman?new(.97f,1,.99f):Vector3.one;
            lashes.gameObject.SetActive(woman);
            for(int i=0;i<2;i++)
            {
                var arm=shoulders[i];
                arm.localPosition=new((i*2-1)*(woman?.246f:.272f),1.264f,0);
                arm.localScale=woman?new(.88f,1,.89f):Vector3.one;
            }
            boots.color=FarmerStyle.Boots(id);
            trim.color=FarmerStyle.HatColor(id);
            if((id>>27&7)!=0)hatFabric.color=trim.color;
            bib.gameObject.SetActive(top<2);
            shirtFabric.SetFloat("_Pattern",top==4?1:top==5?2:0);
            for(int i=0;i<8;i++)
            {
                if(hats[i])hats[i].gameObject.SetActive(hat==i);
                if(styles[i])
                {
                    styles[i].gameObject.SetActive(cut==i);
                    styles[i].localScale=hat==7?Vector3.one:new Vector3(.96f,.82f,.94f);
                }
                if(faces[i])faces[i].gameObject.SetActive(face==i);
                if(layers[i])layers[i].gameObject.SetActive(top==i);
            }
        }
        internal void SpinPropeller(float dt)
        {
            if(rotor && rotor.gameObject.activeInHierarchy)rotor.Rotate(0,dt*(155+motion*400),0);
        }
        internal void DressVisitor(Color shirt, Color skin, Color hair, Color pants, bool baseball, bool checks, float height)
        {
            shirtFabric.color=shirt;
            shirtFabric.SetFloat("_Plaid",checks?1:0);
            trousers.color=pants;
            complexion.color=skin;
            locks.color=hair;
            hatFabric.color=Color.Lerp(shirt,Color.white,.48f);
            strawHat.gameObject.SetActive(!baseball);
            cap.gameObject.SetActive(baseball);
            transform.localScale=new(1.95f-height,height,1);
        }
        float step,motion,clock,gaze;
        const float Tau=PI*2;

        static Transform Joint(Transform parent,string label,Vector3 position)
        {
            var t=new GameObject(label).transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            return t;
        }

        public static Transform Create(Transform parent,bool host,bool clerk=false,bool deputy=false,bool dealer=false,bool shopper=false,bool player=false)
        {
            var root=Joint(parent,host?"Host":"Farmhand",default);
            root.gameObject.SetActive(false);
            var actor=root.gameObject.AddComponent<Farmhand>();
            actor.attendant=clerk;
            actor.Outfit(host,deputy,dealer,shopper||player,player);
            return root;
        }

        // Bake the pattern pieces together by bone and fabric, preserving articulation.
        void Outfit(bool host,bool deputy,bool dealer,bool shopper,bool player)
        {
            var pieces=new Dictionary<(Transform,Material),FarmCraft>();
            FarmCraft Piece(Transform t,Material m)
            {
                if(!pieces.TryGetValue((t,m),out var f))pieces[(t,m)]=f=new FarmCraft();
                return f;
            }
            Material Dye(Color c,bool plaid=false)
            {
                var m=new Material(Resources.Load<Shader>("OrchardWorkwear")){color=c,
                    mainTexture=Resources.Load<Texture2D>("Textures/Generated/WorkDenim")};
                m.SetFloat("_Plaid",plaid?1:0);
                resources.Add(m);
                return m;
            }
            Material Tint(Color c,float sheen=0)
            {
                var m=FarmWorld.Mat(c,sheen);resources.Add(m);return m;
            }
            var shirt=Dye(dealer?new Color(.98f,.88f,.71f):deputy?new Color(.25f,.31f,.405f):attendant?host?new Color(.18f,.61f,.55f):new Color(.96f,.65f,.23f):host?new(.83f,.24f,.083f):new(.073f,.53f,.417f),!deputy&&!dealer);
            var denim=Dye(dealer?new Color(.17f,.042f,.056f):deputy?new Color(.062f,.104f,.18f):attendant?host?new Color(.52f,.14f,.066f):new Color(.05f,.31f,.233f):host?new(.127f,.281f,.414f):new(.172f,.224f,.278f));
            var skin=Tint(host?new(.78f,.462f,.261f):new(.59f,.307f,.179f));
            var hair=Tint(host?new(.254f,.093f,.039f):new(.115f,.057f,.048f));
            var boot=Tint(new(.305f,.14f,.059f));
            var ink=Tint(new(.059f,.035f,.036f));
            var linen=Tint(new(.99f,.828f,.574f));
            var brass=Tint(new(.94f,.612f,.217f),.42f);
            var straw=FarmWorld.Mat(new Color(1.13f,.912f,.604f),0,
                Resources.Load<Texture2D>("Textures/Generated/BaledStraw"),null,new(3,1));
            resources.Add(straw);

            // Each pattern ring stores height, lateral radius, depth and forward offset.
            void Form(Transform t,Material m,params Vector4[] rings)
            {
                Piece(t,m).Skin(32,rings.Length-1,(u,v)=>{
                    var r=rings[RoundToInt(v*(rings.Length-1))];
                    float a=Tau*u;
                    return new Vector3(Sin(a)*r.y,r.x,r.w-Cos(a)*r.z);
                },true);
            }
            void Oval(Transform t,Material m,Vector3 center,Vector3 radius,float tilt=0)
            {
                var q=Quaternion.Euler(0,0,tilt);
                Piece(t,m).Skin(18,12,(u,v)=>{
                    float a=Tau*u,b=(v-.5f)*PI;
                    return center+q*new Vector3(Cos(b)*Sin(a)*radius.x,Sin(b)*radius.y,-Cos(b)*Cos(a)*radius.z);
                },true);
            }
            void Cord(Transform t,Material m,Vector3 from,Vector3 to,float radius)
            {
                var guide=Abs((to-from).normalized.z)>.9f?Vector3.up:Vector3.forward;
                Piece(t,m).Tube(2,v=>Vector3.Lerp(from,to,v),radius,guide);
            }

            torso=Joint(transform,"Jacket",new(0,.86f,0));
            Form(torso,shirt,new(.03f,.174f,.144f,0),new(.23f,.239f,.174f,.008f),
                new(.4f,.25f,.16f,0),new(.452f,.241f,.152f,0),new(.488f,.193f,.136f,0),
                new(.508f,.125f,.118f,0),new(.51f,0,0,0));
            Form(torso,denim,new(-.064f,0,0,0),new(-.038f,.187f,.125f,0),
                new(.028f,.24f,.171f,0),new(.12f,.248f,.19f,.006f),new(.2f,.236f,.185f,.012f),
                new(.218f,.239f,.187f,.011f),new(.222f,.222f,.17f,.01f));
            bib=player?Joint(torso,"Overalls",default):torso;
            if(player)
            {
                // A flat-cut denim bib with a straight hem and stitched pocket.
                Piece(bib,denim).Skin(12,6,(u,v)=>new((u-.5f)*(.36f-v*.045f),.16f+v*.209f,.194f));
                Cord(bib,linen,new(-.157f,.365f,.195f),new(.157f,.365f,.195f),.0025f);
            }
            else Oval(bib,denim,new(0,.259f,.151f),new(.18f,.142f,.048f));
            Oval(torso,skin,new(0,.528f,0),new(.106f,.114f,.107f));
            Cord(bib,brass,new(-.079f,.317f,.197f),new(.079f,.317f,.197f),.004f);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                Cord(bib,brass,new(s*.076f,.316f,.197f),new(s*.07f,.251f,.199f),.003f);
                Cord(bib,brass,new(s*.07f,.251f,.199f),new(0,.226f,.199f),.003f);
                Piece(bib,denim).Tube(28,v=>new(s*(.129f+.024f*Sin(v*PI)),.334f+.142f*Sin(v*PI),.165f*Cos(v*PI)),.035f,Vector3.right);
                Oval(bib,brass,new(.129f*s,.348f,.19f),Vector3.one*.019f);
                Oval(torso,shirt,new(.068f*s,.453f,.117f),new(.051f,.059f,.032f),s*36);
                var upper=hips[i]=Joint(transform,"Hip",new(.122f*s,.863f,0));
                var lower=knees[i]=Joint(upper,"Knee",new(0,-.371f,0));
                var foot=feet[i]=Joint(lower,"Ankle",new(0,-.35f,0));
                Form(upper,denim,new(-.422f,0,0,0),new(-.393f,.084f,.099f,0),new(-.36f,.099f,.102f,.009f),
                    new(-.265f,.103f,.113f,.003f),new(-.111f,.112f,.124f,0),new(.041f,.119f,.139f,0),new(.082f,0,0,0));
                Form(lower,denim,new(-.292f,.087f,.092f,0),new(-.266f,.113f,.113f,0),new(-.215f,.112f,.111f,0),
                    new(-.204f,.099f,.097f,0),new(-.15f,.105f,.105f,0),new(-.067f,.093f,.099f,0),new(.018f,.091f,.098f,.009f),new(.062f,0,0,0));
                Cord(upper,boot,new(s*.108f,-.24f,0),new(s*.119f,-.025f,0),.005f);
                Form(foot,boot,new(-.106f,.117f,.184f,.061f),new(-.076f,.12f,.183f,.06f),new(-.032f,.114f,.162f,.044f),
                    new(.002f,.103f,.127f,.023f),new(.058f,.103f,.099f,0),new(.106f,.109f,.106f,0),new(.119f,.097f,.103f,0));
                Form(foot,ink,new(-.14f,0,0,.058f),new(-.138f,.117f,.188f,.061f),new(-.104f,.123f,.19f,.06f),new(-.099f,.116f,.184f,.059f));
                for(int j=0;j<3;j++)
                    Cord(foot,linen,new(-.053f,-.027f+j*.02f,.189f-j*.026f),new(.053f,-.027f+j*.02f,.189f-j*.026f),.005f);
                var arm=shoulders[i]=Joint(transform,"Shoulder",new(s*.272f,1.264f,0));
                var elbow=elbows[i]=Joint(arm,"Elbow",new(0,-.293f,0));
                Form(arm,shirt,new(-.278f,.087f,.089f,0),new(-.26f,.099f,.1f,0),new(-.204f,.089f,.094f,0),
                    new(-.117f,.092f,.104f,0),new(0,.108f,.12f,0),new(.065f,.081f,.092f,0),new(.098f,0,0,0));
                Form(elbow,shirt,new(-.161f,.077f,.077f,0),new(-.153f,.092f,.092f,0),new(-.113f,.094f,.095f,0),
                    new(-.106f,.08f,.085f,0),new(-.03f,.09f,.093f,0),new(.052f,.086f,.087f,0),new(.08f,0,0,0));
                Oval(elbow,skin,new(0,-.18f,0),new(.069f,.106f,.067f));
                Oval(elbow,skin,new(0,-.286f,0),new(.071f,.092f,.08f));
                Oval(elbow,skin,new(-s*.054f,-.276f,.052f),new(.03f,.049f,.032f),s*24);
                for(int j=0;j<4;j++)Oval(elbow,skin,new(-s*.026f,-.337f,.049f-.032f*j),new(.041f,.044f,.02f));
                if(i==0)Grip=Joint(elbow,"Parcel grip",new(0,-.335f,0));
            }
            head=Joint(transform,"Head",new(0,1.578f,0));
            Form(head,skin,new(-.194f,0,0,.051f),new(-.177f,.106f,.102f,.04f),
                new(-.131f,.175f,.151f,.025f),new(-.062f,.217f,.201f,.012f),
                new(.01f,.22f,.203f,0),new(.123f,.214f,.199f,0),new(.181f,.175f,.167f,0),new(.206f,0,0,0));
            var crop=player?styles[0]=Joint(head,"Crop",default):head;
            Oval(crop,hair,new(0,.028f,-.086f),new(.226f,.214f,.174f));
            Oval(head,skin,new(0,-.043f,.209f),new(.047f,.045f,.047f));
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                Oval(head,skin,new(.212f*s,-.032f,0),new(.046f,.067f,.037f),s*-14);
                Oval(crop,hair,new(.194f*s,.066f,.075f),new(.036f,.109f,.061f),s*-10);
                Oval(crop,hair,new(.117f*s,.128f,.139f),new(.104f,.046f,.056f),s*19);
                var eye=eyes[i]=Joint(head,"Eye",new(.085f*s,.001f,.189f));
                Oval(eye,ink,default,new(.023f,.034f,.019f));
                Oval(eye,linen,new(-.007f,.014f,.015f),Vector3.one*.007f);
                Oval(head,hair,new(.087f*s,.066f,.187f),new(.053f,.014f,.015f),s*-7);
                if(player)continue;
                if(host)Oval(head,hair,new(.045f*s,-.087f,.213f),new(.058f,.025f,.02f),s*-11);
                else Piece(head,brass).Tube(32,t=>new(.088f*s+.069f*Sin(Tau*t),.001f+.064f*Cos(Tau*t),.221f),.006f,Vector3.forward);
            }
            if(!host && !player)Cord(head,brass,new(-.025f,0,.222f),new(.025f,0,.222f),.006f);
            Piece(head,ink).Tube(14,v=>new(.106f*(v-.5f),-.127f+.016f*Pow(2*v-1,2),.189f),.006f,Vector3.forward);
            var hat=Joint(head,"Field hat",new(0,.132f,-.014f));
            hat.localRotation=Quaternion.Euler(-5,0,host?-4:5);
            if(shopper)
            {
                shirtFabric=shirt;trousers=denim;locks=hair;hatFabric=straw;complexion=skin;
                strawHat=hat;
                cap=Joint(head,"Ball cap",hat.localPosition);
                cap.localRotation=Quaternion.Euler(-6,0,3);
                trim=player?Dye(new(.18f,.34f,.55f)):denim;
                Form(cap,trim,new(-.015f,.242f,.242f,0),new(.066f,.232f,.226f,0),
                    new(.138f,.168f,.167f,0),new(.164f,.06f,.064f,0),new(.168f,0,0,0));
                Oval(cap,trim,new(0,-.014f,.219f),new(.207f,.014f,.161f));
                Oval(cap,linen,new(0,.057f,.22f),new(.061f,.038f,.01f));
                Oval(cap,brass,new(0,.163f,0),Vector3.one*.014f);
            }
            if(dealer)
            {
                var felt=Dye(new(.033f,.24f,.145f));
                Form(hat,felt,new(-.014f,.242f,.233f,0),new(.046f,.238f,.231f,0),new(.054f,.223f,.222f,0));
                Oval(hat,felt,new(0,-.011f,.203f),new(.231f,.013f,.177f));
                for(int s=-1;s<=1;s+=2)
                    Oval(torso,ink,new(s*.049f,.452f,.176f),new(.052f,.041f,.022f),s*17);
                Oval(torso,brass,new(0,.455f,.198f),Vector3.one*.022f);
            }
            else if(attendant)
            {
                Form(hat,denim,new(-.02f,.24f,.236f,0),new(.071f,.226f,.22f,0),
                    new(.13f,.17f,.166f,0),new(.164f,.065f,.063f,0),new(.165f,0,0,0));
                Oval(hat,boot,new(0,-.016f,.21f),new(.222f,.017f,.158f));
                Oval(hat,brass,new(0,.055f,.225f),new(.049f,.039f,.012f));
                Oval(hat,brass,new(0,.166f,0),Vector3.one*.022f);
            }
            else
            {
                Piece(hat,straw).Skin(56,8,(u,v)=>{
                    float a=u*Tau;
                    float r=.235f+.125f*Sin(v*PI);
                    return new(r*Sin(a),.009f*Cos(v*PI)-.022f*Cos(2*a)*Sin(v*PI),r*Cos(a));
                },true);
                Form(hat,straw,new(-.015f,.249f,.245f,0),new(.045f,.233f,.232f,0),new(.142f,.203f,.211f,0),
                    new(.172f,.17f,.173f,0),new(.175f,.138f,.152f,0),new(.135f,0,0,0));
                Form(hat,boot,new(.011f,.25f,.246f,0),new(.06f,.237f,.235f,0));
                Piece(hat,boot).Tube(56,t=>new(.36f*Sin(Tau*t),-.022f*Cos(2*Tau*t),.36f*Cos(Tau*t)),.006f,Vector3.up);
                Oval(hat,brass,new(.052f,.036f,.239f),Vector3.one*.018f);
            }
            if(deputy)
            {
                Oval(transform,brass,new(-.131f,1.284f,.182f),new(.048f,.062f,.017f));
                Oval(transform,ink,new(.137f,1.288f,.183f),new(.065f,.029f,.02f));
            }
            if(player)
            {
                boots=boot;
                lashes=Joint(head,"Lashes",default);
                foreach(int side in new[]{-1,1})
                    Oval(lashes,ink,new(.106f*side,.022f,.204f),new(.025f,.005f,.006f),side*24);
                hats[0]=hat;hats[1]=cap;
                for(int i=2;i<7;i++)hats[i]=Joint(head,"Headwear "+i,hat.localPosition);
                var beanie=hats[2];
                beanie.localPosition+=Vector3.up*.028f;
                var red=Dye(new(.92f,.095f,.052f));
                var blue=Dye(new(.05f,.38f,.92f));
                var yellow=Dye(new(1,.7f,.045f));
                var panels=new[]{red,blue,yellow,trim};
                for(int i=0;i<8;i++)
                {
                    int k=i;
                    Piece(beanie,panels[i%4]).Skin(8,10,(u,v)=>{
                        float a=(u+k)*Tau/8,b=v*PI/2;
                        return new(.249f*Cos(b)*Sin(a),.174f*Sin(b),-.246f*Cos(b)*Cos(a));
                    },true);
                }
                Form(beanie,trim,new(-.02f,.25f,.25f,0),new(.014f,.25f,.25f,0));
                Oval(beanie,yellow,new(0,-.009f,.22f),new(.204f,.014f,.159f));
                Cord(beanie,brass,new(0,.165f,0),new(0,.274f,0),.014f);
                rotor=Joint(beanie,"Propeller",new(0,.274f,0));
                rotor.localRotation=Quaternion.Euler(-14,0,4);
                Oval(rotor,brass,default,Vector3.one*.029f);
                for(int k=-1;k<=1;k+=2)
                    Oval(rotor,k<0?red:blue,new(k*.107f,0,0),new(.108f,.014f,.047f),k*5);
                Form(hats[3],trim,new(-.031f,.244f,.244f,0),new(.09f,.236f,.22f,0),new(.197f,.14f,.138f,0),new(.216f,0,0,0));
                Form(hats[3],trim,new(-.041f,.251f,.251f,0),new(.039f,.253f,.25f,0),new(.046f,.236f,.234f,0));
                Oval(hats[3],linen,new(0,.227f,0),Vector3.one*.06f);
                Form(hats[4],trim,new(0,.323f,.329f,0),new(.026f,.315f,.317f,0),new(.123f,.219f,.22f,0),new(.188f,.207f,.207f,0),new(.189f,0,0,0));
                Form(hats[4],linen,new(.084f,.261f,.261f,0),new(.102f,.243f,.243f,0));
                Form(hats[5],trim,new(-.012f,.25f,.235f,0),new(.2f,.197f,.205f,0),new(.217f,.123f,.161f,0),new(.181f,0,0,0));
                Vector3 Brim(float u,float v)=>new(Sin(u*Tau)*(.225f+v*.174f),.117f*v*Pow(Sin(u*Tau),4),-Cos(u*Tau)*(.22f+v*.135f));
                Piece(hats[5],trim).Skin(48,4,Brim);
                Piece(hats[5],trim).Skin(48,4,(u,v)=>Brim(u,v)-Vector3.up*.007f,true);
                Piece(hats[5],trim).Tube(48,u=>Brim(u,1),.008f,Vector3.up);
                Form(hats[5],boot,new(.01f,.253f,.24f,0),new(.068f,.24f,.235f,0));
                Oval(hats[5],brass,new(0,.039f,.239f),new(.042f,.03f,.009f));
                Form(hats[6],trim,new(-.017f,.245f,.245f,0),new(.153f,.23f,.234f,0),new(.165f,0,0,0));
                Oval(hats[6],boot,new(0,-.014f,.222f),new(.224f,.018f,.152f));
                Oval(hats[6],brass,new(0,.058f,.237f),new(.045f,.041f,.009f));
                for(int i=1;i<7;i++)
                {
                    var style=styles[i]=Joint(head,"Hairstyle "+i,default);
                    Oval(style,hair,new(0,.032f,-.082f),new(.23f,.202f,.171f));
                    Oval(style,hair,new(0,.134f,.006f),new(.224f,.092f,.221f));
                    if(i==1)continue;
                    for(int k=-1;k<=1;k+=2)
                        Oval(style,hair,new(k*.207f,.051f,.064f),new(.032f,.107f,.073f),k*-11);
                    if(i==2)Oval(style,hair,new(-.03f,.151f,.144f),new(.19f,.061f,.081f),-15);
                    if(i==4)
                    {
                        foreach(int side in new[]{-1,1})
                        {
                            for(int j=0;j<9;j++)
                                Oval(style,hair,new(side*(.19f+.018f*Sin(j*2.5f)),.09f-j*.05f,.114f+j*.01f),
                                    new(.057f-.002f*j,.061f,.054f),side*(j%2==0?27:-27));
                            Oval(style,shirt,new(side*.19f,-.322f,.193f),new(.04f,.016f,.041f));
                            Oval(style,hair,new(side*.19f,-.37f,.195f),new(.034f,.045f,.034f),side*6);
                            Oval(style,hair,new(side*.091f,.112f,.16f),new(.109f,.049f,.061f),side*-20);
                        }
                    }
                    if(i==3)
                        for(int k=0;k<15;k++){
                            float a=Tau*k/15;
                            Oval(style,hair,new(.187f*Sin(a),.125f+.018f*Sin(4*a),.172f*Cos(a)),Vector3.one*(i==3?.066f:.083f));
                        }
                    if(i==5)
                        for(int k=-4;k<=4;k++){
                            float a=k*.46f;
                            Oval(style,hair,new(.199f*Sin(a),-.095f,-.169f*Cos(a)),new(.066f,.246f,.079f),Sin(a)*7);
                        }
                    if(i==6){
                        Oval(style,hair,new(0,.015f,-.269f),new(.104f,.114f,.098f));
                        Oval(style,hair,new(0,-.145f,-.309f),new(.078f,.176f,.069f));
                        Oval(style,trim,new(0,-.058f,-.283f),new(.1f,.033f,.081f));
                    }
                }
                for(int i=0;i<7;i++)
                {
                    var face=faces[i]=Joint(head,"Accessories "+i,default);
                    for(int k=-1;k<=1;k+=2)
                    {
                        if(i==0 || i==1 || i==5){
                            Piece(face,i==0?brass:ink).Tube(32,t=>new(.088f*k+.071f*Sin(Tau*t),.001f+.064f*Cos(Tau*t),.224f),.007f,Vector3.forward);
                            Cord(face,ink,new(.159f*k,.015f,.223f),new(.222f*k,.008f,0),.006f);
                            if(i==1)Oval(face,ink,new(.088f*k,0,.223f),new(.069f,.061f,.011f));
                        }
                        if(i==2 || i==3 || i==5)Oval(face,hair,new(.048f*k,-.088f,.211f),new(.061f,.027f,.022f),k*-12);
                        if(i==3 || i==4 || i==5)Oval(face,hair,new(.128f*k,-.123f,.113f),new(.078f,.095f,.063f),k*-22);
                        if(i==6)Oval(face,brass,new(.235f*k,-.077f,.036f),Vector3.one*.019f);
                    }
                    if(i==0 || i==1 || i==5)Cord(face,ink,new(-.025f,0,.225f),new(.025f,0,.225f),.006f);
                    if(i==3 || i==4 || i==5)Oval(face,hair,new(0,-.191f,.097f),new(.152f,i==4?.098f:.06f,.088f));
                }
                var vest=layers[6]=Joint(torso,"Vest",default);
                var hood=layers[7]=Joint(torso,"Hood",default);
                Oval(hood,shirt,new(0,.456f,-.12f),new(.265f,.119f,.17f));
                for(int k=-1;k<=1;k+=2)
                {
                    Piece(vest,denim).Skin(10,6,(u,v)=>{
                        float a=.18f+u*1.52f;
                        return new(k*.263f*Sin(a),.125f+v*(.296f+.05f*Sin(PI*u)),.208f*Cos(a));
                    },k<0);
                    Oval(vest,brass,new(.081f*k,.31f,.193f),Vector3.one*.014f);
                    Cord(hood,linen,new(.07f*k,.476f,.159f),new(.055f*k,.282f,.185f),.008f);
                    Oval(hood,brass,new(.055f*k,.282f,.185f),Vector3.one*.012f);
                }
            }
            foreach(var piece in pieces)
            {
                var mesh=piece.Value.Bake("Orchard clothing");
                resources.Add(mesh);
                FarmCraft.Mount(piece.Key.Item1,mesh,piece.Key.Item2,default);
            }
            clock=host?.13f:1.51f;
        }

        void OnEnable(){last=transform.position;motion=step=0;}

        internal void AcceptTrophy(float t,float lift,float walk)
        {
            float stride=Sin(t*8)*walk;
            for(int i=0;i<2;i++)
            {
                float swing=(2*i-1)*stride;
                hips[i].localRotation=Quaternion.Euler(27*swing,0,0);
                knees[i].localRotation=Quaternion.Euler(18*Max(0,swing),0,0);
                shoulders[i].localRotation=Quaternion.Euler(-20*swing-107*lift,0,(2*i-1)*(9+14*lift));
                elbows[i].localRotation=Quaternion.Euler(-12-34*lift,0,0);
                eyes[i].localScale=new(1,Max(.08f,Clamp01(Abs(Repeat(t,3.3f)-.6f)*14)),1);
            }
            head.localRotation=Quaternion.Euler(-13*lift+4*Sin(t*3),-18*lift+9*Sin(1.8f*t),-4*lift);
            Grip.rotation=transform.rotation;
        }

        internal void Aim(float lift,float kick,float surrender,float speak)
        {
            enabled=false;
            head.localRotation=Quaternion.Euler(3-6*kick+3*speak,4,0);
            for(int i=0;i<2;i++)
            {
                int side=i*2-1;
                float aim=lift*(i==0?75:60);
                shoulders[i].localRotation=Quaternion.Euler(-12-aim+kick*9-surrender*67,side*lift*-17,side*(9-15*lift+28*surrender));
                elbows[i].localRotation=Quaternion.Euler(-19-lift*5-kick*23-surrender*70,0,0);
                hips[i].localRotation=Quaternion.Euler(8*side,0,side*9);
                knees[i].localRotation=Quaternion.Euler(7,0,0);
            }
            Grip.rotation=transform.rotation*Quaternion.Euler(64*(1-lift)-kick*17,0,0);
        }

        internal void Knockdown(float flinch,float buckle,float fall,float rest)
        {
            // The knees fold first, then one leg extends as the shoulders hit the dirt.
            head.localRotation=Quaternion.Euler(-21*flinch+13*buckle+6*rest,23*fall,-12*rest);
            torso.localRotation=Quaternion.Euler(-7*flinch,9*flinch,0);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                float bend=(i==0?23:6)*rest+39*buckle;
                hips[i].localRotation=Quaternion.Euler(-bend+8*s*(1-fall),0,s*(9+5*fall));
                knees[i].localRotation=Quaternion.Euler(2*bend+7*(1-fall),0,0);
                feet[i].localRotation=Quaternion.Euler(-bend*.76f,s*21*rest,0);
                eyes[i].localScale=new(1,.07f,1);
                shoulders[i].localRotation=Quaternion.Euler(-8-57*flinch,0,s*(12+fall*(i==0?43:20)));
                elbows[i].localRotation=Quaternion.Euler(-14-34*buckle-9*s,0,0);
            }
        }

        internal bool AtCardTable;
        internal float DealStarted=-10;
        void LateUpdate()
        {
            float dt=AtCardTable?Time.unscaledDeltaTime:Time.deltaTime;
            if(dt<=0)return;
            SpinPropeller(dt);
            float travel=Vector3.Distance(last,transform.position);
            last=transform.position;
            // Ignore spawn and network corrections when advancing the stride.
            if(travel>Max(.75f,dt*12))travel=0;
            clock+=dt;
            step=Repeat(step+travel*4.4f,Tau);
            motion=MoveTowards(motion,Clamp01(travel/(dt*1.48f)),dt*7);
            float bob=motion*.027f*Cos(step*2);
            torso.localPosition=new(0,.86f+bob+.005f*Sin(clock*2.4f),0);
            torso.localRotation=Quaternion.Euler(3*motion,7*motion*Sin(step),-3*motion*Cos(step));
            head.localPosition=new(0,1.578f+bob,.009f*motion);
            head.localRotation=Quaternion.Euler(2*Sin(clock*2),7*Sin(clock*1.37f),2*motion*Cos(step));
            float blink=Clamp01(Abs(Repeat(clock,3.57f)-.14f)*14);
            for(int i=0;i<2;i++)
            {
                float phase=step+i*PI;
                float angle=29*motion*Sin(phase);
                float flex=35*motion*Max(0,-Cos(phase));
                hips[i].localRotation=Quaternion.Euler(angle-flex*.44f,0,0);
                knees[i].localRotation=Quaternion.Euler(flex,0,0);
                feet[i].localRotation=Quaternion.Euler(-angle-.26f*flex,0,0);
                shoulders[i].localRotation=Quaternion.Euler(-angle*.75f+6,0,(i*2-1)*10);
                elbows[i].localRotation=Quaternion.Euler(-14-motion*8-angle*.23f,0,0);
                eyes[i].localScale=new(1,Max(.065f,blink),1);
            }
            if(attendant && GameManager.Instance?.Player?.View is Transform view)
            {
                Vector3 visitor=transform.InverseTransformPoint(view.position);
                float yaw=visitor.z>0 && visitor.sqrMagnitude<40?Clamp(Atan2(visitor.x,visitor.z)*Rad2Deg,-48,48):0;
                gaze=MoveTowardsAngle(gaze,yaw,dt*84);
                head.localRotation=Quaternion.Euler(4+3*Sin(clock*2),gaze,2);
                for(int i=0;i<2;i++)
                {
                    shoulders[i].localRotation=Quaternion.Euler(-24,0,(i*2-1)*13);
                    elbows[i].localRotation=Quaternion.Euler(-65+2*Sin(clock*2+i),0,0);
                }
            }
            if(AtCardTable)
            {
                float reach=Sin(PI*Clamp01((Time.unscaledTime-DealStarted)/.49f));
                head.localRotation=Quaternion.Euler(5+2*Sin(clock*2)+reach*14,6*Sin(clock)+reach*13,1);
                shoulders[1].localRotation=Quaternion.Euler(-24-reach*25,reach*21,13-reach*11);
                elbows[1].localRotation=Quaternion.Euler(-65+reach*29,0,0);
            }
            Grip.rotation=transform.rotation*Quaternion.Euler(7*motion*Sin(step-.55f),0,-3);
        }

        void OnDestroy(){foreach(var resource in resources)Destroy(resource);}
    }
}
