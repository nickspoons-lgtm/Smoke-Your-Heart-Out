using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        static readonly string[] Goods = { "Iron lungs", "Quick fingers", "Pitchfork", "Bong", "Farm press",
            "Dab rig", "Green tractor", "Harvest crate", "Joint case", "Rush tobacco" };
        static readonly int[] Symbols = { 5, 0, 6, 1, 2, 3, 7, 8, 9, 10 };
        static readonly int[] CatalogOrder = { 0,1,2,7,8,3,4,5,6,9 };
        static readonly Color Pine = new Color32(23,62,52,255);
        static readonly Color Umber = new Color32(98,59,39,255);
        static readonly Color Ochre = new Color32(255,192,68,255);
        readonly Text[] _benefits = new Text[10], _levels = new Text[10];
        Text _balance, _receipt;

        void BuildShop()
        {
            _shopRoot=CreateRoot("Farm Supply");
            CreateImage("Shop Dim",_shopRoot.transform,Palette.WithAlpha(Palette.Ink,.67f),Vector2.zero,Vector2.one,default,default);
            var cover=CreatePanel("Supply Ledger",_shopRoot.transform,new Color32(99,48,31,255),
                new(.097f,.054f),new(.903f,.946f),default,default).transform;
            Transform Paper(string name, Color tint, float x,float y,float u,float v)
            {
                var image=CreateImage(name,cover,tint,new(x,y),new(u,v),default,default);
                image.raycastTarget=false;
                return image.transform;
            }
            Text Print(Transform root,string words,int size,Color tint,float l,float b,float r,float t,TextAnchor alignment=TextAnchor.MiddleLeft)
            {
                var text=FieldText(root,words,size,tint,l,b,r,t,alignment);
                text.text=words;
                return text;
            }
            Paper("Page edges",new Color32(200,151,90,255),.008f,.013f,.992f,.989f);
            Paper("Left page",new Color32(255,244,211,255),.011f,.022f,.5f,.986f);
            Paper("Right page",new Color32(255,240,202,255),.5f,.022f,.989f,.986f);
            for(int i=0;i<14;i++)
            {
                float shade=1-i/14f;
                Paper("Gutter",new Color(.24f,.09f,.03f,.026f*shade),.5f-(i+1)*.002f,.022f,.5f+(i+1)*.002f,.986f);
            }
            Paper("Spine",new Color32(136,82,42,128),.4992f,.023f,.5008f,.986f);
            Paper("Masthead",Pine,.011f,.838f,.989f,.986f);
            Paper("Gold rule",Ochre,.011f,.833f,.989f,.84f);
            var title=Print(cover,"Farm Supply",70,Palette.Cream,.04f,.85f,.56f,.974f);
            title.font=Resources.Load<Font>("Fonts/Rye-Regular") ?? _font;
            _balance=Print(cover,"Balance",42,Ochre,.58f,.85f,.958f,.974f,TextAnchor.MiddleRight);
            Print(cover,"FIELDWORK   /   STORAGE",23,Umber,.042f,.763f,.47f,.827f);
            Print(cover,"EQUIPMENT   /   SUPPLIES",23,Umber,.535f,.763f,.956f,.827f);
            _upgradeButtons=new Button[Goods.Length];
            _upgradeButtonTexts=new Text[Goods.Length];
            for(int k=0;k<CatalogOrder.Length;k++)
            {
                int item=CatalogOrder[k];
                float x=k<5 ? .036f : .529f;
                float y=.76f-(k%5)*.124f;
                Transform row=Paper(Goods[item],Color.clear,x,y-.124f,x+.435f,y);
                CreateImage("Rule",row,new Color32(149,94,51,112),new(0,.986f),Vector2.one,default,default).raycastTarget=false;
                FieldIllustration.Add(row,Symbols[item],new(.001f,.12f),new(.14f,.88f));
                Print(row,Goods[item],31,Pine,.151f,.46f,.536f,.931f);
                _levels[item]=Print(row,"Level",21,Umber,.53f,.47f,.69f,.91f,TextAnchor.MiddleRight);
                _benefits[item]=Print(row,"Effect",23,Umber,.151f,.087f,.704f,.489f);
                var buy=CreateButton("Buy",row,"",new(.721f,.227f),new(.996f,.777f),Ochre,Pine,25);
                var price=buy.GetComponentInChildren<Text>();
                price.resizeTextForBestFit=true;
                price.resizeTextMaxSize=25;
                price.resizeTextMinSize=14;
                var colors=buy.colors;
                colors.disabledColor=Color.white;
                buy.colors=colors;
                _upgradeButtons[item]=buy;
                _upgradeButtonTexts[item]=price;
                buy.onClick.AddListener(()=>Purchase(item));
            }
            Paper("Footer rule",Umber,.035f,.136f,.965f,.139f);
            _receipt=Print(cover,"Counter",24,Pine,.042f,.041f,.716f,.127f);
            var close=CreateButton("Close Supply",cover,"TAB    Close",new(.745f,.043f),new(.965f,.119f),Pine,Palette.Cream,24);
            close.onClick.AddListener(()=>SetShop(false));
        }

        void Purchase(int item)
        {
            var game=GameManager.Instance;
            int before=game.Data.vibes;
            if(item==9) game.BuyTobacco();
            else game.BuyUpgrade((UpgradeType)item);
            int cost=before-game.Data.vibes;
            if(cost>0)
                _receipt.text=item==9 ? $"Rush tobacco purchased for {cost} vibes. Press T in the field."
                    : $"{Goods[item]} upgraded to level {game.UpgradeLevel((UpgradeType)item)} for {cost} vibes.";
            if (cost > 0 && item == (int)UpgradeType.Harvesting)
                _receipt.text=$"Pitchfork equipped. Hold E to sweep up to {GameManager.HarvestBatch(game.Data.harvesting)} plants.";
            RefreshShop(game);
        }

        static string Benefit(UpgradeType type,int level)
        {
            return type switch
            {
                UpgradeType.Lungs => $"Up to {GameManager.LungBatch(level):N0} joints per hit",
                UpgradeType.Rolling => $"Roll up to {GameManager.RollBatch(level):N0} at once",
                UpgradeType.Harvesting => $"Sweep {GameManager.HarvestBatch(level)} plants    E",
                UpgradeType.Bong => $"{GameManager.BongBatch(level)} bud per hit",
                UpgradeType.Press => $"Barn table: {GameManager.PressBatch(level)} bud per press",
                UpgradeType.Rig => $"Use up to {GameManager.DabBatch(level):N0} pressed",
                UpgradeType.Tractor => $"Cut {GameManager.TractorBatch(level)} every {GameManager.TractorInterval(level):0.##} s",
                UpgradeType.HarvestCrate => $"Hold {GameManager.CrateSize(level):N0} bud",
                _ => $"Hold {GameManager.CaseSize(level):N0} joints"
            };
        }

        private void RefreshShop(GameManager game)
        {
            if (_upgradeButtons==null) return;
            _balance.text=$"{game.Data.vibes:N0} vibes";
            for(int i=0;i<Goods.Length;i++)
            {
                bool supply=i==9;
                UpgradeType type=(UpgradeType)i;
                int max=supply ? 0 : GameManager.MaxLevel(type);
                int owned=supply ? game.Data.tobacco : game.UpgradeLevel(type);
                bool done=!supply && owned>=max;
                bool locked=type==UpgradeType.Rig && game.Data.press==0;
                int cost=supply ? GameManager.TobaccoPrice : game.UpgradeCost(type);
                bool available=!done && !locked && game.Data.vibes>=cost;
                _levels[i].text=supply ? $"{owned:N0} left" : $"{owned} / {max}";
                _benefits[i].text=supply ? "15 s speed boost   ·   T" : Benefit(type,Mathf.Min(owned+1,max));
                _upgradeButtonTexts[i].text=done ? "Maxed" : locked ? "Needs press" : $"{cost:N0} vibes";
                _upgradeButtons[i].interactable=available;
                _upgradeButtons[i].image.color=available ? Ochre : done ? new Color32(166,208,166,255) : new Color32(222,204,174,255);
                _upgradeButtonTexts[i].color=available||done ? Pine : Umber;
            }
        }
    }
}
