using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Transform Block(Transform root,string name,Vector3 at,Vector3 size,Material finish,bool solid=false)
        {
            var t=PrimitivePart(root,PrimitiveType.Cube,name,at,size,finish);
            if(solid)t.gameObject.AddComponent<BoxCollider>();
            return t;
        }
        const int Columns=10, Rows=5, JarsPerRack=Columns*Rows;
        readonly StockJar[] houseReserve=new StockJar[JarsPerRack];
        readonly StockJar[] localGrowers=new StockJar[JarsPerRack];

        readonly Transform[,] shelfRows=new Transform[2,Rows];
        readonly TextMesh[] shelfCards=new TextMesh[2];
        readonly StockJar[][] overflow={new StockJar[JarsPerRack],new StockJar[JarsPerRack]};
        void UpdateWall(GameData d)
        {
            const int units=21;
            int rows=Capacity(d)/(2*Columns*units),slots=rows*Columns;
            for(int side=0;side<2;side++)
            {
                bool dab=side==1;
                var own=dab?localGrowers:houseReserve;
                var other=overflow[side];
                int stock=dab?d.marketDabs:d.marketStock;
                int extra=Mathf.Max(0,(dab?d.marketStock:d.marketDabs)-slots*units);
                StrainLot main=dab?d.shopDabs:d.shopBud,second=dab?d.shopBud:d.shopDabs;
                shelfCards[side].text=extra==0?(dab?"DABS":"BUD"):stock==0?(dab?"BUD":"DABS"):"MIXED";
                for(int row=0;row<Rows;row++)shelfRows[side,row].gameObject.SetActive(row<rows);
                for(int i=0;i<slots;i++)
                {
                    int offset=i*units,reverse=(slots-i-1)*units;
                    int regular=Mathf.Clamp(stock-offset,0,units);
                    int spill=Mathf.Clamp(extra-reverse,0,units);
                    bool useOwn=regular>=spill;
                    own[i].Set(useOwn?regular+spill:0,units,settling,main.At(offset));
                    other[i].Set(useOwn?0:regular+spill,units,settling,second.At(slots*units+reverse));
                }
            }
        }
        void FrameCabinet(Transform rack,Material enamel,Material brass)
        {
            var walnut=Keep(FarmWorld.PbrMat(new Color(.54f,.35f,.26f),"farm_wood",.08f,.012f,new(3,1)));
            var inset=Keep(FarmWorld.PbrMat(new Color(.39f,.26f,.195f),"farm_wood",0,.01f,new(1,2)));
            var shade=Keep(new Material(Resources.Load<Shader>("PaletteParticles")){
                mainTexture=ProceduralArt.SoftParticleTexture,color=new Color(.052f,.023f,.01f,.84f),renderQueue=2987
            });
            // Recess the wall studs behind the case, clear of the glass.
            for(int i=0;i<10;i++)
            {
                float x=(i-4.5f)*.412f;
                Block(rack,"Lining",new(x,1.52f,.211f),new(.411f,2.36f,.042f),inset);
            }
            RoundedPart(rack,"Plinth",new(0,.215f,0),new(4.34f,.4f,.64f),walnut);
            RoundedPart(rack,"Toe",new(0,.066f,0),new(4.43f,.12f,.729f),inset);
            for(int i=-1;i<=1;i++)
            {
                float x=i*1.369f;
                RoundedPart(rack,"Drawer",new(x,.256f,-.325f),new(1.348f,.226f,.045f),enamel);
                RoundedPart(rack,"Pull",new(x,.26f,-.374f),new(.278f,.033f,.044f),brass);
                for(int side=-1;side<=1;side+=2)
                    RoundedPart(rack,"Socket",new(x+.119f*side,.26f,-.356f),new(.047f,.069f,.044f),brass);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=2.128f*side;
                RoundedPart(rack,"Cheek",new(x,1.85f,0),new(.149f,3.21f,.62f),walnut);
                PrimitivePart(rack,PrimitiveType.Cylinder,"Reeded column",new(x,1.846f,-.301f),new(.116f,1.54f,.116f),enamel);
                foreach(float y in new[]{.391f,.463f,2.569f,3.289f,3.361f})
                    PrimitivePart(rack,PrimitiveType.Cylinder,"Ferrule",new(x,y,-.301f),new(.143f,.023f,.143f),brass);
            }
            Block(rack,"Header",new(0,2.996f,.097f),new(4.24f,.89f,.082f),walnut);
            RoundedPart(rack,"Cornice",new(0,3.432f,0),new(4.49f,.115f,.698f),walnut);
            RoundedPart(rack,"Inlay",new(0,3.444f,-.35f),new(4.353f,.018f,.012f),brass);
            RoundedPart(rack,"Valance",new(0,2.554f,0),new(4.22f,.12f,.553f),walnut);
        }

        void BatchDisplay(Transform rack)
        {
            var parts=new System.Collections.Generic.Dictionary<Material,System.Collections.Generic.List<CombineInstance>>();
            foreach(var f in rack.GetComponentsInChildren<MeshFilter>())
            {
                if(!f.sharedMesh || f.GetComponent<TextMesh>())continue;
                var mat=f.GetComponent<MeshRenderer>().sharedMaterial;
                if(!parts.TryGetValue(mat,out var batch))parts[mat]=batch=new();
                batch.Add(new CombineInstance{mesh=f.sharedMesh,transform=rack.worldToLocalMatrix*f.transform.localToWorldMatrix});
                Destroy(f.gameObject);
            }
            foreach(var batch in parts)
            {
                var mesh=new Mesh{name="Reserve display",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(batch.Value.ToArray());
                owned.Add(mesh);
                FarmCraft.Mount(rack,mesh,batch.Key,Vector3.zero);
            }
        }
        void BuildRoad(Material wood,Material teal,Material cream,Material red,Material black,Material brass,Material glow)
        {
            var yard=Group(transform,"Cheefas Spot • Orchard Road");
            var marquee=Group(yard,"Roulette marquee");
            marquee.localPosition=Farmhouse.Site+new Vector3(0,4.14f,7.03f);
            marquee.localRotation=Quaternion.Euler(0,180,0);
            RoundedPart(marquee,"Gilded rim",default,new(8.6f,1.72f,.23f),brass);
            RoundedPart(marquee,"Red enamel",new(0,0,-.14f),new(8.42f,1.56f,.1f),red);
            RoundedPart(marquee,"Black inset",new(0,0,-.21f),new(7.99f,1.17f,.07f),black);
            Letter(marquee,"GAMBLE HERE",new(0,0,-.27f),7.41f,Palette.Cream);
            for(int s=-1;s<=1;s+=2)
            {
                RoundedPart(marquee,"Brace",new(3.6f*s,-.38f,.56f),new(.14f,.2f,1.2f),teal);
                for(int j=-10;j<=10;j++)
                    PrimitivePart(marquee,PrimitiveType.Sphere,"Marquee bulb",new(j*.408f,s*.683f,-.22f),Vector3.one*.112f,glow);
            }
            var paving=Keep(FarmWorld.PbrMat(new Color(.39f,.42f,.51f),"farm_soil",0,.08f,new(6,4)));
            var gravel=Keep(FarmWorld.PbrMat(new Color(.61f,.49f,.37f),"farm_soil",0,.02f,new(2,3)));
            var rock=Keep(FarmWorld.PbrMat(new Color(.58f,.54f,.53f),"farm_soil",0,.04f,new(3,2)));
            var roof=Keep(FarmWorld.Mat(new Color(.12f,.24f,.26f),.27f));
            void Lamp(Transform parent,Vector3 at,float range)
            {
                var l=Group(parent,"Honey light").gameObject.AddComponent<Light>();
                l.transform.localPosition=at;l.color=new(1,.68f,.38f);l.range=range;l.intensity=3;
                RoundedPart(parent,"Lantern",at,new(.31f,.39f,.31f),glow);
                RoundedPart(parent,"Hood",at+Vector3.up*.23f,new(.48f,.1f,.48f),teal);
            }
            void Marker(float x,float z,float yaw,int turn)
            {
                var post=Group(yard,"Cheefas Spot directions");
                post.localPosition=new(x,0,z);post.localRotation=Quaternion.Euler(0,yaw,0);
                RoundedPart(post,"Cedar",new(0,.66f,0),new(.094f,1.32f,.094f),wood);
                RoundedPart(post,"Iron shoe",new(0,.118f,0),new(.105f,.236f,.105f),roof);
                void Face(Transform side,string message,int angle)
                {
                    RoundedPart(side,"Cedar back",new(0,1.124f,-.082f),new(1.68f,.402f,.088f),wood);
                    RoundedPart(side,"Paint",new(0,1.124f,-.13f),new(1.633f,.36f,.018f),teal);
                    Letter(side,message,new(-.145f,1.124f,-.145f),1.177f,Palette.Cream);
                    var pointer=Group(side,"Arrow");pointer.localPosition=new(.621f,1.124f,-.151f);
                    pointer.localRotation=Quaternion.Euler(0,0,angle);
                    RoundedPart(pointer,"Shaft",default,new(.237f,.039f,.017f),cream);
                    for(int s=-1;s<=1;s+=2)
                        RoundedPart(pointer,"Tip",new(.07f,s*.046f,0),new(.145f,.04f,.018f),cream).localRotation=Quaternion.Euler(0,0,-45*s);
                }
                Face(post,"CHEEFAS SPOT",turn);
                var back=Group(post,"Farm directions");
                back.localRotation=Quaternion.Euler(0,180,0);
                Face(back,"BACK TO THE FARM",90);
            }

            // Keep the forecourt clear. Set the timber steps into the existing dirt
            // and ease the turn behind the barn before reaching the crosswalk.
            var trail=Group(yard,"Cedar footpath");
            var timber=Keep(FarmWorld.PbrMat(new Color(.72f,.59f,.46f),"farm_wood",0,.012f,new(1,.48f)));
            Vector3 Route(float depth)
            {
                float bend=Mathf.InverseLerp(29.4f,37.9f,depth);
                return new(Mathf.SmoothStep(-45.35f,-36,bend),0,-depth);
            }
            var last=Route(14.35f);
            for(int i=1;i<=475;i++)
            {
                var next=Route(14.35f+i*.05f);
                if((next-last).sqrMagnitude<.46f*.46f)continue;
                var mid=(last+next)*.5f;
                var rotation=Quaternion.LookRotation(next-last);
                float wobble=Mathf.Sin(i*19.3f);
                var plank=RoundedPart(trail,"Weathered cedar",mid+new Vector3(.038f*wobble,.022f,0),
                    new(1.19f+.068f*wobble,.051f,.315f+.028f*Mathf.Cos(i)),timber);
                plank.localRotation=rotation*Quaternion.Euler(0,2.5f*wobble,0);
                last=next;
            }
            BatchDisplay(trail);
            Marker(-46.56f,-14.93f,158,90);
            Marker(-46.59f,-29.92f,180,145);
            for(int i=-5;i<=5;i++)
                Block(yard,"Asphalt",new(i*17,-.11f,-42),new(17,.28f,8),paving,true);
            for(int i=-22;i<=22;i++)if(i!=-9)
                Block(yard,"Center line",new(i*4,.037f,-42),new(2,.012f,.13f),brass);
            for(int i=-4;i<=4;i++)
                Block(yard,"Crosswalk",new(-36,.045f,-42+i*.88f),new(1.54f,.016f,.31f),gravel);
            Block(yard,"Parking lot",new(-36,-.11f,-51.5f),new(26,.28f,11),paving,true);
            Block(yard,"Pedestrian lane",new(-36,.041f,-51.5f),new(1.48f,.017f,11),gravel);
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<4;j++)
                    Block(yard,"Bay stripe",new(-36+s*(2+j*3.6f),.04f,-51.4f),new(.105f,.013f,6.6f),cream);
                for(int j=0;j<3;j++)RoundedPart(yard,"Wheel stop",new(-36+s*(3.8f+j*3.6f),.14f,-54.8f),new(2,.21f,.26f),brass);
                for(int j=0;j<2;j++)
                {
                    Vector3 p=new(-36+s*12.5f,0,-47-j*9);
                    RoundedPart(yard,"Lamp post",p+Vector3.up*1.8f,new(.14f,3.6f,.14f),teal);
                    Lamp(yard,p+Vector3.up*3.72f,9);
                }
                var portal=Group(yard,s<0?"West tunnel":"East tunnel");
                portal.localPosition=new(s*73,0,-42);portal.localRotation=Quaternion.Euler(0,s*90,0);
                var hill=new FarmCraft();
                Vector3 Crest(float u,float v)
                {
                    float x=u*80-40,z=.18f+v*36;
                    return new(x,FarmWindbreak.Ridge(-s*x,z),z);
                }
                hill.Skin(80,28,Crest,true);
                // A shaped stone face above the arch hides the old flat tunnel end.
                var face=new FarmCraft();
                face.Skin(160,12,(u,v)=>{
                    var edge=Crest(u,0);
                    float opening=Mathf.Abs(edge.x)<5.05f?2+Mathf.Sqrt(Mathf.Max(0,25-edge.x*edge.x)):-.38f;
                    float flare=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.8f,10,Mathf.Abs(edge.x)));
                    float curve=1-v;
                    edge.z-=flare*curve*(3.8f+.8f*Mathf.Sin(edge.x*1.3f)+.45f*Mathf.Cos(edge.x*3+v*5));
                    edge.y=Mathf.Lerp(opening,edge.y,v);
                    return edge;
                },true);
                var stone=Keep(FarmWorld.PbrMat(new Color(.46f,.42f,.37f),"farm_soil",0,.025f,new(16,2)));
                var cutting=Remember(face.Bake("Tunnel cutting"));
                FarmCraft.Mount(portal,cutting,stone,default).gameObject.AddComponent<MeshCollider>().sharedMesh=cutting;
                var slope=Keep(FarmWorld.PbrMat(new Color(.35f,.40f,.22f),"farm_soil",0,.02f,new(12,6)));
                var bank=Remember(hill.Bake("Wooded tunnel ridge"));
                FarmCraft.Mount(portal,bank,slope,default).gameObject.AddComponent<MeshCollider>().sharedMesh=bank;
                Block(portal,"Depth",new(0,3,18),new(11,9,.6f),black,true);
                for(int k=-1;k<=1;k+=2)
                {
                    Block(portal,"Abutment",new(k*5,1,9),new(1.4f,2.1f,18),rock,true);
                    for(int j=0;j<5;j++)
                        PrimitivePart(portal,PrimitiveType.Sphere,"Rock cut",new(k*(10+j*3),0,9+j%2),new(10,15-j*2,18),rock);
                    for(int j=0;j<4;j++)Lamp(portal,new(k*4,2,1+j*4),5);
                }
                for(int i=0;i<19;i++)
                {
                    float angle=(i+.5f)*180/19;
                    Quaternion q=Quaternion.Euler(0,0,angle);
                    Vector3 p=Vector3.up*2+q*Vector3.right*4.8f;
                    Block(portal,"Vault",p+Vector3.forward*9,new(1,.92f,18),rock,true).localRotation=q;
                    RoundedPart(portal,"Arch stone",p,new(1.35f,.79f,.82f),i==9?brass:gravel).localRotation=q;
                }
            }
            var house=Group(yard,"Cheefas Spot");
            house.localPosition=new(-36,0,-57);house.localRotation=Quaternion.Euler(0,180,0);
            Block(house,"Floor",new(0,-.1f,3.8f),new(12,.32f,8),wood,true);
            Block(house,"Rear wall",new(0,2.4f,7.57f),new(12,4.8f,.26f),wood,true);
            Block(house,"Fascia",new(0,4,0),new(12,1.6f,.29f),teal,true);
            Block(house,"Ceiling",new(0,4.77f,3.8f),new(12,.18f,8),wood,true);
            for(int s=-1;s<=1;s+=2)
            {
                Block(house,"Siding",new(s*5.9f,2.4f,3.8f),new(.25f,4.8f,7.6f),wood,true);
                Block(house,"Wainscot",new(s*3.7f,.55f,0),new(4.6f,1.1f,.29f),teal,true);
                for(int j=0;j<=4;j++)
                    RoundedPart(house,"Window frame",new(s*(1.4f+j*1.12f),2,0),new(j%4==0?.2f:.08f,2.8f,.18f),cream);
                var pane=house.gameObject.AddComponent<BoxCollider>();
                pane.center=new(s*3.7f,2,0);pane.size=new(4.6f,2.34f,.18f);
                RoundedPart(house,"Sill",new(s*3.7f,1.1f,0),new(4.7f,.13f,.6f),wood);
                for(int end=-1;end<=1;end+=2)
                    RoundedPart(house,"Counter trim",new(s*5.74f,1.23f,3.8f+end*2.94f),new(.14f,.12f,1.64f),teal);
                for(int j=0;j<8;j++)
                    if(j<2 || j>5)RoundedPart(house,"Wall stud",new(s*5.74f,2.37f,.35f+j),new(.15f,4.74f,.13f),teal);
                bool dab=s>0;
                var jars=dab?localGrowers:houseReserve;
                var finish=Keep(FarmWorld.Mat(dab?new Color(.42f,.092f,.057f):new Color(.024f,.245f,.212f),.38f));
                string title=dab?"LOCAL GROWERS":"HOUSE RESERVE";
                var rack=Group(house,title);
                rack.localPosition=new(s*5.54f,0,3.8f);
                rack.localRotation=Quaternion.Euler(0,90*s,0);
                FrameCabinet(rack,finish,brass);
                int side=dab?1:0;
                Vector3 size=new(.593f,.317f,.593f);
                Vector3 Slot(int i)=>new((i%Columns-4.5f)*.412f,.48f,0);
                var edge=rack.gameObject.AddComponent<BoxCollider>();
                edge.center=new(0,1.75f,-.05f);edge.size=new(4.42f,3.5f,.66f);
                RoundedPart(rack,"Trim",new(0,3,0),new(4.15f,.81f,.15f),brass);
                RoundedPart(rack,"Label",new(0,3,-.1f),new(4,.7f,.1f),finish);
                Letter(rack,title,new(0,3,-.17f),3.54f,Palette.Cream);
                RoundedPart(rack,"Brass lip",new(0,2.574f,-.205f),new(1.44f,.244f,.066f),brass);
                RoundedPart(rack,"Enamel strip",new(0,2.574f,-.25f),new(1.39f,.208f,.047f),finish);
                shelfCards[side]=Letter(rack,dab?"DABS":"BUD",new(0,2.574f,-.28f),dab?.61f:.49f,Palette.Cream);
                BatchDisplay(rack);
                for(int row=0;row<Rows;row++)
                {
                    var level=Group(rack,"Stock shelf "+(row+1));
                    shelfRows[side,row]=level;
                    level.localPosition=Vector3.up*(row*.409f);
                    RoundedPart(level,"Shelf",new(0,.43f,0),new(4.35f,.09f,.58f),finish);
                    RoundedPart(level,"Brass rail",new(0,.459f,-.295f),new(4.3f,.018f,.018f),brass);
                    for(int j=0;j<Columns;j++)Shell(level,Slot(j),size,dab);
                    BatchDisplay(level);
                    for(int j=0;j<Columns;j++)
                    {
                        int i=row*Columns+j;
                        jars[i]=Contents(level,Slot(i),size,dab,i);
                        overflow[side][i]=Contents(level,Slot(i),size,!dab,i);
                    }
                    level.gameObject.SetActive(false);
                }
                Lamp(house,new(s*4.65f,4,-.42f),7);
                Lamp(house,new(s*3.9f,3.8f,3.6f),8);
                var pitch=Group(house,"Standing seam roof");
                pitch.localPosition=new(0,5.27f,3.8f+s*2.15f);
                pitch.localRotation=Quaternion.Euler(15*s,0,0);
                Block(pitch,"Roof",default,new(13,.24f,4.55f),roof,true);
                for(int i=-10;i<=10;i++)RoundedPart(pitch,"Seam",new(i*.64f,.13f,0),new(.06f,.08f,4.53f),teal);
                for(int i=0;i<10;i++)
                    Block(house,"Gable",new(s*5.91f,4.85f+i*.1f,3.8f),new(.19f,.11f,7.6f-i*.75f),wood);
            }
            RoundedPart(house,"Frame",new(0,4,-.21f),new(7.95f,1.53f,.2f),brass);
            RoundedPart(house,"Enamel",new(0,4,-.34f),new(7.79f,1.38f,.11f),red);
            Letter(house,"CHEEFAS SPOT",new(0,4,-.42f),7.14f,Palette.Cream);
            for(int i=-14;i<=14;i++)
            {
                float x=i*.418f;
                RoundedPart(house,"Porch awning",new(x,3.09f,-.79f),new(.425f,.11f,1.6f),i%2==0?cream:red).localRotation=Quaternion.Euler(-12,0,0);
                RoundedPart(house,"Valance",new(x,2.82f,-1.55f),new(.42f,.26f,.1f),i%2==0?cream:red);
            }
        }
    }
}
