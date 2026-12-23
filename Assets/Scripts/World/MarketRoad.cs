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
        const int Columns=10, Rows=4, JarsPerRack=Columns*Rows;
        readonly Transform[] houseReserve=new Transform[JarsPerRack];
        readonly Transform[] localGrowers=new Transform[JarsPerRack];

        void UpdateWall(GameData d)
        {
            int capacity=Capacity(d);
            void Fill(Transform[] jars,int stock)
            {
                float full=stock*JarsPerRack/(float)capacity;
                for(int i=0;i<jars.Length;i++)
                {
                    float level=Mathf.Clamp01(full-i);
                    var jar=jars[i];
                    if(jar.gameObject.activeSelf!=(level>0))jar.gameObject.SetActive(level>0);
                    if(level>0)jar.localScale=new(1,Mathf.Max(.05f,level),1);
                }
            }
            Fill(houseReserve,d.marketStock);
            Fill(localGrowers,d.marketDabs);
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
                RoundedPart(house,"Counter trim",new(s*5.74f,1.23f,3.8f),new(.14f,.12f,7.52f),teal);
                for(int j=0;j<8;j++)
                    RoundedPart(house,"Wall stud",new(s*5.74f,2.37f,.35f+j),new(.15f,4.74f,.13f),teal);
                bool dab=s>0;
                var jars=dab?localGrowers:houseReserve;
                var finish=dab?red:teal;
                string title=dab?"LOCAL GROWERS":"HOUSE RESERVE";
                var rack=Group(house,title);
                rack.localPosition=new(s*5.54f,0,3.8f);
                rack.localRotation=Quaternion.Euler(0,90*s,0);
                Vector3 size=new(.593f,.462f,.593f);
                Vector3 Slot(int i)=>new((i%Columns-4.5f)*.412f,.486f+i/Columns*.56f,0);
                for(int row=0;row<Rows;row++)
                {
                    float y=.43f+row*.56f;
                    RoundedPart(rack,"Shelf",new(0,y,0),new(4.35f,.1f,.58f),finish);
                    RoundedPart(rack,"Brass rail",new(0,y+.029f,-.295f),new(4.3f,.018f,.018f),brass);
                }
                for(int i=0;i<jars.Length;i++)Shell(rack,Slot(i),size,dab);
                var edge=rack.gameObject.AddComponent<BoxCollider>();
                edge.center=new(0,1.3f,0);edge.size=new(4.35f,2.6f,.58f);
                RoundedPart(rack,"Trim",new(0,3,0),new(4.15f,.81f,.15f),brass);
                RoundedPart(rack,"Label",new(0,3,-.1f),new(4,.7f,.1f),finish);
                Letter(rack,title,new(0,3,-.17f),3.54f,Palette.Cream);
                RoundedPart(rack,"Brass lip",new(0,2.574f,-.205f),new(1.44f,.244f,.066f),brass);
                RoundedPart(rack,"Enamel strip",new(0,2.574f,-.25f),new(1.39f,.208f,.047f),finish);
                Letter(rack,dab?"DABS":"BUD",new(0,2.574f,-.28f),dab?.61f:.49f,Palette.Cream);
                BatchDisplay(rack);
                for(int i=0;i<jars.Length;i++)jars[i]=Contents(rack,Slot(i),size,dab,i);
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
