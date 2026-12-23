using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        GameObject marketBook;
        Text stockBanner, marketBalance, marketNote, priceLabel,marketHelp,marketSales;
        readonly Text[] quantities=new Text[2];
        readonly Text[] stockAction=new Text[2];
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
            var rim=CreatePanel("Gilded rim",marketBook.transform,Ochre,new(.409f,.047f),new(.973f,.953f),default,default);
            var page=CreatePanel("Stock book",rim.transform,Pine,new(.006f,.007f),new(.994f,.993f),default,default).transform;
            var heading=FieldText(page,"Shop name",51,Palette.Cream,.04f,.895f,.65f,.993f);
            heading.text="Cheefas Spot";
            heading.font=Resources.Load<Font>("Fonts/Rye-Regular");
            marketBalance=FieldText(page,"Vibes",28,Ochre,.61f,.90f,.96f,.986f,TextAnchor.MiddleRight);
            stockBanner=FieldText(page,"Shop supply",29,Ochre,.04f,.84f,.96f,.90f);
            marketHelp=FieldText(page,"How sales work",24,Palette.Cream,.04f,.738f,.96f,.84f);
            for(int row=0;row<2;row++)
            {
                int product=row;
                float y=.542f-.201f*row;
                var slip=CreatePanel(row==0?"House Reserve":"Local Growers",page,Palette.Cream,
                    new(.035f,y),new(.965f,y+.183f),default,default).transform;
                Color ink=row==0?Pine:(Color)new Color32(145,51,31,255);
                FieldText(slip,"Shelf",31,ink,.033f,.57f,.68f,.98f).text=
                    row==0?"Bud   /   House Reserve":"Dabs   /   Local Growers";
                quantities[row]=FieldText(slip,"On sale",29,ink,.7f,.54f,.967f,.98f,TextAnchor.MiddleRight);
                FieldText(slip,"Value",24,ink,.033f,.079f,.285f,.51f).text=row==0?"Earn 5 vibes each":"Earn 8 vibes each";
                stockAction[row]=FieldText(slip,"Shelf instructions",23,ink,.31f,.079f,.97f,.51f);
                for(int j=0;j<3;j++)
                {
                    int action=j;
                    float left=.296f+j*.227f;
                    var button=CreateButton("Stock "+row+" "+j,slip,j==0?"+10":j==1?"Half":"Fill",
                        new(left,.099f),new(left+.212f,.526f),ink,Palette.Cream,24);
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
            marketSales=FieldText(page,"Sales total",24,Ochre,.04f,.278f,.96f,.337f);
            marketNote=FieldText(page,"Restock help",23,Palette.Cream,.04f,.128f,.96f,.277f);
            marketPurchase=CreateButton("Buy market upgrade",page,"Buy",new(.035f,.024f),new(.733f,.119f),Ochre,Pine,25);
            priceLabel=marketPurchase.GetComponentInChildren<Text>();
            priceLabel.resizeTextForBestFit=true;
            priceLabel.resizeTextMaxSize=26;
            priceLabel.resizeTextMinSize=15;
            marketPurchase.onClick.AddListener(()=>{
                if(!MarketOpen)return;
                BackMarket.Use(g);
                RefreshMarket(g.Data);
            });
            CreateButton("Leave market",page,"Esc   Close",new(.75f,.024f),new(.965f,.119f),Palette.Cream,Pine,25)
                .onClick.AddListener(()=>CloseMarket(g));
        }

        void RefreshMarket(GameData d)
        {
            int cost=BackMarket.NextPrice(d);
            int capacity=BackMarket.Capacity(d);
            int free=BackMarket.FreeShelves(d);
            int available=BackMarket.Available(d);
            bool installed=d.marketOwned && d.marketTier>=2;
            marketBalance.text=$"You have {d.vibes:N0} vibes";
            stockBanner.text=d.marketOwned?$"Backpack   {d.bud:N0} loose bud       Shelf space left   {free:N0} / {capacity:N0}":"Run the shop and earn vibes from passing drivers";
            quantities[0].text=d.marketOwned?$"{d.marketStock:N0} for sale":"1 bud per jar";
            quantities[1].text=d.marketOwned?$"{d.marketDabs:N0} for sale":"1 bud per jar";
            bool automatic=BackMarket.AutoStock(d);
            marketHelp.text=!d.marketOwned?"Bring loose bud from the field. The shop starts empty.\nOne bud fills one jar of bud or dabs.":
                automatic?"Auto restock draws up to 7 loose bud per second from your backpack.\nIt leaves your roller reserve alone and balances both shelves.":
                "Each jar takes 1 loose bud from your backpack.\nThe shop presses dab orders. Golden bud stays with you.";
            bool manual=d.marketOwned && !automatic && available>0;
            for(int row=0;row<2;row++)
            {
                stockAction[row].text=manual?"":!d.marketOwned?(row==0?"Stock with loose bud.":"The shop presses loose bud."):
                    free<=0?"Shelves full":d.bud<=0?"No loose bud in your backpack":
                    automatic?"Auto restock on":"Bring loose bud to stock jars";
                for(int j=0;j<3;j++)
                {
                    var button=transfers[row*3+j];
                    button.gameObject.SetActive(manual);
                    if(!manual)continue;
                    int amount=j==0?Mathf.Min(10,available):j==1?(available+1)/2:available;
                    button.GetComponentInChildren<Text>().text=j==0?$"Stock {amount}":j==1?$"Half ({amount:N0})":$"Fill ({amount:N0})";
                }
            }
            marketPurchase.interactable=installed || (cost>0 && d.vibes>=cost);
            priceLabel.color=marketPurchase.interactable?Pine:Palette.Cream;
            string item=!d.marketOwned?"Buy Cheefas Spot":d.marketTier==0?"Expand shop storage":"Install auto restock";
            priceLabel.text=installed?(automatic?"Pause backpack restocking":"Turn on backpack restocking"):$"{item}   /   {cost:N0} vibes";
            marketSales.text=d.marketOwned?$"{d.marketEarnings:N0} vibes earned    /    {d.marketSold:N0} sold toward goal":"Customers only buy jars on the shelves";
            string action=free<=0?"Shelves full. Close the book to resume sales.":
                d.bud<=0?"Harvest some bud to restock from your backpack.":
                automatic?"Close the book to resume automatic restocking.":
                $"You can stock {available:N0} jars now. Close the book to resume sales.";
            string help=d.marketTier==0?"Expand storage to hold 840 jars.":
                !installed?"Auto restock uses up to 7 backpack bud per second.":automatic?"Pause to fill jars by hand.":"Backpack restocking is paused.";
            if(d.pipeline>0)help+="\n"+(d.pipeline==1?"Silo ships bud":"Silo ships bud and dabs")+$"   /   {d.siloBud:N0} bud in silo";
            marketNote.text=d.marketOwned?action+"\n"+help:
                "Stock either shelf after purchase. Customers arrive when you close the book.\nEach jar sold counts toward the farm goal.";
        }
    }
}
