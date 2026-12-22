using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        int _side;
        GameObject _tag;
        Text _offer, _benefit, _wallet, _price, _status;
        Button _order;
        public bool LedgerOpen => ShopOpen && _side==0;

        int DisplayItem(GameManager game)=>_side>0?2:game.Data.truck==0?12:14;
        internal bool CanOrder(GameManager game,UpgradeType type)
        {
            if(!ShopOpen)return false;
            if(_side==0)return game.AtCounter;
            return game.DisplaySide==_side && type==Product(DisplayItem(game));
        }

        void SelectDisplay(int side)
        {
            _side=side;
            if(side!=0 && !_tag)BuildTag();
            foreach(Transform child in _shopRoot.transform)
                child.gameObject.SetActive((child.gameObject==_tag)==(side!=0));
        }

        void BuildTag()
        {
            _tag=CreatePanel("Display ticket",_shopRoot.transform,Pine,new(.102f,.039f),new(.898f,.216f),default,default);
            var t=_tag.transform;
            CreateImage("Brass edge",t,Ochre,new(0,.967f),Vector2.one,default,default);
            Text Line(string label,int size,Color color,float l,float b,float r,float h)=>
                CreateText(label,t,"",size,color,TextAnchor.MiddleLeft,FontStyle.Bold,new(l,b),new(r,h));
            _offer=Line("Equipment",42,Palette.Cream,.029f,.47f,.389f,.93f);
            _benefit=Line("Output",27,Ochre,.029f,.087f,.389f,.509f);
            _wallet=Line("Funds",28,Palette.Cream,.399f,.47f,.642f,.93f);
            _status=Line("Condition",23,Ochre,.399f,.087f,.642f,.509f);
            _order=CreateButton("Buy display item",t,"Buy",new(.65f,.21f),new(.852f,.76f),Ochre,Pine,27);
            _price=_order.GetComponentInChildren<Text>();
            TitleOrnament.Plate(_order,true);
            _order.onClick.AddListener(()=>Purchase(DisplayItem(GameManager.Instance)));
            var exit=CreateButton("Leave display",t,"Esc   Back",new(.871f,.21f),new(.979f,.76f),Palette.Cream,Pine,23);
            exit.onClick.AddListener(()=>SetShop(false));
        }

        void RefreshDisplay(GameManager game)
        {
            int item=DisplayItem(game);
            var type=Product(item);
            int level=game.UpgradeLevel(type),max=GameManager.MaxLevel(type);
            bool done=level>=max;
            int next=Mathf.Min(max,level+1);
            bool saw=item==2 && next>GameManager.ForkLimit;
            string title=saw?"Chainsaw":Goods[item];
            int tier=saw?next-GameManager.ForkLimit:next;
            int cost=Price(game,item);
            int cash=game.Data.vibes;
            _offer.text=item==12?title:$"{title}   {tier}";
            _benefit.text=Benefit(type,level,max);
            _wallet.text=$"{cash:N0} vibes";
            _status.text=done?"Fully upgraded":cash<cost?$"Need {cost-cash:N0} more":
                item==12?"Unlocks tire upgrades":item==14?"Fitted on purchase":"Equips on purchase";
            _price.text=done?"Owned":$"Buy   {cost:N0}";
            bool gated=item==12 && game.TruckLocked;
            if(gated)
            {
                _benefit.text=$"{game.Data.smoked:N0} / {GameManager.TruckMilestone:N0} smoked";
                _status.text="Unlock at 50% smoked";
                _price.text=$"{cost:N0} vibes";
            }
            _order.interactable=!done && !gated && cash>=cost;
            _price.color=_order.interactable?Pine:Palette.Cream;
        }
    }
}
