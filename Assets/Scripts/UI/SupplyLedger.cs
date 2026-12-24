using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        static readonly string[] Goods = { "Iron lungs", "Quick fingers", "Pitchfork", "Bong", "Farm press",
            "Dab rig", "Green tractor", "Harvest crate", "Joint case", "Rush tobacco", "Barn ticket", "Baco boost", "Farm truck", "Auto roller", "Traction", "Pocket press", "Visine", "Carrot bunch", "Reach", "Combine", "Robots", "Silo", "Jetpack", "Bacco tolerance", "Clipper speed", "Pipeline", "Delivery", "Large bong", "Large rig" };
        static readonly int[] Symbols = { 5, 0, 6, 1, 21, 3, 7, 8, 9, 10, 11, 12, 13, 14, 15, 2, 16, 17, 19, 7, 6, 8, 12, 10, 6, 21, 8, 1, 3 };
        static readonly int[] CatalogOrder = { 0,1,7,8,Reach,Clipper,9,11,Tolerance,10,Drops,Carrots };
        static readonly Color Pine = new Color32(23,62,52,255);
        static readonly Color Umber = new Color32(98,59,39,255);
        static readonly Color Ochre = new Color32(255,192,68,255);
        readonly Text[] _names=new Text[Goods.Length];
        readonly Text[] _benefits = new Text[Goods.Length], _levels = new Text[Goods.Length];
        Text _balance, _receipt, _costNote, _soldOut;
        readonly LedgerInk[] _ranks=new LedgerInk[Goods.Length];
        readonly SupplyRow[] _entries=new SupplyRow[Goods.Length];
        readonly FieldIllustration[] _stockArt=new FieldIllustration[Goods.Length];
        const int Packet=9, Ticket=10, Boost=11, Drops=16, Carrots=17, Reach=18, Tolerance=23, Clipper=24, Pipe=25, Delivery=26, BigBong=27, BigRig=28;
        static bool IsVisitItem(int i)=>i==Drops || i==Carrots;
        static UpgradeType Product(int i)=>i==BigBong?UpgradeType.LargeBong:i==BigRig?UpgradeType.LargeRig:i==Delivery?UpgradeType.Delivery:i==Pipe?UpgradeType.Pipeline:i==Clipper?UpgradeType.ClipperSpeed:i==Tolerance?UpgradeType.Tolerance:i==22?UpgradeType.Jetpack:i==20?UpgradeType.Fleet:i==21?UpgradeType.Silo:i==19?UpgradeType.Combine:i==Reach?UpgradeType.Reach:i==15?UpgradeType.PortablePress:i==Boost?UpgradeType.Tobacco:i==12?UpgradeType.Truck:i==13?UpgradeType.AutoRoller:i==14?UpgradeType.Traction:(UpgradeType)i;
        static int Price(GameManager game,int i)=>i==Drops?GameManager.DropsPrice:i==Carrots?GameManager.CarrotPrice:i==Ticket?GameManager.TicketPrice:
            i==Packet?GameManager.TobaccoPrice:game.UpgradeCost(Product(i));
        int _inspected=-1;
        float _receiptUntil;
        Text _leftTitle, _rightTitle, _pageLabel;
        readonly Button[] _toolPrices=new Button[8];
        readonly Text[] _toolLabels=new Text[8];
        readonly GameObject[] _toolRows=new GameObject[8];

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
            if(_inspected<0 || (Symbols[_inspected]>3 && _inspected!=4 && _inspected!=2 && _inspected!=6))return;
            float phase=Mathf.Repeat(Time.unscaledTime*.65f,1.32f);
            _stockArt[_inspected].AnimateTool(phase>1?-1:phase,false,_inspected==1);
        }

        static string RollerTip(int rank)
        {
            string tip=rank switch
            {
                1=>"At the bench, X loads bud and Z collects joints. V pauses.",
                7=>"Bud transfers automatically. Z collects joints at the bench.",
                8=>"Automatic loading and collection. V pauses both.",
                _=>"X loads and Z collects. C sets how much bud stays in your backpack."
            };
            return $"{GameManager.BinSize(rank):N0} slots per bin. {tip}";
        }

        void ExplainSupply(GameManager game)
        {
            if(_receiptUntil>Time.unscaledTime)return;
            if(_side==1)
            {
                int tier=game.Data.harvesting;
                bool maxed=tier==_toolPrices.Length;
                _receipt.text="Hold E to sweep the rows ahead until your crate fills.";
                _costNote.text=maxed?"Top chainsaw equipped":"Choose either tool";
                return;
            }
            int i=_inspected;
            if(i<0)
            {
                _receipt.text="Point to an item to see what it does.";
                _costNote.text="Select a gold price to buy";
                return;
            }
            var type=Product(i);
            bool supply=i==Packet || i==Ticket || IsVisitItem(i);
            int level=supply?0:game.UpgradeLevel(type);
            bool max=!supply && level>=GameManager.MaxLevel(type);
            int next=max?level:level+1;

            int cost=Price(game,i);
            int rest=game.Data.vibes-cost;
            _costNote.text=max?"Fully upgraded":
                rest<0?$"{-rest:N0} more vibes needed":$"{rest:N0} vibes after purchase";
            if(i==Tolerance){_receipt.text=$"Bacco tolerance rises to {GameManager.StreakLimit(next)}. Rest 30s after the boost wears off to reset.";return;}
            if(i==Clipper){_receipt.text="Cut faster with shears, forks and chainsaws. Hold E to keep cutting.";return;}
            if(i==Reach){_receipt.text="Cut farther away. Width and plants per swing stay the same.";return;}
            if(IsVisitItem(i))
            {
                _receipt.text=i==Drops?"Applies eye drops for the 7 PM visit.":"Plants a row of carrots along the front of the field.";
                return;
            }
            if(i==Ticket) { _receipt.text="Hold B to go home on foot or in your truck. Hold B again to return free."; return; }
            if(i==Packet || i==Boost)
            {
                _receipt.text=i==Packet ? $"T boosts for {game.BoostDuration}s. Streak resets 30s after it wears off." :
                    "Extends each packet up to 120 seconds.";
                return;
            }
            int crate=game.HarvestCapacity, pack=game.JointCapacity;
            string tractor=level>0 && !max ?
                $"Cuts every {GameManager.TractorInterval(level):0.##} → {GameManager.TractorInterval(next):0.##} s. Stops when the crate fills." :
                "Harvests automatically and waits when the crate is full.";
            string storage=$"Your crate holds {crate:N0} bud. Upgrade the crate for a full batch.";
            string joints=$"Your case holds {pack:N0} joints. Upgrade the case for a full batch.";
            _receipt.text=type switch
            {
                UpgradeType.AutoRoller=>RollerTip(next),
                UpgradeType.Traction=>"Tires shorten braking distances and reduce sliding in turns, especially in drizzle.",
                UpgradeType.PortablePress=>"Scroll to the press and click, or hold 4. Use E at the farm press.",
                UpgradeType.Truck=>level==0?"Press G beside your pickup at the barn. M shows where you parked.":$"Toggle E while driving through crops to cut a {OrchardTruck.CutWidth(next)} m strip. Uses crate space.",
                UpgradeType.Lungs=>GameManager.LungBatch(next)>pack?joints:"1   /   Hold right mouse. Each regular joint earns 1 vibe.",
                UpgradeType.Rolling=>GameManager.RollBatch(next)>pack && pack<=crate?joints:
                    GameManager.RollBatch(next)>crate?storage:"Hold R to roll loose bud into joints.",
                UpgradeType.Harvesting=>
                    $"Hold E to sweep within {GameManager.HarvestRange(next)+GameManager.ReachBonus(game.Data.reach):0.##} m. {(next>GameManager.ForkLimit?"Chainsaw":"Pitchfork")} equips automatically.",
                UpgradeType.Bong=>GameManager.BongBatch(next)>crate?storage:"Select with 2. Hold the right mouse button to use loose bud.",
                UpgradeType.Press=>GameManager.PressBatch(next)>crate?storage:"Hold E at the press table outside, right of the barn doors.",
                UpgradeType.Rig=>"Press Q to use concentrate anywhere on the farm.",
                UpgradeType.Tractor=>GameManager.TractorBatch(next)>crate?storage:tractor,
                UpgradeType.HarvestCrate=>"The crate holds loose bud from hand tools and the tractor.",
                UpgradeType.JointCase=>"The case holds rolled joints. Smoking frees up space.",
                _=>""
            };
        }

        void BuildShop()
        {
            _shopRoot=CreateRoot("Farm Supply");
            CreateImage("Shop Dim",_shopRoot.transform,Palette.WithAlpha(Palette.Ink,.67f),Vector2.zero,Vector2.one,default,default);
            var cover=CreatePanel("Supply Ledger",_shopRoot.transform,new Color32(99,48,31,255),
                new(.097f,.116f),new(.903f,.884f),default,default).transform;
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
            _leftTitle=Print(cover,"PERSONAL   UPGRADES",23,Umber,.042f,.763f,.47f,.827f);
            _rightTitle=Print(cover,"BARN   SUPPLIES",23,Umber,.535f,.763f,.956f,.827f);
            _soldOut=Print(cover,"All personal upgrades owned",30,Pine,.045f,.34f,.461f,.59f,TextAnchor.MiddleCenter);
            _upgradeButtons=new Button[Goods.Length];
            _upgradeButtonTexts=new Text[Goods.Length];
            for(int k=0;k<CatalogOrder.Length;k++)
            {
                int item=CatalogOrder[k];
                float x=k<5 ? .036f : .529f;
                float h=.62f/5;
                float y=.76f-(k%5)*h;
                Transform row=Paper(Goods[item],Color.clear,x,y-h,x+.435f,y);
                CreateImage("Rule",row,new Color32(149,94,51,112),new(0,.986f),Vector2.one,default,default).raycastTarget=false;
                _entries[item]=row.gameObject.AddComponent<SupplyRow>();
                _entries[item].Bind(this,item);
                if(!IsVisitItem(item) && item!=Ticket && item!=Packet)_ranks[item]=LedgerInk.Add(row,new(.53f,.447f),new(.69f,.56f));
                _stockArt[item]=FieldIllustration.Add(row,Symbols[item],new(.001f,.12f),new(.14f,.88f));
                _names[item]=Print(row,Goods[item],31,Pine,.151f,.46f,.536f,.931f);
                _levels[item]=Print(row,"Level",21,Umber,.53f,.586f,.69f,.98f,TextAnchor.MiddleRight);
                _benefits[item]=Print(row,"Effect",23,Umber,.151f,.087f,.704f,.489f);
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
            for(int k=0;k<_toolRows.Length;k++)
            {
                int rank=k;
                int tier=rank+1;
                bool fork=rank<GameManager.ForkLimit;
                float x=fork?.036f:.529f, y=.76f-(rank%4)*.155f;
                string name=fork?$"Pitchfork {tier}":$"Chainsaw {tier-GameManager.ForkLimit}";
                Transform row=Paper(name,Color.clear,x,y-.155f,x+.435f,y);
                _toolRows[rank]=row.gameObject;
                CreateImage("Rule",row,new Color32(149,94,51,112),new(0,.986f),Vector2.one,default,default).raycastTarget=false;
                FieldIllustration.Add(row,Symbols[2],new(.001f,.12f),new(.14f,.88f)).ForkPreview(tier);
                Print(row,name,31,Pine,.151f,.46f,.69f,.931f);
                Print(row,$"{GameManager.SweepLimit(tier)} max   /   {GameManager.HarvestRange(tier)+GameManager.ReachBonus(GameManager.Instance.Data.reach):0.##} m",23,Umber,.151f,.087f,.704f,.489f);
                var buy=CreateButton($"Buy tool {tier}",row,"",new(.721f,.227f),new(.996f,.777f),Ochre,Pine,25);
                _toolPrices[rank]=buy;
                var price=_toolLabels[rank]=buy.GetComponentInChildren<Text>();
                price.resizeTextForBestFit=true;
                price.resizeTextMaxSize=25;
                price.resizeTextMinSize=14;
                var colors=buy.colors;
                colors.disabledColor=Color.white;
                buy.colors=colors;
                buy.onClick.AddListener(()=>{
                    if(_side==1 && GameManager.Instance.ToolLevel(rank)==rank)Purchase(2,rank);
                });
            }
            Paper("Footer rule",Umber,.035f,.136f,.965f,.139f);
            Paper("Cashier strip",new Color32(255,222,133,100),.011f,.023f,.989f,.135f);
            Paper("Counter rule",Ochre,.011f,.132f,.989f,.136f);
            _receipt=Print(cover,"Counter",25,Pine,.04f,.037f,.505f,.124f);
            _costNote=Print(cover,"Balance preview",24,new Color32(125,54,22,255),.515f,.037f,.727f,.124f,TextAnchor.MiddleRight);
            var turn=CreateButton("Turn ledger page",cover,"",new(.735f,.043f),new(.865f,.119f),Ochre,Pine,22);
            _pageLabel=turn.GetComponentInChildren<Text>();
            turn.onClick.AddListener(()=>{
                InspectSupply(-1);
                _receiptUntil=0;
                SelectDisplay(1-_side);
                RefreshShop(GameManager.Instance);
            });
            var close=CreateButton("Close Supply",cover,"Esc",new(.875f,.043f),new(.965f,.119f),Pine,Palette.Cream,24);
            TitleOrnament.Plate(close,true);
            close.onClick.AddListener(()=>SetShop(false));
        }

        void Purchase(int item,int toolRank=-1)
        {
            var game=GameManager.Instance;
            int before=game.Data.vibes;
            if(item==Drops || item==Carrots)game.BuyCoffeeSupply(item==Carrots);
            else if(item==Packet) game.BuyTobacco();
            else if(item==Ticket) game.BuyTicket();
            else game.BuyUpgrade(Product(item),toolRank);
            int cost=before-game.Data.vibes;
            if(cost>0)
                _receipt.text=item==Drops?"Eye drops applied.":item==Carrots?"Carrots planted in the front row.":item==15?"Pocket press equipped. Hold 4 in the field.":item==13 ? RollerTip(game.Data.autoRoller)
                    : item==14 ? $"New tread fitted. Dry grip +{OrchardTruck.GripBonus(game.Data.traction)}%."
                    : item==12 ? (game.Data.truck==1?"Press G at your pickup beside the barn.":"Rear cutter fitted. Tap E to turn it on or off.")
                    : item==Ticket ? "One round trip added. Hold B from the field."
                    : item==Packet ? "Rush tobacco purchased. Press T in the field."
                    : $"{Goods[item]} upgraded to level {game.UpgradeLevel(Product(item))}.";
            if (cost > 0 && item == (int)UpgradeType.Harvesting)
                _receipt.text=toolRank<GameManager.ForkLimit && game.Data.harvesting>GameManager.ForkLimit?"Pitchfork upgraded. Chainsaw stays equipped.":$"{(game.Data.harvesting>GameManager.ForkLimit?"Chainsaw":"Pitchfork")} equipped. Up to {GameManager.SweepLimit(game.Data.harvesting)} plants per swing.";
            if(cost>0)
            {
                _costNote.text=$"Paid {cost:N0} vibes";
                if(game.World.Shop && game.World.Shop.Contains(game.Player.transform.position))
                    game.World.Shop.RingSale(cost);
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
                UpgradeType.AutoRoller => $"{Change(GameManager.AutoBatch)} every {GameManager.AutoInterval(next):0.##} s",
                UpgradeType.Traction => $"{Change(OrchardTruck.GripBonus)}% dry grip bonus",
                UpgradeType.Truck => $"{OrchardTruck.TopSpeed(next)} km/h   ·   "+(next==1?"G to drive":$"{OrchardTruck.CutWidth(next)} m cutter"),
                UpgradeType.ClipperSpeed => $"{GameManager.CutInterval(GameManager.Instance.Data.harvesting,owned):0.00} \u2192 {GameManager.CutInterval(GameManager.Instance.Data.harvesting,next):0.00} s per cut",
                UpgradeType.Tolerance => $"{Change(GameManager.StreakLimit)} before nic sickness",
                UpgradeType.Tobacco => $"{GameManager.BoostSeconds(owned)} s → {GameManager.BoostSeconds(next)} s per packet",
                UpgradeType.Reach => $"{GameManager.Instance.HandReach:0.##} → {GameManager.HarvestRange(GameManager.Instance.Data.harvesting)+GameManager.ReachBonus(next):0.##} m",
                UpgradeType.Lungs => $"{Change(GameManager.LungBatch)} joints / {GameManager.JointSeconds(next):0.##} s",
                UpgradeType.Rolling => $"{Change(GameManager.RollBatch)} per roll / {GameManager.RollSeconds(next):0.##} s",
                UpgradeType.Harvesting => $"{Change(GameManager.SweepLimit)} plants per swing",
                UpgradeType.Bong => $"{Change(GameManager.BongBatch)} bud / {GameManager.BongSeconds(next):0.##} s",
                UpgradeType.Press => $"{Change(GameManager.PressBatch)} bud per press",
                UpgradeType.Rig => $"{Change(GameManager.DabBatch)} pressed / {GameManager.RigSeconds(next):0.##} s",
                UpgradeType.Tractor => $"{Change(GameManager.TractorBatch)} plants every {GameManager.TractorInterval(next):0.##} s",
                UpgradeType.PortablePress => "Scroll and click, or hold 4",
                UpgradeType.HarvestCrate => $"{Change(GameManager.Instance.BudLimit)} bud capacity",
                _ => $"{Change(GameManager.Instance.RollLimit)} joint capacity"
            };
        }

        private void RefreshShop(GameManager game)
        {
            if (_upgradeButtons==null) return;
            if(_side>1){RefreshDisplay(game);return;}
            bool tools=_side==1;
            _leftTitle.text=tools?"PITCHFORKS":"PERSONAL   UPGRADES";
            _rightTitle.text=tools?"CHAINSAWS":"BARN   SUPPLIES";
            _pageLabel.text=tools?"‹  Page 1":"Page 2  ›";
            foreach(var row in _toolRows)row.SetActive(tools);
            _balance.text=$"{game.Data.vibes:N0} vibes";
            if(tools)
            {
                foreach(int item in CatalogOrder)_entries[item].gameObject.SetActive(false);
                _soldOut.gameObject.SetActive(false);
                int current=game.Data.harvesting;
                for(int rank=0;rank<_toolPrices.Length;rank++)
                {
                    int price=GameManager.PriceAt(UpgradeType.Harvesting,rank);
                    var buy=_toolPrices[rank];
                    int ownedLevel=game.ToolLevel(rank);
                    buy.interactable=rank==ownedLevel && price<=game.Data.vibes;
                    buy.image.color=buy.interactable?Ochre:rank<ownedLevel?new Color32(187,213,175,255):new Color32(222,204,174,255);
                    _toolLabels[rank].text=rank<ownedLevel?(rank+1==current?"Equipped":"Owned"):$"{price:N0} vibes";
                }
                ExplainSupply(game);
                return;
            }
            int left=0,right=0;
            foreach(int i in CatalogOrder)
            {
                bool supply=i==Packet || i==Ticket || IsVisitItem(i);
                UpgradeType type=Product(i);
                int max=supply?0:GameManager.MaxLevel(type);
                int owned=IsVisitItem(i)?0:i==Ticket?game.Data.barnTickets:i==Packet?game.Data.tobacco:game.UpgradeLevel(type);
                bool sold=(i==Clipper && game.Data.harvesting>0) || (IsVisitItem(i) && (!game.CoffeePending || (i==Drops?game.Data.eyeDrops:game.Data.carrotRow))) || (!supply && owned>=max);
                if(sold && _inspected==i)InspectSupply(-1);
                _entries[i].gameObject.SetActive(!sold);
                if(sold)continue;
                bool personal=i==0 || i==1 || i==7 || i==8 || i==Reach || i==Clipper;
                int row=personal?left++:right++;
                int visits=game.CoffeePending?(game.Data.eyeDrops?0:1)+(game.Data.carrotRow?0:1):0;
                float height=personal || visits==2?.103f:visits==1?.124f:.155f;
                float x=personal?.036f:.529f,y=.76f-row*height;
                SetRect((RectTransform)_entries[i].transform,new(x,y-height),new(x+.435f,y),default,default);
                int cost=Price(game,i);
                bool available=game.Data.vibes>=cost;
                _levels[i].text=IsVisitItem(i)?"7 PM":supply?$"{owned:N0} left":$"{owned} / {max}";
                if(!supply)_ranks[i].Levels(owned,max);
                _benefits[i].text=i==Drops?"Clear red eyes":i==Carrots?"Plant the front row":i==Ticket?"One round trip   ·   B":
                    i==Packet?$"{game.BoostDuration} s speed boost   ·   T":Benefit(type,owned,max);
                _upgradeButtonTexts[i].text=$"{cost:N0} vibes";
                _upgradeButtons[i].interactable=available;
                _upgradeButtons[i].image.color=available?Ochre:new Color32(222,204,174,255);
                _upgradeButtonTexts[i].color=available?Pine:Umber;
            }
            _soldOut.gameObject.SetActive(left==0);
            ExplainSupply(game);
        }
    }
}
