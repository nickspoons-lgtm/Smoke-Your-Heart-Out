using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    public sealed partial class GameHUD : MonoBehaviour
    {
        public bool ShopOpen => _shopRoot != null && _shopRoot.activeSelf;
        public bool PauseOpen => _pauseRoot != null && _pauseRoot.activeSelf;

        Text sheriffLine;
        internal void SheriffWarning(string message)
        {
            if(message==null)
            {
                if(sheriffLine)sheriffLine.transform.parent.gameObject.SetActive(false);
                return;
            }
            if(!sheriffLine)
            {
                var panel=CreatePanel("County radio",_hudRoot.transform,Palette.WithAlpha(Palette.Ink,.94f),
                    new(.245f,.685f),new(.755f,.793f),default,default).transform;
                panel.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
                CreateText("Call sign",panel,"COUNTY SHERIFF",21,Palette.Gold,TextAnchor.MiddleCenter,
                    FontStyle.Bold,new(.02f,.58f),new(.98f,.98f));
                sheriffLine=CreateText("Patrol warning",panel,"",28,Palette.Cream,TextAnchor.MiddleCenter,
                    FontStyle.Normal,new(.02f,.05f),new(.98f,.63f));
                sheriffLine.resizeTextForBestFit=true;
                sheriffLine.resizeTextMinSize=15;
                sheriffLine.resizeTextMaxSize=28;
            }
            sheriffLine.text=message;
            sheriffLine.transform.parent.gameObject.SetActive(true);
        }
        private Canvas _canvas;
        Text padTitle;
        bool padLabels;
        readonly System.Collections.Generic.List<(Text label,string keyboard)> backLabels=new();

        void UpdatePadLabels()
        {
            if(padLabels==FarmInput.Pad)return;
            padLabels=FarmInput.Pad;
            padTitle.gameObject.SetActive(padLabels);
            foreach(var item in backLabels)
                if(item.label)item.label.text=padLabels?item.keyboard.Replace("Esc","B"):item.keyboard;
        }
        private FieldChart _chart;
        private Font _font;
        private GameObject _titleRoot, _hudRoot, _shopRoot, _pauseRoot, _endingRoot;
        private Text _phaseText, _objectiveText, _resourcesText, _vibesText, _toastText, _adrenalineText, _endingStats;
        private Text _pressedStock, _rigHint;
        private Text _jointWidget, _bongWidget, _pressWidget, _rigWidget;
        private readonly FieldIllustration[] _icons = new FieldIllustration[4];
        private bool _goldenPaper;
        private Text _rollerStatus, _reserveStatus, _rollerKeys, _rollerSwitch;
        private Text _hopperLabel, _trayLabel, _transferLabel;
        FieldIllustration _rollerArt,_trayMeter;
        GameObject _rollerReadout;
        FieldIllustration _rollerShade,_hopperMeter;
        FieldIllustration benchCycle,benchIcon;
        Image pressKeyBacking;
        GameObject tankGauge;
        Text tankCaption,tankPercent;
        Image tankFill;

        RectTransform driveCard;
        Text rollHint,boostKey,brakeKey,exitKey;
        bool focusPad;
        Text speedLabel, cutterLabel, cutterKey, laneLabel;

        void BuildDriveCard(Transform hud)
        {
            Vector2 origin=new(.022f,.13f);
            driveCard=(RectTransform)CreatePanel("Truck controls",hud,Ochre,origin,origin,default,new(224,230)).transform;
            driveCard.pivot=Vector2.zero;
            driveCard.anchoredPosition=Vector2.zero;
            var face=CreatePanel("Dash",driveCard,Pine,Vector2.zero,Vector2.one,new(3,3),new(-3,-3)).transform;
            Text Line(string title,int top,int height,int left,int right,Color color,int size=22)
            {
                var t=FieldText(face,title,size,color,0,1,0,1);
                t.rectTransform.offsetMin=new(left,-top-height);
                t.rectTransform.offsetMax=new(right,-top);
                t.text=title;
                return t;
            }
            speedLabel=Line("Speed",4,34,15,205,Palette.Cream,26);
            CreateImage("Rule",face,Ochre,Vector2.up,Vector2.up,new(14,-41),new(204,-39));
            Text Key(string key,string action,int top)
            {
                var caption=Line(key,top,30,15,83,Palette.Gold);
                Line(action,top,30,90,207,Palette.Cream);
                return caption;
            }
            boostKey=Key("Shift","Boost",45);
            brakeKey=Key("Space","Brake",75);
            exitKey=Key("G","Exit",105);
            Key("X","Take bud",135);
            cutterKey=Line("E",165,30,15,83,Palette.Gold);
            cutterLabel=Line("Cutter",165,30,90,207,Palette.Cream);
            laneLabel=Line("Lane",195,29,15,205,Palette.Gold,20);
            driveCard.gameObject.SetActive(false);
        }

        void RefreshDriveCard(GameManager game,OrchardTruck truck)
        {
            var d=game.Data;
            bool pad=FarmInput.Pad;
            boostKey.text=pad?"LS":"Shift";
            brakeKey.text=pad?"A":"Space";
            exitKey.text=pad?"B":"G";
            cutterKey.text=pad?"Y":"E";
            speedLabel.text=$"{truck.Kmh} km/h";
            bool cutter=d.truck>=2;
            cutterKey.gameObject.SetActive(cutter);
            cutterLabel.gameObject.SetActive(cutter);
            string note="";
            if(cutter)
            {
                cutterLabel.text=$"Cutter {OrchardTruck.CutWidth(d.truck)} m";
                note=!truck.CutterOn?"Cutter off":d.Tank(0).bud>=d.Tank(0).Capacity?"Tank full":
                    !truck.InRows?"On • Enter field":truck.Cutting?"Cutting":"Cutter on";
            }
            var pos=truck.transform.position;
            if(HarvestGarage.Parked(pos))
                note=d.Tank(0).bud==0?"Empty • Follow arrows":truck.Kmh>1?"Brake to unload":
                    d.Stored>=SiloFleet.Capacity(d.silo)?"Silo full":"Unloading into silo";
            else if(game.World.Garage.Busy && Mathf.Abs(pos.x)<9 && pos.z>=-.5f && pos.z<9)
                note="Lane busy • Wait";
            int y=cutter?195:165;
            laneLabel.text=note;
            laneLabel.rectTransform.anchoredPosition=new(110,-y-14.5f);
            driveCard.sizeDelta=new(224,y+14+(note.Length>0?29:0));
        }

        void BuildTankGauge(Transform hud)
        {
            BuildDriveCard(hud);
            tankGauge=CreatePanel("Truck tank",hud,Ochre,new(.341f,.041f),new(.659f,.15f),default,default);
            var face=CreatePanel("Tank dial",tankGauge.transform,Pine,new(.006f,.031f),new(.994f,.969f),default,default).transform;
            tankCaption=FieldText(face,"Tank contents",28,Palette.Cream,.036f,.405f,.807f,.948f);
            tankPercent=FieldText(face,"Tank percent",30,Palette.Gold,.81f,.405f,.963f,.948f,TextAnchor.MiddleRight);
            var track=CreateImage("Tank track",face,Palette.Ink,new(.037f,.15f),new(.963f,.384f),default,default).transform;
            tankFill=CreateImage("Tank fill",track,Palette.LeafLight,Vector2.zero,Vector2.one,default,default);
            for(int i=1;i<10;i++)
                CreateImage("Graduation",track,Pine,new(i*.1f-.002f,0),new(i*.1f+.002f,1),default,default);
            tankGauge.SetActive(false);
        }

        void RefreshTank(MachineTank tank)
        {
            float fraction=Mathf.Clamp01((float)tank.bud/tank.Capacity);
            bool full=tank.bud>=tank.Capacity;
            tankCaption.text=$"Truck tank    {tank.bud:N0} / {tank.Capacity:N0} bud";
            tankPercent.text=full?"FULL":$"{(long)tank.bud*100/tank.Capacity}%";
            tankFill.rectTransform.anchorMax=new(fraction,1);
            tankFill.color=full?Palette.Gold:Palette.LeafLight;
        }

        private Text _supplyLabel, _driveHint, _moveKeys, _workKeys;
        FieldIllustration beltBacking;
        readonly RectTransform[] slots=new RectTransform[4];
        int beltMask;
        static readonly int[] BeltOrder={0,1,3,2};
        void FitBelt(GameData data)
        {
            int mask=1|(data.BongTier>0?2:0)|(data.portablePress?4:0)|(data.RigTier>0?8:0);
            if(mask==beltMask)return;
            beltMask=mask;
            int count=0;
            foreach(int i in BeltOrder)
            {
                bool owned=(mask&(1<<i))!=0;
                slots[i].gameObject.SetActive(owned);
                if(owned)count++;
            }
            var panel=(RectTransform)_belt.transform;
            float center=count==4?.522f:.5f;
            float halfSlot=count==4?.068f:.0705f;
            panel.anchorMin=new(center-halfSlot*count,0);
            panel.anchorMax=new(center+halfSlot*count,.136f);
            beltBacking.SetSlots(count);
            int index=0;
            foreach(int i in BeltOrder)
            {
                if(!slots[i].gameObject.activeSelf)continue;
                slots[i].anchorMin=new(index/(float)count,0);
                slots[i].anchorMax=new(++index/(float)count-.005f,1);
            }
        }
        private GameObject _belt, _reticle;
        private CanvasGroup sightOpacity;
        FieldIllustration sights;
        int lastCutCount=-1,lastCutStrain=-1;
        internal void ShowCutFocus(int count,int strain=0)
        {
            if(!sights || !_workKeys || (count==lastCutCount && strain==lastCutStrain && focusPad==FarmInput.Pad))return;
            lastCutCount=count;
            lastCutStrain=strain;
            sights.Meter(0,1,count>0);
            focusPad=FarmInput.Pad;
            string cut=(focusPad?"RT":"E")+"  Cut"+(count>1?$" {count}":"");
            _workKeys.text=strain switch {
                1=>$"{cut}   Tangelo    +{MillionPlantFieldRenderer.StrainBonus(strain)} vibes per plant",
                2=>$"{cut}   Red Velvet    +{MillionPlantFieldRenderer.StrainBonus(strain)} vibes per plant",
                3=>$"{cut}   Violet Haze    +{MillionPlantFieldRenderer.StrainBonus(strain)} vibes per plant",
                _=>focusPad?$"{cut}    LB/RB  Tool    LT  Use":$"{cut}     Wheel  Tool     RMB  Use"
            };
        }
        private readonly FieldIllustration[] _cycles = new FieldIllustration[4];
        private readonly FieldIllustration[] _meters = new FieldIllustration[4];
        FieldIllustration sickFace;
        private Image _progressFill, _adrenalineFill, _flash;
        private CanvasGroup _toastGroup;
        private Button[] _upgradeButtons;
        private Text[] _upgradeButtonTexts;
        private float _toastUntil;
        private float _nextReadoutRefresh;
        private int _popSequence;
        private bool _intro = true, _ending;
        private readonly List<FloatingText> _pops = new();

        private sealed class FloatingText
        {
            public RectTransform rect;
            public Text text;
            public Vector3 world;
            public float expires;
            public float born;
        }

        private void Awake()
        {
            _font = Resources.Load<Font>("Fonts/FiraSans-SemiBold") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
            BuildTitle();
            BuildHUD();
            GameManager.Instance.World.MountScroll(this);
            BuildShop();
            BuildPause();
            BuildEnding();
            _titleRoot.SetActive(true);
            _hudRoot.SetActive(false);
            _shopRoot.SetActive(false);
            _pauseRoot.SetActive(false);
            _endingRoot.SetActive(false);
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || game.RaidActive) return;
            UpdatePadLabels();
            if(TickWardrobe())return;
            PositionSpeech();
            if(visiting || TestMenu(game))return;
            if(FarmInput.DownKey(KeyCode.F11))GameBootstrap.NativeDisplay();
            if(game.Coop)RefreshCoop(game);
            if(reading && reading.activeSelf)
            {
                if(FarmInput.DownKey(KeyCode.Escape)){reading.SetActive(false);game.SetPaused(false);}
                return;
            }
            if(MarketOpen)
            {
                if(FarmInput.DownKey(KeyCode.Escape))CloseMarket(game);
                return;
            }
            if(PlayingRoulette){UpdateRoulette(game);return;}
            if (_intro && _slotPanel && _slotPanel.activeSelf && FarmInput.DownKey(KeyCode.Escape))
                _slotPanel.SetActive(false);
            if (_intro && (!_slotPanel || !_slotPanel.activeSelf) && !FarmCoop.Guest && (FarmInput.DownKey(KeyCode.Return) || FarmInput.DownKey(KeyCode.KeypadEnter)))
                StartGameFromUI();

            if (LedgerOpen) SupplyTick(game);
            if (PauseOpen)
            {
                TuneRadio();
                if (FarmInput.DownKey(KeyCode.Escape)) TogglePause();
                return;
            }
            if (!_intro && !_ending && FarmInput.DownKey(KeyCode.Escape))
            {
                if(_chart && _chart.gameObject.activeInHierarchy){_chart.gameObject.SetActive(false);return;}
                if (ShopOpen) SetShop(false);
                else TogglePause();
            }

            if (!_intro && !_ending && _hudRoot.activeSelf)
            {
                bool show=_chart && _chart.gameObject.activeSelf;
                if(FarmInput.DownKey(KeyCode.M))show=!show;
                if(game.Paused)show=false;
                if (show && !_chart) _chart=FieldChart.Create(_hudRoot.transform);
                if (_chart) _chart.gameObject.SetActive(show);
            }
            if(sightOpacity && game.Player)
            {
                var farmer=game.Player;
                float phase=Mathf.Max(farmer.HandPhase(0),Mathf.Max(farmer.HandPhase(1),farmer.HandPhase(3)));
                float raised=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.18f,Mathf.Min(phase,1-phase)));
                sightOpacity.alpha=1-raised;
            }
            if (Time.unscaledTime >= _nextReadoutRefresh)
            {
                _nextReadoutRefresh = Time.unscaledTime + .1f;
                UpdateReadouts(game);
            }
            if(game.NicSick)
            {
                float phase=(GameManager.SickDuration-game.Data.sickSeconds)*5;
                sickFace.rectTransform.localRotation=Quaternion.Euler(0,0,10*Mathf.Sin(phase));
                sickFace.rectTransform.localScale=Vector3.one*(1+.08f*Mathf.Sin(phase*1.8f));
            }
            if(game.Data.autoRoller>0) AnimateRoller(game);
            UpdateFeedback();
        }

        public void EnterGameplay()
        {
            GameManager.Instance.Player.ShowOpening(false);
            _intro = false;
            _nextReadoutRefresh = 0f;
            _titleRoot.SetActive(false);
            _hudRoot.SetActive(true);
            _pauseRoot.SetActive(false);
            _endingRoot.SetActive(false);
        }

        GameObject _slotPanel;
        void BuildSlots(Transform title)
        {
            var slots = CreateButton("Save slots", title, $"Save slots    /    Farm {SaveSystem.Slot} of 5",
                new(.255f,.148f),new(.46f,.24f),Pine,Palette.Cream,27);
            TitleOrnament.Plate(slots,true);
            _slotPanel = CreatePanel("Choose farm",title,Palette.Ink,new(.567f,.258f),new(.958f,.843f),default,default);
            _slotPanel.SetActive(false);
            slots.onClick.AddListener(() =>
            {
                if (_slotPanel.activeSelf) { _slotPanel.SetActive(false); return; }
                if (_slotPanel.transform.childCount == 0)
                {
                    FieldText(_slotPanel.transform,"Heading",32,Palette.Gold,.05f,.834f,.95f,.98f,TextAnchor.MiddleCenter).text="Choose a save slot";
                    for(int i=1;i<=SaveSystem.SlotCount;i++)
                    {
                        int slot=i;
                        float y=.69f-(i-1)*.155f;
                        bool active=slot==SaveSystem.Slot;
                        string summary=SaveSystem.DescribeSlot(slot);
                        var row=CreateButton($"Slot {slot}",_slotPanel.transform,$"Farm {slot}     {summary}",
                            new(.046f,y),new(.954f,y+.13f),active?Palette.Gold:Pine,active?Palette.Ink:Palette.Cream,27);
                        row.interactable=summary!="Unavailable";
                        var caption=row.GetComponentInChildren<Text>();
                        caption.resizeTextForBestFit=true;
                        caption.resizeTextMinSize=17;
                        caption.resizeTextMaxSize=27;
                        row.onClick.AddListener(() =>
                        {
                            _slotPanel.SetActive(false);
                            if(!active)GameManager.Instance.OpenSlot(slot);
                        });
                    }
                }
                _slotPanel.SetActive(true);
            });
        }

        internal void StartGameFromUI()
        {
            var game=GameManager.Instance;
            if(game.Started || (game.Coop && !game.Coop.Ready))return;
            if(game.Data.NeedsOutfit)OpenWardrobe(true);
            else game.StartGame();
        }

        public void SetShop(bool open)
        {
            if (_intro || _ending || GameManager.Instance.RaidActive) return;
            if (open && GameManager.Instance.World.Pickup?.Driving==true) { Toast("Park and exit to shop."); return; }
            int side=open?GameManager.Instance.DisplaySide:0;
            if (open && side==0 && !GameManager.Instance.AtCounter)
            {
                var game=GameManager.Instance;
                Toast(game.World.Pickup && game.World.Pickup.Near(game.Player.transform.position)
                    ? "Visit the tire stand by the barn for truck purchases and upgrades." : GameManager.SupplyHint);
                return;
            }
            _hudRoot.SetActive(!open);
            SelectDisplay(side);
            _shopRoot.SetActive(open);
            _pauseRoot.SetActive(false);
            GameManager.Instance.SetPaused(open);
            if (open)
            {
                _receiptUntil=0;
                InspectSupply(-1);
                RefreshShop(GameManager.Instance);
            }
        }

        public void TogglePause()
        {
            if (_intro || _ending || MarketOpen || PlayingRoulette || ShopOpen || GameManager.Instance.RaidActive) return;
            if (PauseOpen && _resetWarning.activeSelf) { ConfirmReset(false); return; }
            bool open = !PauseOpen;
            if(open)ConfirmReset(false);
            _hudRoot.SetActive(!open);
            _pauseRoot.SetActive(open);
            GameManager.Instance.SetPaused(open);
        }

        private void Resume()
        {
            _pauseRoot.SetActive(false);
            _hudRoot.SetActive(true);
            GameManager.Instance.SetPaused(false);
        }

        private void BuildCanvas()
        {
            GameObject canvasObject = new("Game UI");
            canvasObject.transform.SetParent(transform);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            _flash = CreateImage("Action Flash", canvasObject.transform, Palette.WithAlpha(Palette.Cream, 0f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _flash.raycastTarget = false;
        }

        private void BuildTitle()
        {
            _titleRoot = CreateRoot("Title Screen");
            var title = _titleRoot.transform;
            var game = GameManager.Instance;
            game.Player.ShowOpening(true);
            FieldIllustration.Add(title, -3, Vector2.zero, new Vector2(.72f,1));
            FieldIllustration.Add(title, -1, Vector2.zero, new Vector2(1,.26f));
            Font display = Resources.Load<Font>("Fonts/Rye-Regular") ?? _font;
            var mast = CreateImage("Farm lettering",title,Color.clear,new(.048f,.431f),new(.534f,.922f),default,default);
            mast.raycastTarget = false;
            mast.transform.localRotation = Quaternion.Euler(0,0,2.5f);
            void Headline(string words, int size, Color tint, float bottom, float top)
            {
                var line = FieldText(mast.transform,words,size,tint,0,bottom,1,top,TextAnchor.MiddleCenter);
                line.text=words;
                line.font=display;
                line.horizontalOverflow=HorizontalWrapMode.Wrap;
                line.GetComponent<Outline>().enabled=false;
                var paint=line.gameObject.AddComponent<SignLettering>();
                paint.gilded=words=="YOUR";
                paint.rise=words=="SMOKE"?28:words=="YOUR"?0:-10;
            }
            Headline("SMOKE",220,Palette.Cream,.49f,1.04f);
            Headline("YOUR",82,new Color32(255,200,65,255),.31f,.55f);
            Headline("HEART OUT",142,Palette.Cream,.016f,.34f);
            TitleOrnament.Sprig(mast.transform,false);
            TitleOrnament.Sprig(mast.transform,true);
            var copy = FieldText(title,"Opening Caption",30,Palette.Cream,.062f,.277f,.52f,.415f,TextAnchor.MiddleCenter);
            copy.text = "The cops are investigating your farm,\nsmoke the evidence before they can get to you.";
            var play = CreateButton("Start Button",title,game.Data.playSeconds>0 ? "Continue" : "Start game",new(.046f,.148f),new(.24f,.24f),Palette.Gold,Palette.Ink,33);
            TitleOrnament.Plate(play,false);
            play.onClick.AddListener(StartGameFromUI);
            CoopMenu(title,play);
            padTitle=FieldText(title,"Controller",24,Palette.Cream,.574f,.022f,.96f,.067f,TextAnchor.MiddleRight);
            padTitle.text="Left stick   Cursor     A   Select     B   Back";
            padTitle.gameObject.SetActive(false);
            var quit = CreateButton("Quit",title,"Quit",new(.473f,.148f),new(.568f,.24f),Palette.Ink,Palette.Cream,30);
            TitleOrnament.Plate(quit,true);
            quit.onClick.AddListener(()=>Application.Quit());
            if(!FarmCoop.Enabled)BuildSlots(title);
            var goal = FieldText(title,"Goal",28,Palette.Cream,.74f,.058f,.96f,.116f,TextAnchor.MiddleRight);
            goal.text = $"{Mathf.Max(0,GameData.Goal-game.Data.smoked):N0} plants left to smoke";
        }

        private void BuildHUD()
        {
            _hudRoot = CreateRoot("Gameplay HUD");
            var hud = _hudRoot.transform;
            FieldIllustration.Add(hud, -11, Vector2.zero, new Vector2(1,.23f));
            FieldIllustration.Add(hud, -2, new Vector2(0,.79f), Vector2.one);
            _objectiveText = FieldText(hud, "Goal Value", 52, Palette.Cream, .024f,.916f,.5f,.985f);
            _resourcesText = FieldText(hud, "Resources", 25, Color.white, .025f,.864f,.54f,.91f);
            var track = CreateImage("Goal Track", hud, new Color(0,0,0,.45f), new(.026f,.913f), new(.23f,.919f), default, default);
            _progressFill = CreateImage("Goal Progress", track.transform, Palette.Gold, Vector2.zero, Vector2.one, default, default);
            BuildCoffeeNote(hud);
            _phaseText = FieldText(hud, "Evening sky", 28, Palette.Cream, .68f,.926f,.926f,.982f, TextAnchor.MiddleRight);
            Button pause = CreateButton("Pause Button", hud, "II", new(.942f,.932f), new(.976f,.976f), Palette.Ink, Palette.Cream, 24);
            pause.onClick.AddListener(TogglePause);
            _vibesText = FieldText(hud, "Vibes", 29, Palette.Gold, .65f,.878f,.976f,.929f, TextAnchor.MiddleRight);
            _workKeys=FieldText(hud, "Harvest Keys", 21, Palette.Cream, .024f,.069f,.241f,.113f);
            _workKeys.text = "E  Cut     Wheel  Tool     RMB  Use";
            BuildHarvestDisplay(hud);
            _pressedStock=FieldText(hud,"Pressed dab count",25,Palette.Gold,.024f,.071f,.235f,.114f);
            _rigHint=FieldText(hud,"Rig purchase hint",21,Palette.Cream,.024f,.113f,.29f,.156f);
            _rigHint.text="Buy a rig to smoke your pressed dabs.";
            Button shop = CreateButton("Supply Button", hud, "Farm supply", new(.817f,.031f), new(.977f,.093f), Palette.Gold, Palette.Ink, 26);
            _supplyLabel = shop.GetComponentInChildren<Text>();
            benchIcon=FieldIllustration.Add(shop.transform,21,new(.023f,.06f),new(.237f,.954f));
            benchIcon.name="Bench press";
            benchCycle=FieldIllustration.Add(shop.transform,-7,new(.258f,.07f),new(.936f,.239f));
            benchCycle.name="Bench cycle";
            benchCycle.color=Palette.Orange;
            shop.interactable=false;
            shop.targetGraphic.raycastTarget=false;
            var hintColors=shop.colors;hintColors.disabledColor=Color.white;shop.colors=hintColors;
            var belt = CreateImage("Tool belt", hud, Color.clear, new(.245f,0), new(.808f,.136f), default, default);
            _belt=belt.gameObject;
            belt.raycastTarget = false;
            beltBacking=FieldIllustration.Add(belt.transform,-4,Vector2.zero,Vector2.one);
            FieldIllustration.Add(belt.transform,-8,Vector2.zero,Vector2.one).name="Saddle leather";
            _jointWidget = CreateEquipmentWidget(belt.transform, 0, "1   Joint", Palette.Gold);
            _bongWidget = CreateEquipmentWidget(belt.transform, 1, "2   Bong", Palette.Sky);
            _pressWidget = CreateEquipmentWidget(belt.transform, 2, "4   Pocket", Palette.Orange);
            _rigWidget = CreateEquipmentWidget(belt.transform, 3, "3   Dab rig", Palette.Purple);
            BuildRollerReadout(hud);
            pressKeyBacking=CreateImage("Press controls",hud,Palette.WithAlpha(Palette.Ink,.82f),
                new(.426f,.242f),new(.574f,.325f),default,default);
            pressKeyBacking.raycastTarget=false;
            pressKeyBacking.gameObject.SetActive(false);
            BuildTankGauge(hud);
            _driveHint=FieldText(hud,"Pickup controls",31,Palette.Gold,.168f,.175f,.832f,.233f,TextAnchor.MiddleCenter);
            var promptOutline=_driveHint.GetComponent<Outline>();
            promptOutline.effectColor=Palette.Ink;
            promptOutline.effectDistance=new Vector2(1.9f,-1.9f);
            _moveKeys=FieldText(hud,"Movement",21,Palette.Cream,.81f,.1f,.978f,.14f, TextAnchor.MiddleRight);
            _moveKeys.text = "M  Map    Space  Jump    Shift  Run";

            GameObject adrenaline = CreatePanel("Adrenaline", _hudRoot.transform, Palette.WithAlpha(Palette.Orange, .94f), new Vector2(.38f, .89f), new Vector2(.62f, .94f), Vector2.zero, Vector2.zero);
            _adrenalineText = CreateText("Adrenaline Text", adrenaline.transform, "ADRENALINE  15.0s", 26, Palette.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0, 0), new Vector2(1, 1));
            _adrenalineFill = CreateImage("Boost time", adrenaline.transform, Palette.Cream, new(.03f,.04f), new(.97f,.13f), default, default);
            sickFace=FieldIllustration.Add(adrenaline.transform,20,new(-.19f,-.36f),new(.025f,1.36f));
            adrenaline.SetActive(false);

            GameObject toast = CreatePanel("Stamped Notice", _hudRoot.transform, Palette.WithAlpha(Palette.Cream, .97f), new Vector2(.34f, .82f), new Vector2(.66f, .88f), Vector2.zero, Vector2.zero);
            _toastGroup = toast.AddComponent<CanvasGroup>();
            _toastText = CreateText("Toast Text", toast.transform, "", 18, Palette.Ink, TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.one);
            _toastGroup.alpha = 0f;

            sights=FieldIllustration.Add(hud, 4, new(.47f,.45f), new(.53f,.55f));
            _reticle=sights.gameObject;
            sightOpacity=_reticle.AddComponent<CanvasGroup>();
        }

        private Image _raidFade;
        private Text _radio;

        public void StartRaidShot()
        {
            _hudRoot.SetActive(false);
            _flash.color = Color.clear;
            _raidFade = CreateImage("Raid transition",_canvas.transform,Color.clear,Vector2.zero,Vector2.one,default,default);
            var lower=CreateImage("Cinema bottom",_canvas.transform,Palette.Ink,Vector2.zero,new(1,.096f),default,default);
            CreateImage("Cinema top",_canvas.transform,Palette.Ink,new(0,.904f),Vector2.one,default,default);
            _radio=FieldText(lower.transform,"County radio",31,Palette.Cream,.08f,.12f,.92f,.91f,TextAnchor.MiddleCenter);
            _endingRoot.transform.SetAsLastSibling();
        }

        public void RaidFrame(float fade, float time)
        {
            _raidFade.color = new Color(.035f,.025f,.048f,fade);
            _radio.text = time<1.8f ? "[Sirens approaching]" :
                time<4.85f ? "" : "COUNTY SHERIFF    /    " + GameManager.Instance.RaidWarning;
        }

        private void BuildEnding()
        {
            _endingRoot = CreateRoot("Raid Ending");
            var frame = _endingRoot.transform;
            CreateImage("Case header",frame,Palette.Ink,new(0,.875f),Vector2.one,Vector2.zero,Vector2.zero);
            CreateImage("Case footer",frame,Palette.Ink,Vector2.zero,new(1,.14f),Vector2.zero,Vector2.zero);
            CreateImage("Rule",frame,Palette.Gold,new(0,.137f),new(1,.14f),Vector2.zero,Vector2.zero);
            var title = CreateText("Raid Title",frame,"Busted at sundown",46,Palette.Gold,TextAnchor.MiddleLeft,FontStyle.Normal,new(.04f,.88f),new(.67f,.999f));
            title.font = Resources.Load<Font>("Fonts/Rye-Regular") ?? _font;
            CreateText("Case status",frame,"COUNTY SHERIFF   /   EVIDENCE SEIZED",19,Palette.Cream,TextAnchor.MiddleRight,FontStyle.Normal,new(.60f,.88f),new(.96f,.999f));
            _endingStats = CreateText("Ending Stats",frame,"",23,Palette.Cream,TextAnchor.MiddleLeft,FontStyle.Normal,new(.04f,.01f),new(.73f,.13f));
            Button newFarm = CreateButton("New Farm",frame,"Start a new farm",new(.765f,.029f),new(.96f,.111f),Palette.Gold,Palette.Ink,21);
            if(FarmCoop.Enabled)newFarm.gameObject.SetActive(false);
            newFarm.onClick.AddListener(() => {
                if(GameManager.Instance.Testing)GameManager.Instance.EndTesting();
                else GameManager.Instance.NewGame();
            });
        }

        private void UpdateReadouts(GameManager game)
        {
            if (_phaseText == null) return;
            float trip = game.Player.TripProgress;
            var truck=game.World.Pickup;
            bool driving=truck && truck.Driving;
            _moveKeys.text=driving?"":game.Data.jetpack==0?"M  Map    Space  Jump    Shift  Run":
                game.Player.PackCooldown>0?$"Jetpack   Recharge   {game.Player.PackCooldown:0.0}s":game.Data.jetpack==1?"Space x2   Double jump":$"Hold Space   Boost   {game.Player.Fuel:0.0}s";
            FitBelt(game.Data);
            _belt.SetActive(!driving);
            tankGauge.SetActive(driving);
            if(driving)RefreshTank(game.Data.Tank(0));
            _reticle.SetActive(!driving);
            bool needsRig=game.Data.RigTier==0 && game.Data.concentrate>0;
            _pressedStock.gameObject.SetActive(needsRig);
            _rigHint.gameObject.SetActive(needsRig && !driving);
            if(needsRig)_pressedStock.text=$"Pressed dabs   {game.Data.concentrate:N0}";
            _workKeys.gameObject.SetActive(!driving && !needsRig && !game.AtPress);
            _moveKeys.gameObject.SetActive(!driving);
            driveCard.gameObject.SetActive(driving);
            if(driving)RefreshDriveCard(game,truck);
            _driveHint.text=driving ? "" :
                truck && truck.Near(game.Player.transform.position) ? (game.Data.truck>0?"G    Drive your truck":"Buy at the tire stand by the barn") : game.Coop && game.Coop.NearPartnerTruck(game.Player.transform.position)?"Partner’s truck":"";
            bool atBarn=game.AtBarn;
            bool inShop=!driving && game.InsideShop;
            string shopAction=inShop ? game.World.Shop.DisplayInReach(game.Player.View) switch
            {
                1=>"F   Field tools",
                -1=>"F   Supplies",
                _=>game.AtCounter?"F   Upgrades":"Farm Supply"
            } : "";
            bool truckTicket=driving && (truck.AtHome?game.Player.TruckReturn:game.Data.barnTickets>0);
            _supplyLabel.transform.parent.gameObject.SetActive(driving?truckTicket:inShop || atBarn || game.Data.barnTickets>0);
            var bench=game.World.PressTable;
            bool showBench=!driving && trip<=0 && game.AtPress && (game.Data.press>0 || game.Data.portablePress);
            bool working=showBench && bench.Busy;
            benchIcon.gameObject.SetActive(showBench);
            benchCycle.gameObject.SetActive(working);
            _supplyLabel.rectTransform.anchorMin=new(showBench?.244f:.04f,working?.21f:.05f);
            _supplyLabel.text = driving ? (trip>0 ? $"{(truck.AtHome?"Field":"Home")}    {trip:P0}" :
                truck.AtHome?"Hold B   Return":$"Hold B   Home  ×{game.Data.barnTickets}")
                : trip > 0 ? $"{(atBarn ? "Field" : "Barn")}    {trip:P0}"
                : showBench ? (working ? $"Pressing {bench.CurrentBatch:N0}" :
                    game.Data.bud>0 ? $"{Mathf.Min(game.Data.bud,GameManager.PressBatch(Mathf.Max(1,game.Data.press))):N0} bud ready" : "Needs bud")
                : inShop ? shopAction
                : atBarn ? (game.Player.ReturnReady ? "Hold B   Return" : "Shop inside barn") : $"Hold B   Barn  \u00d7{game.Data.barnTickets}";
            if(inShop)_driveHint.text=game.Player.ReturnReady && trip<=0?"Hold B   Return":"";
            UpdateCoffeeNote(game);
            _phaseText.text = DayNightWeather.Phase;
            var d = game.Data;
            _objectiveText.text = $"{Mathf.Max(0, GameData.Goal - d.smoked):N0} left to smoke";
            _progressFill.rectTransform.anchorMax = new(Mathf.Clamp01(d.smoked / (float)GameData.Goal), 1f);
            _resourcesText.text = (game.Coop?"Team   ":"")+$"{d.harvested:N0} cut     /     {d.smoked:N0} smoked or sold";
            _vibesText.text = $"{d.vibes:N0} {(d.vibes==1?"vibe":"vibes")}     /     T   Boost  \u00d7{d.tobacco}";
            int load=d.bud+d.goldenBud;
            bool full=load>=game.HarvestCapacity;
            int station=game.DisplaySide;
            bool atRoller=game.AtRoller;
            RefreshRoller(game,atRoller);
            if(!driving && atRoller && trip<=0)
            {
                _supplyLabel.transform.parent.gameObject.SetActive(true);
                benchIcon.gameObject.SetActive(false);
                benchCycle.gameObject.SetActive(false);
                _supplyLabel.rectTransform.anchorMin=new(.04f,.05f);
                _supplyLabel.text="F   Auto roller";
                _driveHint.text=game.Player.ReturnReady?"Hold B   Return":"";
            }
            else if(!driving && !inShop && station>0)
            {
                string action=station==8 && (d.silo>0 || d.fleet>0 || d.pipeline>0)?$"   E  Collect   {d.Stored:N0} / {SiloFleet.Capacity(d.silo):N0}"+(d.exchangeBud>0?$"   + {d.exchangeBud:N0} returned":""):
                    station==4 && d.truck>0 && truck.Near(game.Player.transform.position)?"     G   Drive":
                    "";
                _driveHint.text=(station==3?"E    Press\n":"")+"F    "+StationNames[station]+" catalog"+action;
            }
            if(!driving && game.CanClearCarrots)_driveHint.text="F    Remove carrot row";
            if(!driving && BackMarket.Near(game.Player.transform.position))_driveHint.text=BackMarket.Hint(d);
            if(!driving && Farmhouse.NearCards(game.Player.transform.position))_driveHint.text="F    Play blackjack";
            else if(!driving && game.World.Roulette.Near(game.Player.transform.position))_driveHint.text="F    Play roulette";
            if(!driving && FacingScroll(game.Player.View))_driveHint.text="F    Read scroll";
            if(!driving && TestWorkshop.AtMirror(game.Player.transform.position))_driveHint.text="F    Change outfit";
            if(!driving && truck && d.truck>0 && truck.Near(game.Player.transform.position) && d.Tank(0).bud>0)
                _driveHint.text=$"G   Drive     E   Take bud    /    {d.Tank(0).bud:N0} in tank";
            if(!driving && HarvestGarage.Near(game.Player.transform.position))_driveHint.text="Stop on the grate to unload into the silo";
            if(!driving && game.Player.LadderHint!="")_driveHint.text=game.Player.LadderHint;
            if(!driving && game.Testing && _driveHint.text=="")_driveHint.text="F8    Test farm    /    Changes temporary";
            bool pressKeys=!driving && station==3 && _driveHint.text.StartsWith("E    Press");
            if(pressKeyBacking.gameObject.activeSelf!=pressKeys)
            {
                pressKeyBacking.gameObject.SetActive(pressKeys);
                _driveHint.rectTransform.anchorMin=pressKeys?new(.431f,.245f):new(.168f,.175f);
                _driveHint.rectTransform.anchorMax=pressKeys?new(.569f,.322f):new(.832f,.233f);
            }
            rollHint.text=FarmInput.Pad?"X to roll":"R to roll";
            if(FarmInput.Pad)
            {
                _moveKeys.text=_moveKeys.text.Replace("M  Map","View  Map").Replace("Space","A").Replace("Shift","LS");
                _driveHint.text=PadPrompt(_driveHint.text);
                _supplyLabel.text=PadPrompt(_supplyLabel.text);
            }
            RefreshGoldenBud(d.goldenBud,needsRig && !driving);
            _pocket.text = $"Bud   {load:N0} / {game.HarvestCapacity:N0}" + (full?"    FULL":"");
            _crateMeter.Meter(load,game.HarvestCapacity,full);
            _pocket.color = full ? Palette.Gold : Color.white;
            int capacity = game.JointCapacity;
            string caseSize = capacity == GameData.Goal ? $"{GameData.Goal/1000000f:0.#}M" :
                capacity >= 10000 ? $"{capacity/1000f:0.#}k" : capacity.ToString("N0");
            _jointWidget.text = $"{d.joints+d.goldenJoints:N0} / {caseSize}";
            _goldenPaper = d.goldenJoints > 0;
            _headings[0].text = _goldenPaper ? $"Gold x{d.goldenJoints}" : "Joint";
            _headings[1].text=d.BongTier>5?"XL Bong":"Bong";
            _headings[3].text=d.RigTier>4?"XL Rig":"Dab rig";
            int bowl = Mathf.Max(1,GameManager.BongBatch(d.BongTier));
            _bongWidget.text = d.BongTier > 0 ? $"{Mathf.Min(d.bud,bowl)} / {bowl} bud" : "";
            int pressCost = Mathf.Max(1,GameManager.PressBatch(Mathf.Max(1,d.press)));
            _pressWidget.text=$"{Mathf.Min(d.bud,pressCost)} / {pressCost} bud";
            _rigWidget.text = d.RigTier > 0 ? $"{d.concentrate:N0} pressed" : "";
            SetTool(0, game.PortablePhase<0 && game.SelectedSmokeTool == SmokeTool.Joint, true, d.joints+d.goldenJoints, capacity);
            SetTool(1, game.PortablePhase<0 && game.SelectedSmokeTool == SmokeTool.Bong, d.BongTier>0, d.bud, bowl);
            SetTool(2, game.PortablePhase>=0 || game.SelectedSmokeTool==SmokeTool.PocketPress, d.portablePress, d.bud, pressCost);
            SetTool(3, game.PortablePhase<0 && game.SelectedSmokeTool==SmokeTool.Rig, d.RigTier>0, d.concentrate, Mathf.Max(1,GameManager.DabBatch(d.RigTier)));
            GameObject adrenaline = _adrenalineText.transform.parent.gameObject;
            bool rush=game.AdrenalineSeconds>0;
            bool warning=d.tobaccoStreak>=game.Tolerance;
            adrenaline.SetActive(rush || d.tobaccoStreak>0 || game.NicSick);
            sickFace.gameObject.SetActive(game.NicSick);
            if(adrenaline.activeSelf)
            {
                float remaining=game.NicSick?d.sickSeconds:rush?game.AdrenalineSeconds:d.tobaccoBreak;
                float duration=game.NicSick?GameManager.SickDuration:rush?game.BoostDuration:GameManager.BreakDuration;
                _adrenalineText.text=game.NicSick?$"NIC SICK    Slow for {remaining:0.0}s":
                    rush?$"ADRENALINE   {d.tobaccoStreak}/{game.Tolerance}    {remaining:0.0}s":
                    warning?$"Rest {Mathf.CeilToInt(remaining)}s or get nic sick":$"Streak   {d.tobaccoStreak}/{game.Tolerance}    Resets in {Mathf.CeilToInt(remaining)}s";
                adrenaline.GetComponent<Image>().color=game.NicSick?new Color32(173,210,69,255):warning?new Color32(255,154,67,255):Palette.Orange;
                _adrenalineFill.rectTransform.anchorMax=new(.03f+.94f*Mathf.Clamp01(remaining/duration),.13f);
            }

        }

        static string PadPrompt(string prompt)=>prompt.Replace("Hold B","Hold RS").Replace("W / S","LS")
            .Replace("Space","A").Replace("F   ","Y   ").Replace("E  ","RT  ").Replace("G   ","B   ");

        private void UpdateFeedback()
        {
            float now = Time.unscaledTime;
            _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, _toastUntil > now ? 1f : 0f, Time.unscaledDeltaTime * 5f);
            for (int i = _pops.Count - 1; i >= 0; i--)
            {
                FloatingText pop = _pops[i];
                if (now >= pop.expires)
                {
                    Destroy(pop.rect.gameObject); _pops.RemoveAt(i); continue;
                }
                Vector3 screen = Camera.main != null ? Camera.main.WorldToScreenPoint(pop.world + Vector3.up * ((now - pop.born) * .6f)) : Vector3.zero;
                pop.rect.gameObject.SetActive(screen.z > 0f && !ShopOpen && !PauseOpen);
                pop.rect.position = screen;
                float life = Mathf.Clamp01((now - pop.born) / (pop.expires - pop.born));
                float popScale = 1f + Mathf.Sin(life * Mathf.PI) * .2f;
                pop.rect.localScale = Vector3.one * popScale;
                Color color = pop.text.color; color.a = Mathf.Clamp01((pop.expires - now) * 2.5f); pop.text.color = color;
            }
            if (JuiceSystem.Instance != null)
            {
                Color flash = JuiceSystem.Instance.FlashColor; flash.a = JuiceSystem.Instance.FlashAlpha; _flash.color = flash;
            }
        }

        // Sample after the hand and press updates so their poses and the belt agree.
        private void LateUpdate()
        {
            if(GameManager.Instance && GameManager.Instance.RaidActive)PositionSpeech();
            var game = GameManager.Instance;
            if (!game || !_hudRoot || !_hudRoot.activeInHierarchy || !game.Player || !game.World) return;
            UpdatePickups(Time.time);
            var player = game.Player;
            var press = game.World.PressTable;
            if(benchIcon.gameObject.activeInHierarchy && press)
            {
                benchIcon.AnimateTool(press.CyclePhase,false,false);
                benchCycle.Cycle(press.CyclePhase);
            }
            for (int i = 0; i < _icons.Length; i++)
            {
                if(i==2 && !game.Data.portablePress)continue;
                float phase = i==2 ? game.PortablePhase : player.HandPhase(i);
                _cycles[i].Cycle(phase);
                _icons[i].AnimateTool(phase, i == 0 && (_goldenPaper || player.DrawingGold), i == 0 && player.Rolling);
            }
        }

        public void Toast(string text)
        {
            if (ShopOpen)
            {
                _receipt.text = text;
                return;
            }
            _toastText.text = text;
            _toastUntil = Time.unscaledTime + 2.2f;
        }

        public void PopWorld(Vector3 world, string text, Color color)
        {
            Text label = CreateText("Floating Reward", _canvas.transform, text, 26, color, TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.zero);
            RectTransform rect = label.rectTransform; rect.sizeDelta = new Vector2(540, 66);
            label.resizeTextForBestFit=true; label.resizeTextMinSize=18; label.resizeTextMaxSize=26;
            _pops.Add(new FloatingText { rect = rect, text = label, world = world, born = Time.unscaledTime, expires = Time.unscaledTime + 1.05f });
        }

        public void PopCenter(string text, Color color)
        {
            float lane = (_popSequence++ % 5 - 2) * .38f;
            Vector3 point = GameManager.Instance.Player.transform.position + Vector3.up * (2.05f + (_popSequence % 3) * .18f) + GameManager.Instance.Player.transform.forward * 2.2f + GameManager.Instance.Player.transform.right * lane;
            PopWorld(point, text, color);
        }

        public void ShowEnding()
        {
            if (_radio) _radio.text="";
            _ending = true; _intro = false;
            if(MarketOpen)marketBook.SetActive(false);
            _shopRoot.SetActive(false); _pauseRoot.SetActive(false); _hudRoot.SetActive(false); _titleRoot.SetActive(false); _endingRoot.SetActive(true);
            GameManager game = GameManager.Instance;
            if(game.Testing)
            {
                var button=_endingRoot.GetComponentInChildren<Button>();
                button.GetComponentInChildren<Text>().text="End preview";
            }
            _endingStats.text = $"Cleared {game.Data.smoked:N0} / {GameData.Goal:N0}  \u00b7  {game.Data.playSeconds / 60f:0.0} min";
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        private GameObject CreateRoot(string label)
        {
            GameObject root = new(label, typeof(RectTransform)); root.transform.SetParent(_canvas.transform, false);
            SetRect(root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CanvasGroup group = root.AddComponent<CanvasGroup>(); group.alpha = 1f;
            root.AddComponent<UIScreenReveal>().Configure(label);
            return root;
        }

        private GameObject CreatePanel(string label, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            Image image = CreateImage(label, parent, color, anchorMin, anchorMax, offsetMin, offsetMax);
            image.sprite = ProceduralArt.TicketSprite; image.type = Image.Type.Sliced;
            Shadow shadow = image.gameObject.AddComponent<Shadow>(); shadow.effectColor = Palette.WithAlpha(Palette.Ink, .38f); shadow.effectDistance = new Vector2(3, -5);
            Outline border = image.gameObject.AddComponent<Outline>(); border.effectColor = Palette.WithAlpha(Palette.Ink, .14f); border.effectDistance = new Vector2(1f, -1f); border.useGraphicAlpha = true;
            return image.gameObject;
        }

        private Image CreateImage(string label, Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>(); image.color = color;
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);
            return image;
        }

        private Text CreateText(string label, Transform parent, string value, int size, Color color, TextAnchor anchor, FontStyle style, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new(label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)); go.transform.SetParent(parent, false);
            Text text = go.GetComponent<Text>(); text.font = _font; text.text = value; text.fontSize = size; text.fontStyle = _font != null && _font.name.Contains("FiraSans") ? FontStyle.Normal : style; text.color = color; text.alignment = anchor; text.supportRichText = false; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            if(value=="Esc" || value?.StartsWith("Esc ")==true)
            {
                backLabels.Add((text,value));
                if(padLabels)text.text=value.Replace("Esc","B");
            }
            if (color.grayscale > .38f)
            {
                Outline outline = go.AddComponent<Outline>(); outline.effectColor = Palette.WithAlpha(Palette.Ink, .62f); outline.effectDistance = new Vector2(1.15f, -1.15f);
            }
            SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            return text;
        }

        private Button CreateButton(string label, Transform parent, string value, Vector2 anchorMin, Vector2 anchorMax, Color background, Color foreground, int size)
        {
            GameObject go = CreatePanel(label, parent, background, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Shadow shadow = go.GetComponent<Shadow>(); if (shadow != null) shadow.effectDistance = new Vector2(0, -4);
            Button button = go.AddComponent<Button>(); button.targetGraphic = go.GetComponent<Image>();
            go.AddComponent<UIButtonMotion>();
            ColorBlock colors = button.colors; colors.normalColor = Palette.WhiteModulator; colors.highlightedColor = Color.Lerp(Palette.WhiteModulator, Palette.LeafLight, .18f); colors.pressedColor = Color.Lerp(Palette.WhiteModulator, Palette.Ink, .25f); colors.disabledColor = Palette.WithAlpha(Palette.Disabled, .65f); colors.colorMultiplier = 1f; colors.fadeDuration = .12f; button.colors = colors;
            CreateText("Label", go.transform, value, size, foreground, TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(.04f, .05f), new Vector2(.96f, .95f));
            return button;
        }

        private Text _pocket;
        private readonly Text[] _headings = new Text[4];
        private readonly FieldIllustration[] _keys = new FieldIllustration[4];
        private readonly CanvasGroup[] _iconGroups = new CanvasGroup[4];
        private readonly FieldIllustration[] _selection = new FieldIllustration[4];
        private readonly Text[] _keyLabels = new Text[4], _amounts = new Text[4];

        private Text FieldText(Transform parent, string name, int size, Color tint, float l, float b, float r, float t, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = CreateText(name, parent, "", size, tint, align, FontStyle.Bold, new(l,b), new(r,t));
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return text;
        }

        private void SetTool(int slot, bool selected, bool unlocked, int stock, int capacity)
        {
            Color quiet = new Color32(217,190,163,255);
            _iconGroups[slot].alpha = unlocked ? 1f : .62f;
            _keys[slot].color = selected ? Palette.Gold : unlocked ? Palette.Cream : quiet;
            _keyLabels[slot].color = Palette.Ink;
            _headings[slot].color = selected ? Palette.Gold : unlocked ? Palette.Cream : quiet;
            _amounts[slot].color = unlocked ? Palette.Cream : quiet;
            _selection[slot].enabled = selected;
            _meters[slot].enabled = unlocked;
            if (unlocked) _meters[slot].Meter(stock,capacity,selected);
        }

        private Text CreateEquipmentWidget(Transform parent, int slot, string label, Color accent)
        {
            float x = slot * .25f;
            var panel = CreateImage(label, parent, Color.clear, new(x,0), new(x+.245f,1), default, default);
            panel.raycastTarget = false;
            var root = panel.rectTransform;
            slots[slot]=root;
            if(slot==0)
            {
                var tab=FieldIllustration.Add(root,-9,new(.164f,.942f),new(.825f,1.249f));
                tab.name="Rolling tab";
                tab.color=Pine;
                tab.raycastTarget=false;
                rollHint=FieldText(tab.transform,"Roll hint",23,Palette.Cream,.065f,.085f,.935f,.975f,TextAnchor.MiddleCenter);
                rollHint.text="R to roll";
            }
            _cycles[slot] = FieldIllustration.Add(root,-7,new(.122f,.813f),new(.894f,.954f));
            _cycles[slot].name = "Action timing";
            _cycles[slot].color = accent;
            _selection[slot] = FieldIllustration.Add(root,-5,new(.026f,.048f),new(.979f,.81f));
            _selection[slot].name = "Equipped brass plate";
            _icons[slot] = FieldIllustration.Add(root,slot,new(.066f,.106f),new(.36f,.778f));
            _iconGroups[slot] = _icons[slot].gameObject.AddComponent<CanvasGroup>();
            _keys[slot] = FieldIllustration.Add(root,-9,new(.365f,.438f),new(.518f,.792f));
            _keys[slot].name="Enamel key";
            var key = FieldText(_keys[slot].transform,"Key",24,Palette.Ink,0,0,1,1,TextAnchor.MiddleCenter);
            _keyLabels[slot]=key;
            key.text = label.Substring(0,1);
            _headings[slot] = FieldText(root,"Tool",26,Palette.Ink,.54f,.457f,.992f,.80f);
            _headings[slot].text = label.Substring(1).Trim();
            _meters[slot]=FieldIllustration.Add(root,-6,new(.377f,.129f),new(.927f,.202f));
            _meters[slot].color = accent;
            _meters[slot].name = "Next batch";
            _amounts[slot]=FieldText(root,"Inventory",23,Palette.Ink,.38f,.209f,.957f,.48f);
            return _amounts[slot];
        }

        private Slider CreateSlider(string label, Transform parent, Vector2 anchorMin, Vector2 anchorMax, float value)
        {
            GameObject root = new(label, typeof(RectTransform), typeof(Slider)); root.transform.SetParent(parent, false); SetRect(root.GetComponent<RectTransform>(), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image back = CreateImage("Background", root.transform, new Color32(37,23,29,255), new Vector2(0, .32f), new Vector2(1, .68f), Vector2.zero, Vector2.zero); back.sprite = ProceduralArt.RoundedSprite; back.type = Image.Type.Sliced;
            Image fill = CreateImage("Fill", back.transform, Palette.Gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); fill.sprite = ProceduralArt.RoundedSprite; fill.type = Image.Type.Sliced;
            Image handle = CreateImage("Handle", root.transform, Palette.Cream, new Vector2(.5f, .10f), new Vector2(.5f, .9f), new Vector2(-14, 0), new Vector2(14, 0)); handle.sprite = ProceduralArt.RoundedSprite; handle.type = Image.Type.Sliced;
            CreateImage("Indicator",handle.transform,Palette.BarnDark,new(.42f,.17f),new(.58f,.83f),default,default).raycastTarget=false;
            Slider slider = root.GetComponent<Slider>(); slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle; slider.minValue = 0f; slider.maxValue = 1f; slider.value = value;
            return slider;
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }

        private static void EnsureEventSystem()
        {
            var events=FindFirstObjectByType<EventSystem>();
            if(!events)events=new GameObject("Event System").AddComponent<EventSystem>();
            var module=events.GetComponent<StandaloneInputModule>();
            if(!module)module=events.gameObject.AddComponent<StandaloneInputModule>();
            var pointer=events.GetComponent<FarmPointer>();
            module.inputOverride=pointer?pointer:events.gameObject.AddComponent<FarmPointer>();
        }

        private static string Clock(float phase)
        {
            float h = (6 + phase * 24) % 24;
            return $"{Mathf.FloorToInt(h):00}:{Mathf.FloorToInt((h % 1) * 60):00}";
        }

    }
}
