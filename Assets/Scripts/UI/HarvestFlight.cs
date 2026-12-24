using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        struct Pickup
        {
            internal Text label;
            internal Vector2 start;
            internal float born;
            internal bool gold;
            internal float textOffset;
        }

        const float FlightTime=.54f;
        readonly Pickup[] _pickups=new Pickup[10];
        int _nextPickup;
        HarvestTrail _trail;
        FieldIllustration _crateIcon, _crateMeter;
        float _crateHit=-1;

        Text goldStock;
        HarvestTrail goldSprig;
        int shownGold=-1;
        void RefreshGoldenBud(int amount,bool raised)
        {
            float y=raised?.18f:.135f;
            if(shownGold!=amount)
            {
                shownGold=amount;
                goldStock.gameObject.SetActive(amount>0);
                if(amount>0)goldStock.text=$"Golden bud   ×{amount:N0}";
            }
            if(amount==0)return;
            var rt=goldStock.rectTransform;
            rt.anchorMin=new(.057f,y-.022f);
            rt.anchorMax=new(.232f,y+.022f);
            goldSprig.rectTransform.anchoredPosition=new(-31,0);
        }

        void BuildHarvestDisplay(Transform hud)
        {
            goldStock=FieldText(hud,"Golden bud",27,new Color32(255,222,98,255),.057f,.113f,.232f,.157f);
            goldSprig=new GameObject("Gilded sprig",typeof(RectTransform),typeof(CanvasRenderer),typeof(HarvestTrail)).GetComponent<HarvestTrail>();
            goldSprig.transform.SetParent(goldStock.transform,false);
            goldSprig.raycastTarget=false;
            goldSprig.rectTransform.anchorMin=goldSprig.rectTransform.anchorMax=new(0,.5f);
            goldSprig.rectTransform.sizeDelta=new(52,52);
            goldSprig.Place(0,Vector2.zero,.71f,.21f,true,default,default);
            goldSprig.Commit(1);
            RefreshGoldenBud(0,false);
            _crateIcon=FieldIllustration.Add(hud,8,new(.018f,.006f),new(.057f,.072f));
            _crateIcon.name="Harvest crate";
            _pocket=FieldText(hud,"Crate",29,Color.white,.061f,.025f,.235f,.074f);
            _crateMeter=FieldIllustration.Add(hud,-6,new(.062f,.015f),new(.214f,.023f));
            _crateMeter.name="Crate capacity";
            _crateMeter.color=Palette.LeafLight;
            var go=new GameObject("Harvest trail",typeof(RectTransform),typeof(CanvasRenderer));
            go.transform.SetParent(hud,false);
            _trail=go.AddComponent<HarvestTrail>();
            _trail.raycastTarget=false;
            SetRect(_trail.rectTransform,Vector2.zero,Vector2.one,default,default);
            for(int i=0;i<_pickups.Length;i++)
            {
                Text label=CreateText("Harvest count",go.transform,"",34,Palette.Cream,TextAnchor.MiddleCenter,
                    FontStyle.Bold,Vector2.zero,Vector2.zero);
                label.rectTransform.sizeDelta=new(152,58);
                var outline=label.GetComponent<Outline>();
                outline.effectDistance=new(2.6f,-2.6f);
                outline.effectColor=Palette.Ink;
                label.gameObject.SetActive(false);
                _pickups[i].label=label;
            }
        }

        public void ShowHarvest(Vector3 root,int count,bool gold,bool tractor=false)
        {
            if(count<=0 || !_trail)return;
            _nextReadoutRefresh=0;
            var camera=Camera.main;
            if(!camera)return;
            Vector3 p=camera.WorldToViewportPoint(root+Vector3.up*1.25f);
            if(tractor && (p.z<.2f || p.z>15 || p.x<0 || p.x>1 || p.y<0 || p.y>1))
            {
                _crateHit=Time.time;
                return;
            }
            if(p.z<.2f)p=new(.5f,.5f,1);
            ref Pickup item=ref _pickups[_nextPickup];
            _nextPickup=(_nextPickup+1)%_pickups.Length;
            item.born=Time.time;
            item.start=new(Mathf.Clamp(p.x,.16f,.9f),Mathf.Clamp(p.y,.28f,.7f));
            item.gold=gold;
            item.label.text="+"+count;
            item.textOffset=count>=10?71:57;
            item.label.gameObject.SetActive(true);
            UpdatePickups(Time.time);
        }

        internal static Vector2 FlightPoint(Vector2 start,Vector2 end,float height,float t)
        {
            float travel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,1,t));
            Vector2 position=Vector2.Lerp(start,end,travel);
            position.y+=height*.158f*Mathf.Sin(t*Mathf.PI);
            return position;
        }

        void UpdatePickups(float now)
        {
            Rect r=_trail.rectTransform.rect;
            Vector2 end=Rect.NormalizedToPoint(r,new(.0375f,.039f));
            int total=0;
            for(int i=0;i<_pickups.Length;i++)
            {
                ref Pickup item=ref _pickups[i];
                if(!item.label.gameObject.activeSelf)continue;
                float t=Mathf.Clamp01((now-item.born)/FlightTime);
                if(t>=1)
                {
                    item.label.gameObject.SetActive(false);
                    _crateHit=item.born+FlightTime;
                    continue;
                }
                Vector2 start=Rect.NormalizedToPoint(r,item.start);
                float travel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,1,t));
                Vector2 position=FlightPoint(start,end,r.height,t);
                float pop=Mathf.Sin(Mathf.Min(1,t*3.6f)*Mathf.PI);
                float size=(1+.24f*pop)*(1-.34f*travel);
                _trail.Place(total++,position,size,t,item.gold,start,end);
                var rect=item.label.rectTransform;
                rect.anchoredPosition=position-r.min+new Vector2(item.textOffset,4)*size;
                rect.localScale=Vector3.one*size;
                item.label.color=Palette.WithAlpha(item.gold?Palette.Gold:Palette.Cream,1-Mathf.SmoothStep(0,1,travel*1.13f));
            }
            _trail.Commit(total);
            float punch=Mathf.Sin(Mathf.Clamp01((now-_crateHit)/.22f)*Mathf.PI);
            _crateIcon.rectTransform.localScale=Vector3.one*(1+.28f*punch);
        }
    }
}
