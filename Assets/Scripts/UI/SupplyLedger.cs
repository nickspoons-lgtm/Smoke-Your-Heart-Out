using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        static readonly string[] Goods = { "Iron lungs", "Quick fingers", "Pitchfork", "Bong", "Farm press",
            "Dab rig", "Green tractor", "Harvest crate", "Joint case", "Rush tobacco", "Barn ticket", "Baco boost", "Farm truck", "Auto roller", "Traction", "Bucket", "Pocket press" };
        static readonly int[] Symbols = { 5, 0, 6, 1, 2, 3, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 2 };
        static readonly int[] CatalogOrder = { 0,1,2,15,7,8,12,14,3,4,16,5,6,13,9,11,10 };
        static readonly Color Pine = new Color32(23,62,52,255);
        static readonly Color Umber = new Color32(98,59,39,255);
        static readonly Color Ochre = new Color32(255,192,68,255);
        readonly Text[] _names=new Text[Goods.Length];
        readonly Text[] _benefits = new Text[Goods.Length], _levels = new Text[Goods.Length];
        Text _balance, _receipt, _costNote;
        readonly LedgerInk[] _ranks=new LedgerInk[Goods.Length];
        readonly SupplyRow[] _entries=new SupplyRow[Goods.Length];
        readonly FieldIllustration[] _stockArt=new FieldIllustration[Goods.Length];
        const int Packet=9, Ticket=10, Boost=11;
        static UpgradeType Product(int i)=>i==16?UpgradeType.PortablePress:i==15?UpgradeType.Hauling:i==Boost?UpgradeType.Tobacco:i==12?UpgradeType.Truck:i==13?UpgradeType.AutoRoller:i==14?UpgradeType.Traction:(UpgradeType)i;
        static int Price(GameManager game,int i)=>i==Ticket?GameManager.TicketPrice:
            i==Packet?GameManager.TobaccoPrice:game.UpgradeCost(Product(i));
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

        static string RollerTip(int rank)
        {
            string tip=rank switch
            {
                1=>"At the bench, X loads bud and Z collects joints. V pauses.",
                7=>"Bud transfers automatically. Z collects joints at the bench.",
                8=>"Automatic loading and collection. V pauses both.",
                _=>"X loads, Shift X unloads and Z collects. C sets a reserve."
            };
            return $"{GameManager.BinSize(rank):N0} slots per bin. {tip}";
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
            var type=Product(i);
            bool supply=i==Packet || i==Ticket;
            int level=supply?0:game.UpgradeLevel(type);
            bool max=!supply && level>=GameManager.MaxLevel(type);
            int next=max?level:level+1;
            bool locked=(i==16 && game.PortableLocked) || (i==15 && game.BarrowLocked) || (i==12 && game.TruckLocked) || (type==UpgradeType.Rig && game.Data.press==0) || (type==UpgradeType.Traction && game.Data.truck==0);
            int cost=Price(game,i);
            int rest=game.Data.vibes-cost;
            _costNote.text=max?"Fully upgraded":locked?(i==16?"18,000 vibes at 50%":i==15?"9,000 vibes at 25%":type==UpgradeType.Truck?"24,000 vibes at halfway":type==UpgradeType.Traction?"Buy the farm truck first":"Buy the farm press first"):
                rest<0?$"{-rest:N0} more vibes needed":$"{rest:N0} vibes after purchase";
            if(i==Ticket) { _receipt.text="Hold B in the field to spend one ticket. Hold B at the barn to return."; return; }
            if(i==Packet || i==Boost)
            {
                _receipt.text=game.PermaBaco ? "Perma Baco is always on. No more packets needed." :
                    i==Packet ? $"Press T for {game.BoostDuration} seconds of faster movement and actions." :
                    next==4 ? "Perma Baco keeps the speed boost active forever." : "Extends each packet. The final level unlocks Perma Baco.";
                if(game.PermaBaco)_costNote.text="Permanent boost";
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
                UpgradeType.PortablePress=>"Requires the farm press and 50% smoked. Hold F in the field. Uses the farm press batch size.",
                UpgradeType.Hauling=>game.BarrowLocked?game.BarrowHint:level==0?"Adds five slots each for bud and joints. Always equipped.":"Press H beside the teal wheelbarrow outside the barn. H returns it.",
                UpgradeType.Truck=>game.TruckLocked?game.TruckHint:level==0?"Press G beside the green pickup at the barn. M shows where you parked.":$"Hold E while driving through crops to cut a {OrchardTruck.CutWidth(next)} m strip. Uses crate space.",
                UpgradeType.Lungs=>GameManager.LungBatch(next)>pack?joints:"Select joints with 1. Hold the left mouse button to smoke.",
                UpgradeType.Rolling=>GameManager.RollBatch(next)>pack && pack<=crate?joints:
                    GameManager.RollBatch(next)>crate?storage:"Hold R to roll loose bud into joints.",
                UpgradeType.Harvesting=>GameManager.HarvestBatch(next)>crate?storage:
                    $"Hold E to sweep within {GameManager.HarvestRange(next):0.##} m. {(next>GameManager.ForkLimit?"Chainsaw":"Pitchfork")} equips automatically.",
                UpgradeType.Bong=>GameManager.BongBatch(next)>crate?storage:"Select with 2. Hold the left mouse button to use loose bud.",
                UpgradeType.Press=>GameManager.PressBatch(next)>crate?storage:"Hold F at the press table outside, right of the barn doors.",
                UpgradeType.Rig=>locked?"The rig uses concentrate from the barn press.":"Press Q to use concentrate anywhere on the farm.",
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
                float x=k<8 ? .036f : .529f;
                float h=.62f/(k<8?8:9);
                float y=.76f-(k<8?k:k-8)*h;
                Transform row=Paper(Goods[item],Color.clear,x,y-h,x+.435f,y);
                CreateImage("Rule",row,new Color32(149,94,51,112),new(0,.986f),Vector2.one,default,default).raycastTarget=false;
                _entries[item]=row.gameObject.AddComponent<SupplyRow>();
                _entries[item].Bind(this,item);
                if(item!=Ticket && item!=Packet)_ranks[item]=LedgerInk.Add(row,new(.53f,.447f),new(.69f,.56f));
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
            Paper("Footer rule",Umber,.035f,.136f,.965f,.139f);
            Paper("Cashier strip",new Color32(255,222,133,100),.011f,.023f,.989f,.135f);
            Paper("Counter rule",Ochre,.011f,.132f,.989f,.136f);
            _receipt=Print(cover,"Counter",25,Pine,.04f,.037f,.505f,.124f);
            _costNote=Print(cover,"Balance preview",24,new Color32(125,54,22,255),.515f,.037f,.727f,.124f,TextAnchor.MiddleRight);
            var close=CreateButton("Close Supply",cover,"ESC    Close",new(.745f,.043f),new(.965f,.119f),Pine,Palette.Cream,24);
            TitleOrnament.Plate(close,true);
            close.onClick.AddListener(()=>SetShop(false));
        }

        void Purchase(int item)
        {
            var game=GameManager.Instance;
            int before=game.Data.vibes;
            if(item==Packet) game.BuyTobacco();
            else if(item==Ticket) game.BuyTicket();
            else game.BuyUpgrade(Product(item));
            int cost=before-game.Data.vibes;
            if(cost>0)
                _receipt.text=item==16?"Pocket press equipped. Hold F in the field.":item==15?(game.Data.hauling==1?"Bucket equipped. Five extra slots each for bud and joints.":"Press H at the teal wheelbarrow beside the barn.") : item==13 ? RollerTip(game.Data.autoRoller)
                    : item==14 ? $"New tread fitted. Dry grip +{OrchardTruck.GripBonus(game.Data.traction)}%."
                    : item==12 ? (game.Data.truck==1?"Press G at the green pickup beside the barn.":"Rear cutter fitted. Hold E as you drive through crops.")
                    : item==Ticket ? "One round trip added. Hold B from the field."
                    : item==Boost && game.PermaBaco ? "Perma Baco is active for the rest of this farm."
                    : item==Packet ? "Rush tobacco purchased. Press T in the field."
                    : $"{Goods[item]} upgraded to level {game.UpgradeLevel(Product(item))}.";
            if (cost > 0 && item == (int)UpgradeType.Harvesting)
                _receipt.text=$"{(game.Data.harvesting>GameManager.ForkLimit?"Chainsaw":"Pitchfork")} equipped. Hold E to sweep up to {GameManager.HarvestBatch(game.Data.harvesting)} plants.";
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
                UpgradeType.AutoRoller => $"{Change(GameManager.AutoBatch)} every {GameManager.AutoInterval(next):0.##} s",
                UpgradeType.Traction => $"{Change(OrchardTruck.GripBonus)}% dry grip bonus",
                UpgradeType.Truck => $"{OrchardTruck.TopSpeed(next)} km/h   ·   "+(next==1?"G to drive":$"{OrchardTruck.CutWidth(next)} m cutter"),
                UpgradeType.Tobacco => owned>=max ? "Perma Baco active" : next==max ? "120 s → Perma Baco" : $"{15<<owned} s → {15<<next} s per packet",
                UpgradeType.Lungs => $"{Change(GameManager.LungBatch)} joints per hit",
                UpgradeType.Rolling => $"{Change(GameManager.RollBatch)} per roll",
                UpgradeType.Harvesting => $"{Change(GameManager.HarvestBatch)} plants per sweep",
                UpgradeType.Bong => $"{Change(GameManager.BongBatch)} bud per hit",
                UpgradeType.Press => $"{Change(GameManager.PressBatch)} bud per press",
                UpgradeType.Rig => $"{Change(GameManager.DabBatch)} pressed per dab",
                UpgradeType.Tractor => $"{Change(GameManager.TractorBatch)} plants every {GameManager.TractorInterval(next):0.##} s",
                UpgradeType.PortablePress => "Hold F anywhere",
                UpgradeType.Hauling => owned==0?"+5 bud and +5 joints":"Double storage with H",
                UpgradeType.HarvestCrate => $"{Change(GameManager.Instance.BudLimit)} bud capacity",
                _ => $"{Change(GameManager.Instance.RollLimit)} joint capacity"
            };
        }

        private void RefreshShop(GameManager game)
        {
            if (_upgradeButtons==null) return;
            if(_side!=0)RefreshDisplay(game);
            _balance.text=$"{game.Data.vibes:N0} vibes";
            for(int i=0;i<Goods.Length;i++)
            {
                bool supply=i==Packet || i==Ticket;
                UpgradeType type=Product(i);
                int max=supply ? 0 : GameManager.MaxLevel(type);
                int owned=i==Ticket ? game.Data.barnTickets : i==Packet ? game.Data.tobacco : game.UpgradeLevel(type);
                bool done=(!supply && owned>=max) || (i==Packet && game.PermaBaco);
                bool locked=(i==16 && game.PortableLocked) || (i==15 && game.BarrowLocked) || (i==12 && game.TruckLocked) || (type==UpgradeType.Rig && game.Data.press==0) || (type==UpgradeType.Traction && game.Data.truck==0);
                int cost=Price(game,i);
                bool available=!done && !locked && game.Data.vibes>=cost;
                _levels[i].text=supply ? $"{owned:N0} left" : $"{owned} / {max}";
                if(!supply && i!=2)_ranks[i].Levels(owned,max);
                if(i==2)
                {
                    bool saw=owned>=GameManager.ForkLimit;
                    _names[i].text=saw?"Chainsaw":"Pitchfork";
                    int rank=saw?owned-GameManager.ForkLimit:owned;
                    _levels[i].text=$"{rank} / 4";
                    _ranks[i].Levels(rank,4);
                    _stockArt[i].ForkPreview(Mathf.Min(max,owned+1));
                }
                if(i==15)_names[i].text=owned==0?"Bucket":"Wheelbarrow";
                _benefits[i].text=i==15 && game.BarrowLocked?"Smoke 1,050,000 plants":i==12 && game.TruckLocked?"Smoke 2,100,000 plants":i==Ticket ? "One round trip   ·   B" :
                    i==Packet ? (game.PermaBaco ? "No packets needed" : $"{game.BoostDuration} s speed boost   ·   T") : Benefit(type,owned,max);
                _upgradeButtonTexts[i].text=done ? (i==Packet?"Included":"Maxed") : locked ? (i==16?(game.Data.press==0?"Needs press":"50% smoked"):i==15?"25% smoked":type==UpgradeType.Truck?"50% smoked":type==UpgradeType.Traction?"Needs truck":"Needs press") : $"{cost:N0} vibes";
                _upgradeButtons[i].interactable=available;
                _upgradeButtons[i].image.color=available ? Ochre : done ? new Color32(166,208,166,255) : new Color32(222,204,174,255);
                _upgradeButtonTexts[i].color=available||done ? Pine : Umber;
            }
            ExplainSupply(game);
        }
    }
}
