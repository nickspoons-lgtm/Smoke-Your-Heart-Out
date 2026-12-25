using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD
    {
        static readonly string[] StationNames={"","Field tools","Auto roller","Press","Truck","Tractor","Bong & rig","Bong & rig","Silo","Jetpack"};
        static readonly int[] MainOffer={-1,2,13,4,12,6,3,5,21,22};
        static int SecondOffer(int id)=>id==6?BigBong:id==7?BigRig:id==8?20:id==5?19:id==4?14:id==3?15:-1;
        static int Dealer(int item,GameManager game)=>item switch
        {
            2=>1,13=>2,4 or 15=>3,12 or 14=>4,22=>9,20 or 21 or Pipe or Delivery=>8,6 or 19=>5,3 or BigBong=>6,5 or BigRig=>7,_=>0
        };
        int _side, _selectedOffer;
        FieldIllustration _catalogArt;
        Text _catalogKind;
        GameObject _tag;
        Text _offer,_wallet,_price,_status,_note;
        static readonly int TierRows=10;
        readonly Text[] tierNames=new Text[TierRows],tierDetails=new Text[TierRows],tierCosts=new Text[TierRows];
        readonly Image[] paperRows=new Image[TierRows];
        Button _order,_mainPage,_secondPage,_pipePage,_deliveryPage;
        public bool LedgerOpen=>ShopOpen && _side<=1;
        internal bool SupplyPageOpen(GameManager game)=>LedgerOpen && _side==0 && (game.AtCounter || game.DisplaySide==1);

        internal bool CanOrder(GameManager game,UpgradeType type)
        {
            if(!ShopOpen || tankPage>=0)return false;
            if(_side<=1)
            {
                if(_side==1)return type==UpgradeType.Harvesting && (game.AtCounter || game.DisplaySide==1);
                if(!SupplyPageOpen(game))return false;
                return type switch
                {
                    UpgradeType.Lungs or UpgradeType.Rolling or UpgradeType.HarvestCrate or
                    UpgradeType.JointCase or UpgradeType.Tolerance or UpgradeType.Tobacco or UpgradeType.Reach=>true,
                    UpgradeType.ClipperSpeed=>game.Data.harvesting==0,
                    _=>false
                };
            }
            return (game.DisplaySide==_side || ((_side==6 || _side==7) && (game.DisplaySide==6 || game.DisplaySide==7))) && Dealer(_selectedOffer,game)==_side && type==Product(_selectedOffer);
        }

        void SelectDisplay(int side)
        {
            _side=side; tankPage=-1;
            _selectedOffer=MainOffer[side];
            if(side>1 && !_tag)BuildTag();
            foreach(Transform child in _shopRoot.transform)
                child.gameObject.SetActive((child.gameObject==_tag)==(side>1));
        }

        void BuildTag()
        {
            _tag=CreatePanel("Equipment catalog",_shopRoot.transform,Palette.Cream,new(.521f,.075f),new(.954f,.925f),default,default);
            var t=_tag.transform;
            var grain=new GameObject("Rag paper",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage)).GetComponent<RawImage>();
            grain.transform.SetParent(t,false);
            SetRect(grain.rectTransform,Vector2.zero,Vector2.one,default,default);
            grain.texture=Resources.Load<Texture2D>("Textures/Generated/LedgerPaper");
            grain.color=new Color(1,1,1,.54f);
            grain.raycastTarget=false;
            CreateImage("Cover",t,Pine,new(0,.793f),Vector2.one,default,default);
            CreateImage("Binding",t,Umber,Vector2.zero,new(.012f,1),default,default);
            Text Line(string label,int size,Color ink,float l,float b,float r,float h,TextAnchor align=TextAnchor.MiddleLeft)
            {
                var text=CreateText(label,t,"",size,ink,align,FontStyle.Bold,new(l,b),new(r,h));
                text.resizeTextForBestFit=true;
                text.resizeTextMinSize=13;
                text.resizeTextMaxSize=size;
                return text;
            }
            _catalogArt=FieldIllustration.Add(t,13,new(.021f,.887f),new(.163f,.998f));
            _catalogKind=Line("Department",24,Ochre,.056f,.796f,.926f,.89f);
            _offer=Line("Catalog",39,Palette.Cream,.17f,.889f,.626f,.987f);
            _offer.font=Resources.Load<Font>("Fonts/Rye-Regular");
            _wallet=Line("Funds",27,Ochre,.63f,.89f,.95f,.98f,TextAnchor.MiddleRight);
            _mainPage=CreateButton("Main catalog",t,"Equipment",new(.05f,.811f),new(.48f,.884f),Ochre,Pine,25);
            _secondPage=CreateButton("Accessories",t,"Accessories",new(.503f,.811f),new(.952f,.884f),Ochre,Pine,25);
            _deliveryPage=CreateButton("Delivery",t,"Delivery",new(.746f,.811f),new(.952f,.884f),Ochre,Pine,22);
            _deliveryPage.onClick.AddListener(()=>{if(_side==8)TurnPage(Delivery);else if(_side==5)SelectTank(2);});
            _pipePage=CreateButton("Pipeline",t,"Pipeline",new(.521f,.811f),new(.731f,.884f),Ochre,Pine,23);
            _pipePage.onClick.AddListener(()=>{if(_side==8)TurnPage(Pipe);else if(_side==5 || _side==4)SelectTank(_side-4);});
            _mainPage.onClick.AddListener(()=>TurnPage(_side==7?3:MainOffer[_side]));
            _secondPage.onClick.AddListener(()=>TurnPage(_side==6 || _side==7?5:SecondOffer(_side)));
            _pipePage.onClick.AddListener(()=>{if(_side==6 || _side==7)TurnPage(MainOffer[_side]);});
            _deliveryPage.onClick.AddListener(()=>{if(_side==6 || _side==7)TurnPage(SecondOffer(_side));});
            for(int i=0;i<TierRows;i++)
            {
                float y=.77f-i*.069f;
                paperRows[i]=CreateImage("Price list",t,Color.clear,new(.032f,y-.064f),new(.979f,y),default,default);
                tierNames[i]=Line("Tier",23,Pine,.051f,y-.06f,.293f,y);
                tierDetails[i]=Line("Specifications",22,Umber,.304f,y-.06f,.76f,y);
                tierCosts[i]=Line("Vibes",22,Pine,.766f,y-.06f,.95f,y,TextAnchor.MiddleRight);
            }
            _note=Line("Instructions",23,Umber,.057f,.165f,.946f,.222f);
            _status=Line("Availability",24,Pine,.057f,.105f,.95f,.167f);
            _order=CreateButton("Buy display item",t,"Buy",new(.055f,.023f),new(.649f,.105f),Ochre,Pine,26);
            _price=_order.GetComponentInChildren<Text>();
            _order.onClick.AddListener(()=>{
                if(!_order.interactable)return;
                if(tankPage>=0)OrderTank(GameManager.Instance);else Purchase(_selectedOffer);
            });
            var exit=CreateButton("Leave display",t,"Esc   Back",new(.675f,.023f),new(.951f,.105f),Pine,Palette.Cream,23);
            // The available height can be less than one font line on ultra-wide displays.
            foreach(var caption in t.GetComponentsInChildren<Text>(true))
            {
                if(!caption.transform.parent.GetComponent<Button>())continue;
                caption.resizeTextMaxSize=caption.fontSize;
                caption.resizeTextMinSize=8;
                caption.resizeTextForBestFit=true;
                caption.verticalOverflow=VerticalWrapMode.Truncate;
                caption.horizontalOverflow=HorizontalWrapMode.Wrap;
            }
            exit.onClick.AddListener(()=>SetShop(false));
        }
        void TurnPage(int item)
        {
            if(item<0)return;
            tankPage=-1;
            if(_side==6 || _side==7)_side=item==3 || item==BigBong?6:7;
            _selectedOffer=item;
            RefreshDisplay(GameManager.Instance);
        }
        void RefreshDisplay(GameManager game)
        {
            var d=game.Data;
            int item=_selectedOffer;
            var type=Product(item);
            int level=game.UpgradeLevel(type),max=item==20?3:GameManager.MaxLevel(type);
            var tank=tankPage>=0?d.Tank(tankPage):null;
            if(tank!=null){level=tank.level;max=4;}
            int alt=SecondOffer(_side);
            _offer.text=item==BigBong?"Large bong":item==BigRig?"Large dab rig":item==Delivery?"Direct delivery":item==Pipe?"Pipeline":item==20?"Robots":item==19?"Combine":StationNames[_side];
            _catalogArt.DisplayProduct(Symbols[item]);
            _mainPage.gameObject.SetActive(alt>=0);
            _catalogKind.gameObject.SetActive(alt<0);
            _catalogKind.text=doneLabel(level,max);
            string doneLabel(int current,int cap)=>current>=cap?"All upgrades fitted":
                current==0?"Base model and upgrades":$"Fitted    {current} / {cap}";
            var sheet=(RectTransform)_tag.transform;
            float height=Mathf.Min(.92f,.85f-.054f*(8-max));
            sheet.anchorMin=new(.521f,.5f-height*.5f);
            sheet.anchorMax=new(.954f,.5f+height*.5f);
            float rowH=Mathf.Min(.127f,.55f/max);
            float rowTop=.77f;
            if(max==1)rowTop=.62f;
            _wallet.text=$"{d.vibes:N0} vibes";
            _mainPage.GetComponentInChildren<Text>().text=_side==6?"Bong":_side==7?"Dab rig":_side==8?"Silo":_side==5?"Tractor":_side==4?"Truck & cutter":_side==3?"Barn press":"Equipment   /   Prices";
            bool lab=_side==6 || _side==7;
            _deliveryPage.GetComponentInChildren<Text>().text=lab?"Large":"Delivery";
            _pipePage.GetComponentInChildren<Text>().text=lab?"Standard":"Pipeline";
            _deliveryPage.gameObject.SetActive(_side==8 || lab);
            _deliveryPage.image.color=item==Delivery?Ochre:Palette.Cream;
            _pipePage.gameObject.SetActive(_side==8 || lab);
            _pipePage.image.color=item==Pipe?Ochre:Palette.Cream;
            SetRect((RectTransform)_mainPage.transform,new(.05f,.811f),new(_side>=6 && _side<=8?.24f:.48f,.884f),default,default);
            SetRect((RectTransform)_secondPage.transform,new(_side>=6 && _side<=8?.255f:.503f,.811f),new(_side>=6 && _side<=8?.506f:.952f,.884f),default,default);
            _mainPage.image.color=item==MainOffer[_side]?Ochre:Palette.Cream;
            _secondPage.gameObject.SetActive(alt>=0);
            _secondPage.GetComponentInChildren<Text>().text=_side==6?"Large bong":_side==7?"Large dab rig":_side==8?"Robot fleet":_side==5?"Combine":_side==4?"Tires   /   Traction":"Pocket press";
            _secondPage.image.color=item==alt?Ochre:Palette.Cream;
            SetRect((RectTransform)_pipePage.transform,new(.521f,.811f),new(.731f,.884f),default,default);
            SetRect((RectTransform)_deliveryPage.transform,new(.746f,.811f),new(.952f,.884f),default,default);
            if(_side==4 || _side==5)VehicleTabs();
            if(tank!=null)_offer.text+=" tank";
            if(lab)
            {
                _mainPage.GetComponentInChildren<Text>().text="Bong";
                _secondPage.GetComponentInChildren<Text>().text="Dab rig";
                _mainPage.image.color=_side==6?Ochre:Palette.Cream;
                _secondPage.image.color=_side==7?Ochre:Palette.Cream;
                _pipePage.image.color=item==MainOffer[_side]?Ochre:Palette.Cream;
                _deliveryPage.image.color=item==alt?Ochre:Palette.Cream;
            }
            for(int i=0;i<TierRows;i++)
            {
                int rank=i;
                if(rank>=max)
                {
                    paperRows[i].color=Color.clear;
                    tierNames[i].text=tierDetails[i].text=tierCosts[i].text="";
                    continue;
                }
                float y=rowTop-i*rowH;
                SetRect(paperRows[i].rectTransform,new(.032f,y-rowH*.92f),new(.979f,y),default,default);
                SetRect(tierNames[i].rectTransform,new(.051f,y-rowH*.9f),new(.293f,y),default,default);
                SetRect(tierDetails[i].rectTransform,new(.304f,y-rowH*.9f),new(.76f,y),default,default);
                SetRect(tierCosts[i].rectTransform,new(.766f,y-rowH*.9f),new(.95f,y),default,default);
                if(item==20)
                {
                    paperRows[i].color=i==0?Ochre:new Color32(226,203,163,130);
                    tierNames[i].text=i==0?"Fleet":i==1?"Basket":"Tracks";
                    tierDetails[i].text=i==0?"Robots deployed":i==1?"Bud per robot":"Cruising speed";
                    tierCosts[i].text=i==0?$"{level:N0}":i==1?$"{SiloFleet.Load(d.silo):N0}":$"{SiloFleet.Speed:0.#} m/s";
                    continue;
                }
                paperRows[i].color=rank==level?Ochre:rank<level?new Color32(187,213,175,255):
                    i%2==0?new Color32(226,203,163,130):Color.clear;
                if(tank!=null)
                {
                    tierNames[i].text=$"Tank {rank+1}";
                    tierDetails[i].text=$"{MachineTank.Size(rank+1):N0} bud";
                    tierCosts[i].text=rank<level?"Owned":$"{MachineTank.Cost(rank):N0}";
                    continue;
                }
                tierNames[i].text=item switch
                {
                    Delivery=>"Delivery",
                    Pipe=>rank==0?"Silo pipe":"Inline press",
                    22=>$"Jetpack {rank+1}",21=>$"Bin {rank+1}",
                    19=>new[]{"Combine","Wide reel","Turbo feed","Overdrive"}[rank],
                    12=>rank==0?"Pickup":$"Cutter {rank}",
                    14=>new[]{"All terrain","Deep tread","Mud tires","Field grip"}[rank],
                    13=>rank==6?"Auto load":rank==7?"Auto collect":$"Roller {rank+1}",
                    15=>"Portable",_=>rank==0?"Base model":$"Level {rank+1}"
                };
                tierDetails[i].text=item==BigBong?$"{GameManager.BongBatch(rank+6):N0} bud / {GameManager.BongSeconds(rank+6):0.##} s":
                    item==BigRig?$"{GameManager.DabBatch(rank+5):N0} pressed / {GameManager.RigSeconds(rank+5):0.##} s":
                    item==Delivery?"Silo to backpack":item==Pipe?(rank==0?"Send bud to Cheefas Spot":"Supply bud and dabs"):item==22?FlightStand.Modes[rank]:
                    item==21?$"{SiloFleet.Capacity(rank+1):N0} bud":
                    item==19?$"{GameManager.TractorBatch(7+rank):N0} plants / {TractorController.Cruise(7+rank):0.##} m/s":
                    item==13?$"{GameManager.AutoBatch(rank+1):N0} / {GameManager.AutoInterval(rank+1):0.##}s    {GameManager.BinSize(rank+1):N0} slots":
                    Benefit(type,rank,max);
                tierCosts[i].text=rank<level?"Owned":$"{GameManager.PriceAt(type,rank):N0}";
            }
            _note.text=item switch
            {
                3 or BigBong=>"Press 2 to equip. Press 2 again to switch sizes. Uses loose bud.",
                4=>"Hold E at this table. Upgrades also improve the pocket press.",
                5 or BigRig=>"Press 3 to equip. Press 3 again to switch sizes. Uses pressed dabs.",
                22=>"Space twice to jump. Hold from level 2. Recharge on ground for 1 s.",
                20=>"Each robot adds 7,000 to the next price. Silo upgrades improve all robots.",
                21=>$"Silo storage   {d.Stored:N0} / {SiloFleet.Capacity(d.silo):N0}     E collect"+(d.exchangeBud>0?$"   + {d.exchangeBud:N0} returned":""),
                Delivery=>"Fills free backpack space from anywhere. The shop keeps its next shipment.",
                Pipe=>level==0?"Adds 840 shelf spaces. Ships harvested bud from the silo.":$"{d.siloBud:N0} silo bud ready   /   Up to 42 shipped per second",
                19=>"Works solo or splits the field with a tractor. Tap M to locate.",
                6=>"Tap M to locate it. Returns to the garage when its tank fills.",
                12=>"G to drive. E toggles cutter. X takes bud from the tank.",
                13=>"X loads and Z collects. V pauses the machine.",
                14=>"Improves braking and cornering in clear weather and rain.",
                _=>"Scroll and click or hold 4. E uses the farm press at the bench."
            };
            if(tank!=null)_note.text=$"{tank.bud:N0} / {tank.Capacity:N0} bud    "+(tankPage==0?"X to take bud while driving.":"Auto unload at dock. Waits if silo full.");
            int cost=tank?.Price??game.UpgradeCost(type);
            bool done=item!=20 && level>=max;
            _status.text=done?"Fully upgraded":d.vibes<cost?$"Need {cost-d.vibes:N0} more vibes":
                $"After purchase    {d.vibes-cost:N0} vibes";
            _price.text=done?"Owned":$"Buy   /   {cost:N0} vibes";
            _order.interactable=!done && d.vibes>=cost;
            _price.color=_order.interactable?Pine:Umber;
            var colors=_order.colors;
            colors.disabledColor=Color.white;
            _order.colors=colors;
            _order.image.color=_order.interactable?Ochre:new Color32(210,189,157,255);
        }
    }
}
