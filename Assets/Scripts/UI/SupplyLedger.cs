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
        Text _balance, _receipt, _costNote;
        readonly LedgerInk[] _ranks=new LedgerInk[9];
        readonly SupplyRow[] _entries=new SupplyRow[10];
        readonly FieldIllustration[] _stockArt=new FieldIllustration[10];
        int _inspected=-1;
        float _receiptUntil;

        internal void InspectSupply(int item)
        {
            if(_inspected==item)return;
            if(_inspected>=0)
            {
                _entries[_inspected].Highlight(false);
                _stockArt[_inspected].AnimateTool(-1,false,false);
            }
            _inspected=item;
            if(item>=0)
            {
                _receiptUntil=0;
                _entries[item].Highlight(true);
            }
            ExplainSupply(GameManager.Instance);
        }

        internal void LeaveSupply(int item)
        {
            if(_inspected==item)InspectSupply(-1);
        }

        void SupplyTick(GameManager game)
        {
            if(_receiptUntil>0 && Time.unscaledTime>=_receiptUntil)
            {
                _receiptUntil=0;
                ExplainSupply(game);
            }
            if(_inspected<0 || (Symbols[_inspected]>3 && _inspected!=2 && _inspected!=6))return;
            float phase=Mathf.Repeat(Time.unscaledTime*.65f,1.32f);
            _stockArt[_inspected].AnimateTool(phase>1?-1:phase,false,_inspected==1);
        }

        void ExplainSupply(GameManager game)
        {
            if(_receiptUntil>Time.unscaledTime)return;
            int i=_inspected;
            if(i<0)
            {
                _receipt.text="Current → next level. Point to an item for tips.";
                _costNote.text="Select a gold price to buy";
                return;
            }
            var type=(UpgradeType)i;
            bool supply=i==9;
            int level=supply?0:game.UpgradeLevel(type);
            bool max=!supply && level>=GameManager.MaxLevel(type);
            int next=max?level:level+1;
            bool locked=type==UpgradeType.Rig && game.Data.press==0;
            int cost=supply?GameManager.TobaccoPrice:game.UpgradeCost(type);
            int rest=game.Data.vibes-cost;
            _costNote.text=max?"Fully upgraded":locked?"Buy the farm press first":
                rest<0?$"{-rest:N0} more vibes needed":$"{rest:N0} vibes after purchase";
            int crate=game.HarvestCapacity, pack=game.JointCapacity;
            string tractor=level>0 && !max ?
                $"Cuts every {GameManager.TractorInterval(level):0.##} → {GameManager.TractorInterval(next):0.##} s. Stops when the crate fills." :
                "Harvests automatically and waits when the crate is full.";
            string storage=$"Your crate holds {crate:N0} bud. Upgrade the crate for a full batch.";
            string joints=$"Your case holds {pack:N0} joints. Upgrade the case for a full batch.";
            _receipt.text=type switch
            {
                UpgradeType.Lungs=>GameManager.LungBatch(next)>pack?joints:"Select joints with 1. Hold the left mouse button to smoke.",
                UpgradeType.Rolling=>GameManager.RollBatch(next)>pack && pack<=crate?joints:
                    GameManager.RollBatch(next)>crate?storage:"Hold R to roll loose bud into joints.",
                UpgradeType.Harvesting=>GameManager.HarvestBatch(next)>crate?storage:
                    $"Hold E to sweep within {GameManager.HarvestRange(next):0.##} m. The fork equips automatically.",
                UpgradeType.Bong=>GameManager.BongBatch(next)>crate?storage:"Select with 2. Hold the left mouse button to use loose bud.",
                UpgradeType.Press=>GameManager.PressBatch(next)>crate?storage:"Hold F at the press table to the right of the barn doors.",
                UpgradeType.Rig=>locked?"The rig uses concentrate from the barn press.":"Press Q to use concentrate anywhere on the farm.",
                UpgradeType.Tractor=>GameManager.TractorBatch(next)>crate?storage:tractor,
                UpgradeType.HarvestCrate=>"The crate holds loose bud from hand tools and the tractor.",
                UpgradeType.JointCase=>"The case holds rolled joints. Smoking frees up space.",
                _=>"Press T for a 15-second speed boost. Each purchase adds one use."
            };
        }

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
            var paper=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            foreach(bool left in new[]{true,false})
            {
                var grain=new GameObject("Cotton paper",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RawImage>();
                grain.transform.SetParent(cover,false);
                SetRect(grain.rectTransform,new(left?.011f:.5f,.022f),new(left?.5f:.989f,.986f),default,default);
                grain.texture=paper;
                grain.uvRect=left?new Rect(.14f,.13f,.72f,.74f):new Rect(.86f,.13f,-.72f,.74f);
                grain.color=new Color(1,1,1,.42f);
                grain.raycastTarget=false;
            }
            for(int i=0;i<14;i++)
            {
                float shade=1-i/14f;
                Paper("Gutter",new Color(.24f,.09f,.03f,.026f*shade),.5f-(i+1)*.002f,.136f,.5f+(i+1)*.002f,.986f);
            }
            Paper("Spine",new Color32(136,82,42,128),.4992f,.136f,.5008f,.986f);
            Paper("Masthead",Pine,.011f,.838f,.989f,.986f);
            Paper("Gold rule",Ochre,.011f,.833f,.989f,.84f);
            LedgerInk.Add(cover,Vector2.zero,Vector2.one);
            var title=Print(cover,"Farm Supply",70,Palette.Cream,.04f,.85f,.389f,.974f);
            title.font=Resources.Load<Font>("Fonts/Rye-Regular") ?? _font;
            var crest=CreateImage("Orchard mark",cover,Color.clear,new(.379f,.842f),new(.628f,.985f),default,default);
            crest.raycastTarget=false;
            TitleOrnament.Sprig(crest.transform,false);
            TitleOrnament.Sprig(crest.transform,true);
            TitleOrnament.Sunrise(crest.transform);
            _balance=Print(cover,"Balance",42,Ochre,.58f,.85f,.958f,.974f,TextAnchor.MiddleRight);
            Print(cover,"FIELDWORK   &   STORAGE",23,Umber,.042f,.763f,.47f,.827f);
            Print(cover,"EQUIPMENT   &   SUPPLIES",23,Umber,.535f,.763f,.956f,.827f);
            _upgradeButtons=new Button[Goods.Length];
            _upgradeButtonTexts=new Text[Goods.Length];
            for(int k=0;k<CatalogOrder.Length;k++)
            {
                int item=CatalogOrder[k];
                float x=k<5 ? .036f : .529f;
                float y=.76f-(k%5)*.124f;
                Transform row=Paper(Goods[item],Color.clear,x,y-.124f,x+.435f,y);
                CreateImage("Rule",row,new Color32(149,94,51,112),new(0,.986f),Vector2.one,default,default).raycastTarget=false;
                _entries[item]=row.gameObject.AddComponent<SupplyRow>();
                _entries[item].Bind(this,item);
                if(item<9)_ranks[item]=LedgerInk.Add(row,new(.53f,.25f),new(.69f,.41f));
                _stockArt[item]=FieldIllustration.Add(row,Symbols[item],new(.001f,.12f),new(.14f,.88f));
                Print(row,Goods[item],31,Pine,.151f,.46f,.536f,.931f);
                _levels[item]=Print(row,"Level",21,Umber,.53f,.47f,.69f,.91f,TextAnchor.MiddleRight);
                _benefits[item]=Print(row,"Effect",23,Umber,.151f,.087f,item==9?.704f:.524f,.489f);
                var buy=CreateButton("Buy",row,"",new(.721f,.227f),new(.996f,.777f),Ochre,Pine,25);
                var price=buy.GetComponentInChildren<Text>();
                price.rectTransform.anchorMin=new(.045f,.05f);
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
            Paper("Cashier strip",new Color32(255,222,133,100),.011f,.023f,.989f,.135f);
            Paper("Counter rule",Ochre,.011f,.132f,.989f,.136f);
            _receipt=Print(cover,"Counter",25,Pine,.04f,.037f,.505f,.124f);
            _costNote=Print(cover,"Balance preview",24,new Color32(125,54,22,255),.515f,.037f,.727f,.124f,TextAnchor.MiddleRight);
            var close=CreateButton("Close Supply",cover,"TAB    Close",new(.745f,.043f),new(.965f,.119f),Pine,Palette.Cream,24);
            TitleOrnament.Plate(close,true);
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
                _receipt.text=item==9 ? "Rush tobacco purchased. Press T in the field."
                    : $"{Goods[item]} upgraded to level {game.UpgradeLevel((UpgradeType)item)}.";
            if (cost > 0 && item == (int)UpgradeType.Harvesting)
                _receipt.text=$"Pitchfork equipped. Hold E to sweep up to {GameManager.HarvestBatch(game.Data.harvesting)} plants.";
            if(cost>0)
            {
                _costNote.text=$"Paid {cost:N0} vibes";
                _receiptUntil=Time.unscaledTime+1.8f;
            }
            RefreshShop(game);
        }

        static string Benefit(UpgradeType type,int owned,int max)
        {
            int next=Mathf.Min(owned+1,max);
            string Change(System.Func<int,int> count)
            {
                int current=count(owned);
                if(current==0 || owned==next) return count(next).ToString("N0");
                return $"{current:N0} → {count(next):N0}";
            }
            return type switch
            {
                UpgradeType.Lungs => $"{Change(GameManager.LungBatch)} joints per hit",
                UpgradeType.Rolling => $"{Change(GameManager.RollBatch)} per roll",
                UpgradeType.Harvesting => $"{Change(GameManager.HarvestBatch)} plants per sweep",
                UpgradeType.Bong => $"{Change(GameManager.BongBatch)} bud per hit",
                UpgradeType.Press => $"{Change(GameManager.PressBatch)} bud per press",
                UpgradeType.Rig => $"{Change(GameManager.DabBatch)} pressed per dab",
                UpgradeType.Tractor => $"{Change(GameManager.TractorBatch)} plants every {GameManager.TractorInterval(next):0.##} s",
                UpgradeType.HarvestCrate => $"{Change(GameManager.CrateSize)} bud capacity",
                _ => $"{Change(GameManager.CaseSize)} joint capacity"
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
                if(!supply)_ranks[i].Levels(owned,max);
                if(i==2)_stockArt[i].ForkPreview(Mathf.Min(max,owned+1));
                _benefits[i].text=supply ? "15 s speed boost   ·   T" : Benefit(type,owned,max);
                _upgradeButtonTexts[i].text=done ? "Maxed" : locked ? "Needs press" : $"{cost:N0} vibes";
                _upgradeButtons[i].interactable=available;
                _upgradeButtons[i].image.color=available ? Ochre : done ? new Color32(166,208,166,255) : new Color32(222,204,174,255);
                _upgradeButtonTexts[i].color=available||done ? Pine : Umber;
            }
            ExplainSupply(game);
        }
    }
}
