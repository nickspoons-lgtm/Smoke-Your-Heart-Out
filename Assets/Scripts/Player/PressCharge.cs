using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    // Both tools use the same batch of flower and resin. Heights are relative
    // to the contact face, so the pocket model can pass in its angled clearance.
    internal sealed class PressCharge
    {
        readonly Transform root, flower, pool;
        readonly Transform[] threads=new Transform[4];
        readonly Mesh heads, amber, fibre, parchment;
        readonly Material paper;
        readonly Material leaf, resin;
        static readonly int Crush=Shader.PropertyToID("_Crush"), Heat=Shader.PropertyToID("_Heat");
        const float Loose=.104f, Flat=.014f;

        public PressCharge(Transform parent,Vector3 origin,bool pocket=false)
        {
            root=new GameObject("Press contents").transform;
            root.SetParent(parent,false);
            root.localPosition=origin;
            var sheet=new FarmCraft();
            sheet.Skin(28,24,(u,v)=>{
                float x=2*u-1,z=2*v-1;
                float curl=Pow(Max(0,Abs(x)+Abs(z)-1.57f),2);
                float edge=Pow(Abs(z),14);
                float y=.0012f+curl*(.023f+.014f*Sin(5*x+7*z))+edge*(.001f+.0008f*Cos(9*x));
                float corner=1-.087f*Pow(Abs(x*z),4);
                return new Vector3(x*(pocket?.185f:.225f)*corner,y,z*(pocket?.174f:.186f)*corner);
            },true);
            parchment=sheet.Bake("Folded parchment");
            paper=new Material(Resources.Load<Shader>("PressLiner")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper")
            };
            FarmCraft.Mount(root,parchment,paper,default);
            var bunch=new FlowerHeads();
            bunch.Add(new Vector3(-.014f,.009f,-.01f),.074f);
            for(int j=0;j<7;j++)
            {
                float a=j*2*PI/7;
                bunch.Add(new Vector3(Cos(a)*.049f,.009f*Sin(3*a),Sin(a)*.048f),.054f+.011f*Cos(2*a));
            }
            heads=bunch.BakeOnTray(-.012f);
            leaf=new Material(Resources.Load<Shader>("PressFlower")){
                mainTexture=Resources.Load<Texture2D>("Textures/Generated/Calyx")
            };
            flower=FarmCraft.Mount(root,heads,leaf,default);
            resin=AmberFinish.Create(.33f);
            amber=AmberFinish.Pool();
            pool=FarmCraft.Mount(root,amber,resin,Vector3.up*.009f);
            fibre=ProceduralArt.BuildLatheMesh("Drawn resin",new Vector2[]{
                new(0,0),new(1,0),new(.56f,.05f),new(.28f,.16f),new(.19f,.4f),
                new(.13f,.73f),new(.3f,.94f),new(.66f,1),new(0,1)},12);
            for(int i=0;i<threads.Length;i++)
                threads[i]=FarmCraft.Mount(root,fibre,resin,default);
            root.gameObject.SetActive(false);
        }

        public void Animate(float phase,float clearance,float lidAngle=0)
        {
            bool active=phase>=0 && phase<.998f;
            if(root.gameObject.activeSelf!=active)root.gameObject.SetActive(active);
            if(!active)return;
            float pickup=SmoothStep(0,1,InverseLerp(.85f,.992f,phase));
            float retain=1-pickup;
            // Do not re-inflate the flower as the heated plate lifts away.
            float height=phase>.50f?Flat:Clamp(clearance-.002f,Flat,Loose);
            float crush=InverseLerp(Loose,Flat,height);
            float radius=Lerp(.114f,.13f,crush);
            var bounds=heads.bounds;
            float flow=SmoothStep(0,1,InverseLerp(.39f,.63f,phase));
            float cake=height*(1-flow*.86f);
            flower.localScale=new Vector3(radius/bounds.extents.x,cake/bounds.size.y,radius/bounds.extents.z)*retain;
            flower.localPosition=.0015f*Vector3.up-Vector3.Scale(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z),flower.localScale);
            flower.gameObject.SetActive(flow<.99f);
            leaf.SetFloat(Crush,crush);
            paper.SetFloat(Crush,crush*retain);
            paper.SetFloat("_Spread",flow*retain);
            float width=(.218f+.161f*flow)*SmoothStep(0,1,crush)*retain;
            pool.gameObject.SetActive(width>.001f);
            pool.localScale=new(width,.014f*retain,width*.89f);
            resin.SetFloat(Heat,.21f+.56f*flow-.39f*SmoothStep(0,1,InverseLerp(.68f,.92f,phase)));
            // A few strands cling to the upper plate, neck down and snap in sequence.
            for(int i=0;i<threads.Length;i++)
            {
                float x=(i-1.5f)*.077f;
                float gap=clearance+(x+.13f)*Tan(lidAngle*Deg2Rad);
                float stretch=InverseLerp(.021f,.083f+.038f*((i*3)%4),gap);
                bool showing=phase>.58f && phase<.82f && stretch<1;
                Transform strand=threads[i];
                strand.gameObject.SetActive(showing);
                if(!showing)continue;
                float r=(.015f+.004f*Sin(i*5))*(1-stretch);
                strand.localPosition=new(x,.009f,-Sqrt(.145f*.145f-x*x));
                strand.localScale=new(r,Max(.001f,gap-.009f),r);
            }
        }

        public void Dispose()
        {
            Object.Destroy(parchment);Object.Destroy(paper);
            Object.Destroy(heads);Object.Destroy(leaf);Object.Destroy(amber);
            Object.Destroy(fibre);Object.Destroy(resin);
        }
    }
}
