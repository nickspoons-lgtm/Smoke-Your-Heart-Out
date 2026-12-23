using System.Collections.Generic;
using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        Transform nozzle,puddle,stream;
        readonly Transform[] flowers=new Transform[3];
        void BuildFeed(Transform housing,Material iron,Material brass)
        {
            nozzle=Group(inlinePress,"Retracting inlet");
            PrimitivePart(nozzle,PrimitiveType.Cylinder,"Feed tube",new(-.29f,0,0),new(.19f,.29f,.19f),iron).localRotation=Quaternion.Euler(0,0,90);
            PrimitivePart(nozzle,PrimitiveType.Cylinder,"Feed collar",default,new(.232f,.028f,.232f),brass).localRotation=Quaternion.Euler(0,0,90);
            PrimitivePart(housing,PrimitiveType.Cylinder,"Outlet",new(.3f,1.054f,.5f),new(.16f,.076f,.16f),brass);
            PrimitivePart(housing,PrimitiveType.Cylinder,"Drain",new(.3f,1.13f,.5f),new(.124f,.004f,.124f),iron);
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            ProceduralArt.AddBudCluster(v,n,uv,tri,Vector3.zero,.176f);
            var mesh=Remember(new Mesh{name="Press flower"});
            mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateTangents();
            for(int i=0;i<flowers.Length;i++)flowers[i]=FarmCraft.Mount(inlinePress,mesh,jarBud,default);
            var amber=Keep(AmberFinish.Create(.7f));
            puddle=FarmCraft.Mount(inlinePress,Remember(AmberFinish.Pool()),amber,default);
            var strand=ProceduralArt.BuildLatheMesh("Amber runoff",new Vector2[]{
                new(0,-1),new(.48f,-.97f),new(.61f,-.85f),new(.57f,-.67f),new(.43f,-.5f),
                new(.31f,-.28f),new(.32f,.24f),new(.43f,.67f),new(.66f,.91f),new(.77f,1),new(0,1)},24);
            stream=FarmCraft.Mount(inlinePress,Remember(strand),amber,default);
        }

        // One cycle per delivery. All parts stay behind the inspection glass.
        void AnimatePress(float t)
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            float stroke=Ease(.39f,.6f)-Ease(.75f,.98f);
            platen.localPosition=Vector3.up*(1.69f-.36f*stroke);
            nozzle.localPosition=new(-.82f+.52f*(Ease(0,.08f)-Ease(.29f,.39f)),1.455f,.49f);
            float crush=Ease(.47f,.64f);
            for(int i=0;i<flowers.Length;i++)
            {
                var bud=flowers[i];
                float u=Mathf.InverseLerp(.065f+i*.068f,.28f+i*.068f,t);
                bud.gameObject.SetActive(u>0 && crush<1);
                if(!bud.gameObject.activeSelf)continue;
                bud.localPosition=new(Mathf.Lerp(-.33f,.142f-i*.153f,u),1.455f-.16f*u*u-.068f*crush,.47f+.027f*i);
                bud.localRotation=Quaternion.Euler(0,i*71,-u*210);
                bud.localScale=new(1+crush*.2f,1-crush,1);
            }
            float flow=Ease(.52f,.74f),tail=Ease(.74f,.93f);
            float left=Mathf.Lerp(-.22f,.3f,tail),right=Mathf.Lerp(-.22f,.34f,flow);
            puddle.gameObject.SetActive(right>left && tail<1);
            puddle.localPosition=new((left+right)/2,1.225f,.526f);
            puddle.localScale=new(right-left,.047f,.174f-.045f*tail);
            float head=Ease(.71f,.81f),end=Ease(.91f,.99f);
            stream.gameObject.SetActive(head>end);
            stream.localPosition=new(.3f,1.226f-.05f*(head+end),.526f);
            stream.localScale=new(.05f,.05f*(head-end),.05f);
        }
    }
}
