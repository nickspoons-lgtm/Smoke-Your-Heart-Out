using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        int tankPage=-1;
        void SelectTank(int id)
        {
            if(_side!=(id==0?4:5))return;
            tankPage=id;
            _selectedOffer=id==0?12:id==1?6:19;
            RefreshDisplay(GameManager.Instance);
        }

        void OrderTank(GameManager game)
        {
            if(!ShopOpen || game.RaidActive || game.DisplaySide!=_side || _side!=(tankPage==0?4:5))return;
            var tank=game.Data.Tank(tankPage);
            int price=tank.Price;
            if(price<=0 || game.Data.vibes<price)return;
            game.Data.vibes-=price;
            tank.level++;
            game.Notify();
            game.SavePurchase();
            RefreshDisplay(game);
        }

        void VehicleTabs()
        {
            bool field=_side==5;
            void Tab(Button b,string label,float l,float r,bool active)
            {
                b.gameObject.SetActive(true);
                var text=b.GetComponentInChildren<Text>();
                text.text=label;
                text.resizeTextForBestFit=true;text.resizeTextMinSize=12;text.resizeTextMaxSize=22;
                b.image.color=active?Ochre:Palette.Cream;
                SetRect((RectTransform)b.transform,new(l,.811f),new(r,.884f),default,default);
            }
            Tab(_mainPage,field?"Tractor":"Truck & cutter",.035f,field?.222f:.374f,tankPage<0 && _selectedOffer==MainOffer[_side]);
            Tab(_secondPage,field?"Combine":"Tires",field?.23f:.39f,field?.432f:.60f,tankPage<0 && _selectedOffer==SecondOffer(_side));
            Tab(_pipePage,field?"Tractor tank":"Truck tank",field?.44f:.616f,field?.69f:.965f,tankPage==(_side==5?1:0));
            if(field)Tab(_deliveryPage,"Combine tank",.698f,.965f,tankPage==2);
        }
    }
}
