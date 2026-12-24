using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Mesh packedHeads;
        Material freshFlower;
        Mesh foil,sleeve,jarShell,capMesh,sealMesh,stockFlower,stockResin,farContents;
        Material jarGlass,jarLid,jarBud,jarResin,leafSeal,honeySeal;
        Mesh Remember(Mesh mesh){owned.Add(mesh);return mesh;}
        void PrepareJars(Material brass,Material teal,Material red)
        {
            jarLid=brass;leafSeal=teal;honeySeal=red;
            jarGlass=Keep(new Material(Resources.Load<Shader>("PreserveGlass")));
            jarBud=Keep(new Material(GetComponent<FarmWorld>().FlowerFinish));
            jarBud.color=new Color(.27f,.76f,.25f);
            jarBud.SetFloat("_SwayStrength",0);
            jarResin=Keep(AmberFinish.Create(.055f));
            Mesh Band(string title,float angle,float bottom,float top,float radius)
            {
                var label=new FarmCraft();
                label.Skin(32,2,(u,v)=>{
                    float a=(u-.5f)*angle;
                    float corner=SmoothStep(0,1,(Abs(u-.5f)-.42f)/.08f)*.016f;
                    return new(radius*Sin(a),Lerp(bottom+corner,top-corner,v),-radius*Cos(a));
                },true);
                return Remember(label.Bake(title));
            }
            foil=Band("Foil margin",2.3f,.135f,.328f,.26f);
            sleeve=Band("Bottle label",2.21f,.148f,.315f,.264f);
            jarShell=Remember(ProceduralArt.BuildLatheMesh("Blown glass",new Vector2[]{
                new(0,.012f),new(.267f,.012f),new(.301f,.025f),new(.318f,.058f),new(.317f,.089f),
                new(.309f,.113f),new(.309f,.71f),new(.307f,.755f),new(.293f,.794f),
                new(.254f,.834f),new(.25f,.853f),new(.267f,.867f),new(.269f,.881f),
                new(.247f,.896f),new(.245f,.94f)},32));
            sealMesh=Remember(ProceduralArt.BuildLatheMesh("Seal",new Vector2[]{
                new(.246f,.877f),new(.275f,.893f),new(.275f,.915f),new(.26f,.929f)},32));
            var cap=new FarmCraft();
            cap.Skin(96,6,(u,v)=>{
                float angle=u*PI*2;
                float r=v==1?0:v>.8f?.25f:.276f+.006f*Cos(angle*48)*Sin(v*PI);
                return new(r*Cos(angle),.914f+.085f*v,r*Sin(angle));
            },true);
            capMesh=Remember(cap.Bake("Knurled lid"));
            var vertices=new List<Vector3>();var normals=new List<Vector3>();
            var uv=new List<Vector2>();var indices=new List<int>();
            freshFlower=Keep(new Material(Resources.Load<Shader>("PressFlower")));
            freshFlower.mainTexture=Resources.Load<Texture2D>("Textures/Generated/Calyx");
            var packing=new List<Vector2>();
            var heads=new FlowerHeads();
            for(int layer=0;layer<3;layer++)
            for(int i=0;i<5;i++)
            {
                float a=i*PI*.4f+layer*1.87f;
                Vector3 center=new(.149f*Cos(a),.156f+layer*.227f+.014f*Sin(a*5),.149f*Sin(a));
                heads.Pack(center,Quaternion.Euler(23*Sin(a),a*Rad2Deg,43*Cos(a)),.155f+.009f*Sin(a*3));
                while(packing.Count<heads.VertexCount)packing.Add(new(layer*5+i,.644f-center.y));
            }
            packedHeads=Remember(heads.Bake(packing));
            packing.Clear();
            var pieces=new FarmCraft();
            for(int layer=0;layer<5;layer++)
            for(int i=0;i<7;i++)
            {
                float a=i*PI/3+layer*2.4f;
                float radius=i==6?0:.158f+.014f*Sin(a*5.3f);
                Vector3 p=new(radius*Cos(a),.117f+layer*.14f+.009f*Sin(i*7+layer),radius*Sin(a));
                int start=vertices.Count;
                ProceduralArt.AddBudCluster(vertices,normals,uv,indices,p,.137f+.011f*Cos(a*7));
                Quaternion q=Quaternion.Euler(32*Sin(a),a*Rad2Deg,29*Cos(a));
                for(int k=start;k<vertices.Count;k++)
                {
                    vertices[k]=p+q*(vertices[k]-p);
                    normals[k]=q*normals[k];
                }
                // Stagger the faces of adjacent pieces so they catch different highlights.
                float phase=a*7.8f+layer;
                var rotation=Quaternion.Euler(33*Sin(phase),a*Rad2Deg,48*Cos(phase*.71f));
                Vector3 center=p+Vector3.up*(.028f*Sin(phase*1.73f));
                for(int j=0;j<13*8;j++)packing.Add(new(layer*7+i,.692f-center.y));
                pieces.Skin(12,7,(u,v)=>{
                    float theta=u*2*PI;
                    float scale=Pow(Max(0,Sin(v*PI)),.27f)*(.104f+.012f*Sin(3*theta+a)+.011f*Cos(5*theta-a));
                    return center+rotation*new Vector3(scale*Cos(theta),(.123f+.027f*Cos(phase))*(v-.5f),scale*Sin(theta));
                },true);
            }
            farContents=Remember(ProceduralArt.BuildLatheMesh("Distant preserves",new Vector2[]{
                new(0,.025f),new(.26f,.061f),new(.275f,.59f),new(.232f,.739f),new(0,.763f)},12));
            stockResin=Remember(pieces.Bake("Honeycomb"));
            stockResin.SetUVs(1,packing);
            stockFlower=Remember(new Mesh{name="Frosted flower"});
            stockFlower.SetVertices(vertices);stockFlower.SetNormals(normals);stockFlower.SetUVs(0,uv);
            stockFlower.SetTriangles(indices,0);stockFlower.RecalculateTangents();
        }
        void Shell(Transform parent,Vector3 position,Vector3 size,bool dab)
        {
            FarmCraft.Mount(parent,jarShell,jarGlass,position).localScale=size;
            FarmCraft.Mount(parent,capMesh,jarLid,position).localScale=size;
            FarmCraft.Mount(parent,sealMesh,dab?honeySeal:leafSeal,position).localScale=size;
        }
        StockJar Contents(Transform parent,Vector3 position,Vector3 size,bool dab,int index)
        {
            var root=Group(parent,dab?"Amber dabs":"Bud");
            root.localPosition=position;
            var t=FarmCraft.Mount(root,dab?stockResin:stockFlower,dab?jarResin:jarBud,Vector3.zero);
            t.localScale=size;
            t.localRotation=Quaternion.Euler(0,137.5f*index,0);
            var far=FarmCraft.Mount(root,farContents,dab?jarResin:jarBud,Vector3.zero);
            far.localScale=size;
            var lod=root.gameObject.AddComponent<LODGroup>();
            var levels=new List<LOD>(3);
            if(!dab)
            {
                var near=FarmCraft.Mount(root,packedHeads,freshFlower,Vector3.zero);
                near.localScale=size;
                near.localRotation=t.localRotation;
                levels.Add(new LOD(.21f,new Renderer[]{near.GetComponent<Renderer>()}));
            }
            levels.AddRange(new[]{
                new LOD(.048f,new Renderer[]{t.GetComponent<Renderer>()}),
                new LOD(.005f,new Renderer[]{far.GetComponent<Renderer>()})});
            lod.SetLODs(levels.ToArray());
            lod.RecalculateBounds();
            root.gameObject.SetActive(false);
            return new StockJar(root,dab?stockResin:packedHeads,dab?jarResin:freshFlower,
                size,t.localRotation,dab?35:15);
        }
    }
}
