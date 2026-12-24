using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class Farmhouse
    {
        // Presentation only. The HUD owns settlement, including borrowed stakes.
        static readonly int[] Values={1,5,10,25,100,500,1000,5000,10000,50000,100000,500000,
            1000000,5000000,10000000,50000000,100000000,500000000,1000000000};
        readonly List<MeshRenderer> clay=new();
        Material[] glazes;
        Material spots,outline,clothMat;
        Mesh coin,stripes;
        Transform stakeTray,winTray;
        Coroutine sweep;
        int stakedCount,used,verdictPending,prize;

        void BuildWagers(Transform table,Material[] finishes,Material ivory,Material inkColor,Material baize)
        {
            clothMat=baize;glazes=finishes;spots=ivory;outline=inkColor;
            stakeTray=new GameObject("Live stake").transform;
            winTray=new GameObject("Dealer payout").transform;
            stakeTray.SetParent(table,false);winTray.SetParent(table,false);
            var body=new FarmCraft();
            var trim=new FarmCraft();
            Vector3 Ring(float a,float radius,float y)=>new(radius*Mathf.Sin(a),y,radius*Mathf.Cos(a));
            // Rounded, rolled edge and slightly recessed centre.
            Vector2[] profile={new(.036f,0),new(.039f,.002f),new(.039f,.012f),new(.037f,.014f),
                new(.024f,.014f),new(.022f,.013f),new(0,.013f)};
            for(int i=1;i<profile.Length;i++)
                body.Skin(36,1,(u,v)=>{
                    var p=Vector2.Lerp(profile[i-1],profile[i],v);
                    return Ring(u*2*Mathf.PI,p.x,p.y);
                });
            for(int j=0;j<6;j++)
            {
                float offset=j*Mathf.PI/3;
                trim.Skin(3,1,(u,v)=>Ring(offset+u*.36f,.03925f,.002f+v*.01f));
                trim.Skin(3,1,(u,v)=>Ring(offset+u*.36f,.037f-.0095f*v,.0143f));
            }
            trim.Tube(32,u=>Ring(u*2*Mathf.PI,.021f,.0135f),.00145f,Vector3.up,5);
            trim.Skin(4,1,(u,v)=>Ring(u*2*Mathf.PI,(1-v)*.013f,.0135f));
            coin=body.Bake("Clay check");stripes=trim.Bake("Ivory inserts");
            assets.Add(coin);assets.Add(stripes);
        }

        void Stack(Transform tray,int amount)
        {
            int count=0;
            for(int k=Values.Length-1;k>=0;k--)
                for(;amount>=Values[k];amount-=Values[k])
                {
                    if(used==clay.Count)
                    {
                        var chip=FarmCraft.Mount(tray,coin,glazes[0],default);
                        FarmCraft.Mount(chip,stripes,spots,default);
                        clay.Add(chip.GetComponent<MeshRenderer>());
                    }
                    var face=clay[used++];
                    var tr=face.transform;
                    tr.SetParent(tray,false);
                    int pile=count/8,row=count%8;
                    float x=pile%3==0?0:pile%3==1?.084f:-.084f;
                    tr.localPosition=new(x+.001f*Mathf.Sin(count*4),.014f*row,.081f*(pile/3));
                    tr.localRotation=Quaternion.Euler(0,count*17+7,0);
                    face.sharedMaterial=glazes[k%glazes.Length];
                    tr.GetChild(0).GetComponent<MeshRenderer>().sharedMaterial=face.sharedMaterial==glazes[0]?outline:spots;
                    tr.gameObject.SetActive(true);
                    count++;
                }
        }

        static readonly int AnteShade=Shader.PropertyToID("_AnteShade"),PayShade=Shader.PropertyToID("_PayShade");
        void HideShadows()
        {
            if(!clothMat)return;
            clothMat.SetVector(AnteShade,Vector4.zero);
            clothMat.SetVector(PayShade,Vector4.zero);
        }

        internal void ClearChips()
        {
            if(sweep!=null)StopCoroutine(sweep);
            sweep=null;HideShadows();
            for(int i=0;i<used;i++)clay[i].gameObject.SetActive(false);
            used=0;verdictPending=0;prize=0;
        }

        static readonly Vector3 Circle=new(0,.006f,.71f);
        internal void PlaceChips(int bet)
        {
            ClearChips();
            Stack(stakeTray,bet);stakedCount=used;
            sweep=StartCoroutine(Push(stakeTray,Circle+new Vector3(.145f,.12f,.21f),Circle,false));
        }

        internal void QueueChips(int verdict,int profit)
        {
            verdictPending=verdict;prize=profit;
        }

        internal void ResolveChips()
        {
            if(verdictPending==0)return;
            if(sweep!=null)StopCoroutine(sweep);
            stakeTray.localPosition=Circle;
            var bank=new Vector3(-.36f,.025f,-.21f);
            if(verdictPending>0)
            {
                Stack(winTray,prize);
                sweep=StartCoroutine(Push(winTray,bank,Circle+Vector3.left*.278f,false));
            }
            else sweep=StartCoroutine(Push(stakeTray,Circle,bank,true));
            verdictPending=0;
        }

        IEnumerator Push(Transform tray,Vector3 from,Vector3 to,bool collect)
        {
            int property=tray==stakeTray?AnteShade:PayShade;
            int piles=(tray==stakeTray?used:used-stakedCount);
            float width=piles>16?.084f:piles>8?.042f:0;
            float offset=piles>8 && piles<=16?.042f:0;
            float start=Time.unscaledTime;
            while(true)
            {
                float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/.49f);
                float arc=Mathf.Sin(t*Mathf.PI);
                tray.localPosition=Vector3.Lerp(from,to,t)+new Vector3(-.15f*arc,.044f*arc,0);
                var q=tray.localPosition;
                clothMat.SetVector(property,new Vector4(q.x+offset,q.z,width,Mathf.Clamp01(1.1f-q.y*7)));
                if(t>=1)break;
                yield return null;
            }
            if(collect)
            {
                for(int i=0;i<used;i++)clay[i].gameObject.SetActive(false);
                used=0;HideShadows();
            }
            sweep=null;
        }
    }
}
