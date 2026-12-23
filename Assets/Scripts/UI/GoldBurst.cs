using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        internal void GoldBurst(int amount,int earned)=>StartCoroutine(Gilded(amount,earned));
        System.Collections.IEnumerator Gilded(int amount,int earned)
        {
            var banner=CreatePanel("Golden harvest",_hudRoot.transform,Color.clear,new(.305f,.599f),new(.695f,.796f),default,default);
            var layer=banner.AddComponent<CanvasGroup>();layer.blocksRaycasts=false;
            var sparks=new RectTransform[32];
            for(int i=0;i<sparks.Length;i++)
                sparks[i]=(RectTransform)CreatePanel("Spark",banner.transform,i%2==0?Palette.Gold:Palette.Cream,
                    new(.5f,.5f),new(.5f,.5f),new(-4,-4),new(4,4)).transform;
            var title=FieldText(banner.transform,"Golden joint",64,Palette.Gold,.05f,.389f,.95f,.91f,TextAnchor.MiddleCenter);
            title.font=Resources.Load<Font>("Fonts/Rye-Regular");title.text="GOLDEN JOINT";
            var reward=FieldText(banner.transform,"Reward",31,Palette.Cream,.02f,.131f,.98f,.42f,TextAnchor.MiddleCenter);
            reward.text=$"+{earned:N0} vibes     /     {amount:N0} smoked";
            foreach(var t in new[]{title,reward})
            {
                var outline=t.gameObject.AddComponent<Outline>();outline.effectDistance=new(2,-3);outline.effectColor=Palette.Ink;
            }
            for(float t=0;t<2.9f;t+=Time.deltaTime)
            {
                float u=Mathf.Clamp01(t/.51f),burst=1-Mathf.Pow(1-Mathf.Min(t/1.25f,1),3);
                layer.alpha=Mathf.Min(u*3,(2.9f-t)*2);
                banner.transform.localScale=Vector3.one*(1-Mathf.Cos(4.71f*u)*.62f*(1-u));
                for(int i=0;i<sparks.Length;i++)
                {
                    float a=i*2.4f,r=burst*(1+.23f*Mathf.Sin(i*4));
                    sparks[i].anchoredPosition=new(349*r*Mathf.Cos(a),154*r*Mathf.Sin(a)+64*t-56*t*t);
                    sparks[i].localRotation=Quaternion.Euler(0,0,45+i*9+t*173);
                    sparks[i].localScale=Vector3.one*Mathf.Max(0,1.48f-t);
                }
                yield return null;
            }
            Destroy(banner);
        }
    }
}
