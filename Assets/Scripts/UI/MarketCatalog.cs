using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        GameObject marketBook;
        Text stockBanner, marketBalance, marketNote, priceLabel;
        readonly Text[] quantities=new Text[2];
        readonly Button[] transfers=new Button[6];
        Button marketPurchase;
        public bool MarketOpen => marketBook && marketBook.activeSelf;

        public void OpenMarket(GameManager g)
        {
            if(!g.Started || g.Paused || g.RaidActive || !BackMarket.Near(g.Player.transform.position)
                || g.World.Pickup.Driving || (g.Coop && !g.Coop.Ready))return;
            if(!marketBook)BuildMarket(g);
            g.SetPaused(true);
            _hudRoot.SetActive(false);
            marketBook.SetActive(true);
            RefreshMarket(g.Data);
        }

        void CloseMarket(GameManager g)
        {
            marketBook.SetActive(false);
            _hudRoot.SetActive(true);
            g.SetPaused(false);
        }

        void BuildMarket(GameManager g)
        {
            marketBook=CreateRoot("Cheefas Spot catalog");
            var rim=CreatePanel("Gilded rim",marketBook.transform,Ochre,new(.49f,.107f),new(.97f,.893f),default,default);
            var page=CreatePanel("Stock book",rim.transform,Pine,new(.006f,.007f),new(.994f,.993f),default,default).transform;
            var heading=FieldText(page,"Shop name",53,Palette.Cream,.04f,.869f,.65f,.98f);
            heading.text="Cheefas Spot";
            heading.font=Resources.Load<Font>("Fonts/Rye-Regular");
            marketBalance=FieldText(page,"Vibes",28,Ochre,.65f,.87f,.96f,.98f,TextAnchor.MiddleRight);
            stockBanner=FieldText(page,"Available stock",31,Palette.Cream,.04f,.782f,.96f,.87f);
            for(int row=0;row<2;row++)
            {
                int product=row;
                float y=.534f-.253f*row;
                var slip=CreatePanel(row==0?"House Reserve":"Local Growers",page,Palette.Cream,
                    new(.035f,y),new(.965f,y+.231f),default,default).transform;
                Color ink=row==0?Pine:(Color)new Color32(145,51,31,255);
                FieldText(slip,"Shelf",33,ink,.033f,.54f,.72f,.98f).text=
                    row==0?"House Reserve   /   Bud":"Local Growers   /   Dabs";
                quantities[row]=FieldText(slip,"On sale",29,ink,.7f,.54f,.967f,.98f,TextAnchor.MiddleRight);
                FieldText(slip,"Value",25,ink,.033f,.079f,.319f,.488f).text=row==0?"5 vibes each":"8 vibes each";
                for(int j=0;j<3;j++)
                {
                    int action=j;
                    float left=.32f+j*.22f;
                    var button=CreateButton("Stock "+row+" "+j,slip,j==0?"+10":j==1?"Half":"Fill",
                        new(left,.109f),new(left+.201f,.509f),ink,Palette.Cream,27);
                    transfers[row*3+j]=button;
                    button.onClick.AddListener(()=>{
                        if(!MarketOpen)return;
                        int available=BackMarket.Available(g.Data);
                        int count=action==0?10:action==1?(available+1)/2:available;
                        BackMarket.Restock(g,product==1,count);
                        RefreshMarket(g.Data);
                    });
                }
            }
            marketNote=FieldText(page,"Restock help",25,Palette.Cream,.04f,.154f,.96f,.273f);
            marketPurchase=CreateButton("Buy market upgrade",page,"Buy",new(.035f,.038f),new(.706f,.145f),Ochre,Pine,26);
            priceLabel=marketPurchase.GetComponentInChildren<Text>();
            priceLabel.resizeTextForBestFit=true;
            priceLabel.resizeTextMaxSize=26;
            priceLabel.resizeTextMinSize=15;
            marketPurchase.onClick.AddListener(()=>{
                if(!MarketOpen)return;
                BackMarket.Use(g);
                RefreshMarket(g.Data);
            });
            CreateButton("Leave market",page,"Esc   Close",new(.726f,.038f),new(.965f,.145f),Palette.Cream,Pine,25)
                .onClick.AddListener(()=>CloseMarket(g));
        }

        void RefreshMarket(GameData d)
        {
            int cost=BackMarket.NextPrice(d);
            int free=BackMarket.Capacity(d)-d.marketStock-d.marketDabs;
            marketBalance.text=$"{d.vibes:N0} vibes";
            stockBanner.text=d.marketOwned?$"Reserve   {d.marketReserve}      /      Counter space   {free} of {BackMarket.Capacity(d)}":"Buy the store to start trading";
            quantities[0].text=$"{d.marketStock} for sale";
            quantities[1].text=$"{d.marketDabs} for sale";
            bool automatic=d.marketTier>=2;
            foreach(var button in transfers)
            {
                button.gameObject.SetActive(!automatic);
                button.interactable=d.marketOwned && BackMarket.Available(d)>0;
            }
            marketPurchase.interactable=cost>0 && d.vibes>=cost && (d.marketTier!=2 || d.silo>0);
            priceLabel.color=marketPurchase.interactable?Pine:Palette.Cream;
            string item=!d.marketOwned?"Buy Cheefas Spot":d.marketTier==0?"Double storage":d.marketTier==1?"Auto restock":d.marketTier==2?"Silo pipe":"Inline press";
            priceLabel.text=cost==0?$"Sales   {d.marketEarnings:N0} vibes":$"{item}   /   {cost:N0} vibes";
            marketNote.text=!d.marketOwned?"Includes 420 reserve. Customers buy from the counter.":
                d.marketTier==2?(d.silo==0?"Buy a silo bin first. The pipe adds 840 spaces for robot bud.":"Pipe adds 840 spaces. Each bud sent earns one back at the silo."):
                d.marketTier>=3?(d.marketTier==3?"Press balances bud and dabs. ":"Bud and dab line. ")+$"Feed {d.siloBud:N0}   /   Pickup {d.exchangeBud:N0}":

                free==0?"Counter full. Close the catalog to serve customers.":
                d.marketReserve==0?"Close the catalog to grow 7 reserve per second.":
                "Half uses half the available stock. Fill uses all that fits.";
        }
    }
}
