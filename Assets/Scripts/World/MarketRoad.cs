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
        readonly Transform[] wallStock=new Transform[40];
        void UpdateWall(GameData d)
        {
            for(int i=0;i<wallStock.Length;i++)
            {
                float level=Mathf.Clamp01(20f*(i<20?d.marketStock:d.marketDabs)/Capacity(d)-i%20);
                wallStock[i].gameObject.SetActive(level>0);
                wallStock[i].localScale=new(1,Mathf.Max(.05f,level),1);
            }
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
        void BuildRoad(Material wood,Material teal,Material cream,Material red,Material black,Material brass,Material glow,Material glass,Material green,Material wax)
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
            var gravel=Keep(FarmWorld.PbrMat(new Color(.95f,.79f,.57f),"farm_soil",0,.02f,new(2,3)));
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
                RoundedPart(post,"Cedar",new(0,1.18f,0),new(.17f,2.36f,.17f),wood);
                RoundedPart(post,"Gold edge",new(0,1.87f,-.11f),new(3.24f,.92f,.13f),brass);
                RoundedPart(post,"Enamel",new(0,1.87f,-.19f),new(3.14f,.82f,.06f),teal);
                Letter(post,"CHEEFAS SPOT",new(-.32f,1.87f,-.24f),2.25f,Palette.Cream);
                var pointer=Group(post,"Arrow");pointer.localPosition=new(1.16f,1.87f,-.25f);
                pointer.localRotation=Quaternion.Euler(0,0,turn);
                RoundedPart(pointer,"Shaft",default,new(.54f,.085f,.045f),glow);
                for(int s=-1;s<=1;s+=2)RoundedPart(pointer,"Tip",new(.16f,s*.10f,0),new(.32f,.09f,.05f),glow).localRotation=Quaternion.Euler(0,0,-45*s);
            }
            void Path(Vector3 start,Vector3 end)
            {
                var lane=Group(yard,"Gravel path");
                lane.localPosition=(start+end)*.5f;lane.localRotation=Quaternion.LookRotation(end-start);
                float length=(end-start).magnitude;
                Block(lane,"Gravel",new(0,-.085f,0),new(2.48f,.24f,length+1),gravel,true);
                int count=Mathf.CeilToInt(length/.48f);
                for(int i=0;i<count;i++)
                    RoundedPart(lane,"Boardwalk",new(0,.06f,(i+.5f)*length/count-length/2),new(2.25f,.064f,length/count-.026f),i%5==0?cream:wood);
                for(int s=-1;s<=1;s+=2)
                for(int i=0;i<Mathf.FloorToInt(length);i++)
                    RoundedPart(lane,"Edging",new(s*1.22f,.05f,i+.5f-length/2),new(.14f,.145f,.96f),teal);
            }
            Path(new(-36,0,-8.6f),new(-45.35f,0,-8.6f));
            Path(new(-45.35f,0,-8.6f),new(-45.35f,0,-30));
            Path(new(-45.35f,0,-30),new(-36,0,-36));
            Path(new(-36,0,-36),new(-36,0,-38));
            Marker(-38.85f,-10.23f,180,0);Marker(-47.15f,-11.6f,155,90);
            Marker(-42.6f,-29.3f,180,145);Marker(-32.65f,-36,180,90);
            for(int i=-5;i<=5;i++)
                Block(yard,"Asphalt",new(i*17,-.11f,-42),new(17,.28f,8),paving,true);
            for(int i=-22;i<=22;i++)if(i!=-9)
                Block(yard,"Center line",new(i*4,.037f,-42),new(2,.012f,.13f),brass);
            for(int i=-4;i<=4;i++)
                Block(yard,"Crosswalk",new(-36,.045f,-42+i*.88f),new(2.6f,.016f,.44f),cream);
            Block(yard,"Parking lot",new(-36,-.11f,-51.5f),new(26,.28f,11),paving,true);
            Block(yard,"Pedestrian lane",new(-36,.041f,-51.5f),new(2.6f,.017f,11),gravel);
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
                var rack=Group(house,"Reserve shelf");
                rack.localPosition=new(s*5.54f,0,3.8f);
                rack.localRotation=Quaternion.Euler(0,90*s,0);
                for(int j=0;j<4;j++)
                {
                    float y=.43f+j*.56f;
                    RoundedPart(rack,"Shelf",new(0,y,0),new(4.35f,.1f,.58f),teal);
                    if(s>0)
                    {
                        for(int k=0;k<10;k++)
                        {
                            Vector3 at=new((k-4.5f)*.412f,y+.056f,0);
                            PrimitivePart(rack,PrimitiveType.Cylinder,"Mason jar",at+Vector3.up*.21f,new(.365f,.42f/2,.365f),glass);
                            PrimitivePart(rack,PrimitiveType.Cylinder,"Glass foot",at+Vector3.up*.026f,new(.38f,.015f,.38f),glass);
                            PrimitivePart(rack,PrimitiveType.Cylinder,"Lid",at+Vector3.up*.435f,new(.36f,.028f,.36f),brass);
                            PrimitivePart(rack,PrimitiveType.Cylinder,"Band",at+Vector3.up*.434f,new(.368f,.009f,.368f),k<5?teal:red);
                        }
                        continue;
                    }
                    for(int k=-5;k<=5;k++)
                    {
                        float x=k*.374f;
                        RoundedPart(rack,"Tin",new(x,y+.25f,0),new(.31f,.39f,.31f),(k+j)%3==0?red:cream);
                        RoundedPart(rack,"Lid",new(x,y+.45f,0),new(.32f,.05f,.32f),brass);
                        RoundedPart(rack,"Seal",new(x,y+.25f,-.16f),new(.16f,.14f,.012f),teal);
                    }
                }
                var edge=rack.gameObject.AddComponent<BoxCollider>();
                edge.center=new(0,1.3f,0);edge.size=new(4.35f,2.6f,.58f);
                RoundedPart(rack,"Trim",new(0,3,0),new(4.15f,.81f,.15f),brass);
                RoundedPart(rack,"Label",new(0,3,-.1f),new(4,.7f,.1f),teal);
                Letter(rack,s<0?"HOUSE RESERVE":"LOCAL GROWERS",new(0,3,-.17f),3.54f,Palette.Cream);
                BatchDisplay(rack);
                if(s>0)
                {
                    for(int i=0;i<wallStock.Length;i++)
                    {
                        bool dab=i>=20;
                        int k=i%5+(dab?5:0),j=i%20/5;
                        var fill=wallStock[i]=Group(rack,dab?"Amber dabs":"Bud");
                        fill.localPosition=new((k-4.5f)*.412f,.486f+j*.56f,0);
                        PrimitivePart(fill,PrimitiveType.Cylinder,"Body",new(0,.166f,0),new(.304f,.16f,.304f),dab?wax:green);
                        for(int n=0;n<7;n++)
                        {
                            float angle=n*2.4f+i;
                            PrimitivePart(fill,PrimitiveType.Sphere,"Crown",new(.091f*Mathf.Sin(angle),.31f+.012f*(n%3),.091f*Mathf.Cos(angle)),
                                new(.139f,dab?.062f:.135f,.139f),dab?wax:green);
                        }
                        BatchDisplay(fill);
                        fill.gameObject.SetActive(false);
                    }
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
