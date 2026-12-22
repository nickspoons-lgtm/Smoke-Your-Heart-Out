using System;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public GameData Data { get; private set; }
        public FarmWorld World { get; private set; }
        public FirstPersonFarmer Player { get; private set; }
        public GameHUD HUD { get; private set; }
        public bool Started { get; private set; }
        public bool RaidActive { get; private set; }
        public bool Paused { get; private set; }
        public float AdrenalineSeconds { get; private set; }
        public float DayPhase => (Data.playSeconds % 180f) / 180f;
        public int HarvestCapacity => BudLimit(Data.harvestCrate);
        public int JointCapacity => RollLimit(Data.jointCase);
        public int BudLimit(int rank)=>(CrateSize(rank)+BucketBonus)*CarryFactor;
        public int RollLimit(int rank)=>(CaseSize(rank)+BucketBonus)*CarryFactor;
        public int BucketBonus=>Data.hauling>0?5:0;
        public int CarryFactor => Data.hauling==2 && Data.pushingBarrow?2:1;
        public SmokeTool SelectedSmokeTool => Data.selectedSmokeTool switch
        {
            1 when Data.bong>0=>SmokeTool.Bong,
            2 when Data.rig>0=>SmokeTool.Rig,
            _=>SmokeTool.Joint
        };
        public void CycleSmokeTool(int direction)
        {
            int current=(int)SelectedSmokeTool;
            for(int step=1;step<3;step++)
            {
                var candidate=(SmokeTool)((current+(direction>0?step:-step)+3)%3);
                if(candidate==SmokeTool.Bong && Data.bong<1 || candidate==SmokeTool.Rig && Data.rig<1)continue;
                SelectSmokeTool(candidate);
                return;
            }
        }

        public event Action StateChanged;
        private float _autosave;
        public FarmCoop Coop { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Data = SaveSystem.Load();
            if(!FarmCoop.Enabled)Data.personalSmoked=Data.smoked;
            skyStrength=AuroraStrength(Data.personalSmoked);
            Shader.SetGlobalFloat(Aurora,skyStrength);
            SteamHooks.Initialize();

            World = new GameObject("Endless Green Farm").AddComponent<FarmWorld>();
            World.Build(Data.harvested);
            Player = FirstPersonFarmer.Create(new Vector3(0f, 1.1f, .45f));
            HUD = gameObject.AddComponent<GameHUD>();
            gameObject.AddComponent<DayNightWeather>();
            gameObject.AddComponent<JuiceSystem>();
            SetPaused(true);
            if(FarmCoop.Enabled)Coop=gameObject.AddComponent<FarmCoop>();
        }

        static readonly int Aurora=Shader.PropertyToID("_PersonalAurora");
        float skyStrength;
        public static float AuroraStrength(int smoked)
        {
            if(smoked<=0)return 0;
            // Show the first light early, with most of the colour left for later harvests.
            float fraction=Mathf.Clamp01(smoked/(float)GameData.Goal);
            return .14f+.30f*Mathf.Log(1+smoked)/Mathf.Log(1+GameData.Goal)+.56f*Mathf.Sqrt(fraction);
        }
        void LateUpdate()
        {
            float desired=AuroraStrength(Data.personalSmoked);
            if(Mathf.Abs(desired-skyStrength)<.000001f)return;
            skyStrength=Mathf.MoveTowards(skyStrength,desired,.14f*Time.unscaledDeltaTime);
            Shader.SetGlobalFloat(Aurora,skyStrength);
        }
        void CreditSmoke(int amount)
        {
            Data.personalSmoked+=amount;
            Data.smoked+=amount;
            if(Coop)Coop.Smoked(amount);
        }

        private void Update()
        {
            if (!Started || RaidActive || Paused) return;
            AdvanceRoller(Time.deltaTime);
            Data.playSeconds += Time.deltaTime;
            Data.day = Mathf.FloorToInt(Data.playSeconds / 180f) + 1;
            AdrenalineSeconds = Mathf.Max(0f, AdrenalineSeconds - Time.deltaTime);
            _autosave += Time.deltaTime;
            if (_autosave >= 30f) { _autosave = 0f; SaveNow(); }
        }

        public void StartGame()
        {
            if(Coop && !Coop.Ready)return;
            Started = true;
            HUD.EnterGameplay();
            SetPaused(false);
            HUD.Toast("The whole horizon is yours.");
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        internal const int TobaccoPrice = 18;
        internal const int TicketPrice = 12;
        public bool PermaBaco => Data.tobaccoLevel >= MaxLevel(UpgradeType.Tobacco);
        public bool Boosted => PermaBaco || AdrenalineSeconds > 0;
        public int BoostDuration => 15 << Mathf.Clamp(Data.tobaccoLevel,0,3);
        public void BuyTicket()
        {
            if (!AtCounter || !HUD.LedgerOpen) { HUD.Toast(SupplyHint); return; }
            if (Data.vibes < TicketPrice) { HUD.Toast($"A barn ticket costs {TicketPrice} vibes."); return; }
            Data.vibes -= TicketPrice;
            Data.barnTickets++;
            Notify();
        }

        // Index zero is starter gear (or locked). Keep purchase levels stable across saves.
        internal static int CrateSize(int level) => level switch { 0=>3, 1=>16, 2=>36, 3=>128, 4=>512, 5=>2048, 6=>8192, 7=>32768, _=>98304 };
        internal static int CaseSize(int level) => level==0?3:CrateSize(level) / 2;
        internal static int HarvestBatch(int level) => level switch { 0=>1, 1=>3, 2=>6, 3=>12, 4=>24, 5=>48, 6=>96, 7=>192, _=>384 };
        internal static float HarvestRange(int level) => level >= 8 ? 16 : level == 7 ? 11 : 3.5f + level * .75f;
        internal static float TractorRange(int level) => level >= 6 ? 14 : level == 5 ? 10 : 4 + level;
        internal static int RollBatch(int level) => level switch { 0=>1, 1=>3, 2=>8, 3=>20, 4=>64, 5=>192, 6=>512, 7=>1024, _=>2048 };
        internal static int LungBatch(int level) => level switch { 0=>1, 1=>2, 2=>5, 3=>12, 4=>32, 5=>96, 6=>256, 7=>512, _=>1024 };
        internal static int BongBatch(int level) => level switch { 0=>0, 1=>3, 2=>6, 3=>12, 4=>30, 5=>96, 6=>320, 7=>640, _=>1280 };
        internal static int PressBatch(int level) => level switch { 0=>0, 1=>8, 2=>32, 3=>128, 4=>512, 5=>1024, _=>2048 };
        internal static int DabBatch(int level) => PressBatch(level);
        internal static int TractorBatch(int level) => level switch { 0=>0, 1=>4, 2=>12, 3=>32, 4=>80, 5=>160, _=>320 };
        internal static float TractorInterval(int level) => Mathf.Max(.25f, 1.1f - level * .18f);

        internal int Gather(Vector3 origin, float range, int limit, out Vector3 first, out int gold)
        {
            return GatherFacing(origin, range, limit, out first, out gold, Vector3.zero);
        }

        private int GatherFacing(Vector3 origin, float range, int limit, out Vector3 first, out int gold, Vector3 forward)
        {
            int room = HarvestCapacity - Data.bud - Data.goldenBud;
            if(FarmCoop.Guest)
            {
                first=origin;gold=0;
                if(Coop && room>0)Coop.Request(origin,range,Mathf.Min(room,limit),forward);
                return 0;
            }
            int count = World.HarvestBatch(origin, range, Mathf.Min(room, limit), out first, out gold, forward);
            Data.harvested += count;
            Data.goldenBud += gold;
            Data.bud += count - gold;
            return count;
        }

        public bool HarvestNearest()
        {
            if (Data.bud + Data.goldenBud >= HarvestCapacity) { HUD.Toast("Crate full. Roll, smoke or upgrade storage."); return false; }
            int count = GatherFacing(Player.transform.position, HarvestRange(Data.harvesting), HarvestBatch(Data.harvesting), out var pos, out int gold, Player.transform.forward);
            if (count == 0) { if(FarmCoop.Guest)return Coop && Coop.Waiting; HUD.Toast("Move closer to a plant."); return false; }
            bool saw=Data.harvesting>ForkLimit;
            JuiceSystem.Instance.PlayHarvest(saw);
            JuiceSystem.Instance.Punch(saw?.045f:.13f,saw?2f:7f,Palette.LeafLight);
            HUD.ShowHarvest(pos,count,gold>0);
            if (gold > 0) HUD.PopCenter($"GOLDEN PLANT  +{gold * MillionPlantFieldRenderer.GoldenPlantValue:N0}", Palette.Gold);
            Notify(); return true;
        }

        public const int ForkLimit=4;
        public static int AutoBatch(int level)=>level switch {0=>0,1=>1,2=>2,3=>6,4=>16,5=>48,6=>128,7=>512,_=>2048};
        public static float AutoInterval(int level)=>level switch {1=>6,2=>4,3=>2.5f,4=>1.6f,5=>1.2f,6=>.85f,7=>.55f,_=>.36f};
        public float AutoProgress { get; private set; }
        public int LastAutoBatch { get; private set; }
        // Options 1–3 protect a fraction of the crate. Tool modes follow live upgrades.
        bool HasReserve(int option)=>option switch
        {
            0=>true, 1 or 2 or 3=>Data.autoRoller>=2*option,
            4=>Data.autoRoller>=8 && Data.press>0,
            5=>Data.autoRoller>=8 && Data.bong>0, _=>false
        };
        int ReserveMode=>HasReserve(Data.rollerReserve)?Data.rollerReserve:0;
        public int ReservedBud=>Mathf.Min(HarvestCapacity,ReserveMode switch
        {
            4=>PressBatch(Data.press),5=>BongBatch(Data.bong),
            _=>HarvestCapacity*ReserveMode/4
        });
        public string ReserveLabel=>ReserveMode switch
        {
            0=>"None",4=>"Press",5=>"Bong",_=>$"{ReserveMode*25}%"
        };
        public void CycleReserve()
        {
            if(Data.autoRoller<2)return;
            int next=ReserveMode;
            do { next=(next+1)%6; } while(!HasReserve(next));
            Data.rollerReserve=next;
            HUD.Toast(next==0?"Auto roller can use all bud":$"Keeping {ReservedBud:N0} loose bud   /   {ReserveLabel}");
            Notify();
        }
        // Only loose ordinary bud feeds the press and bong.
        public static int BinSize(int level)=>level switch
        {
            0=>0,1=>12,2=>36,3=>120,4=>512,5=>2048,6=>8192,7=>32768,_=>98304
        };
        public int RollerCapacity=>BinSize(Data.autoRoller);
        public int RollerSupply=>Data.hopper+Data.hopperGold;
        public int TrayLoad=>Data.tray+Data.trayGold;
        public bool AtRoller=>!InsideShop && World.Pickup?.Driving!=true &&
            (Player.transform.position-World.RollerPosition).sqrMagnitude<5.76f;
        public bool RollerRunning=>Data.autoRoller>0 && !Data.rollerOff && RollerSupply>0 && TrayLoad<RollerCapacity;

        // A transfer never takes reserved stock or consumes inventory beyond the destination's free space.
        static int Transfer(ref int normal,ref int rare,ref int target,ref int targetRare,int room,int keep=0)
        {
            if(room<=0)return 0;
            int special=Mathf.Min(rare,room);
            int regular=Mathf.Min(Mathf.Max(0,normal-keep),room-special);
            normal-=regular;rare-=special;
            target+=regular;targetRare+=special;
            return regular+special;
        }
        int FillHopper()=>Transfer(ref Data.bud,ref Data.goldenBud,ref Data.hopper,ref Data.hopperGold,
            RollerCapacity-RollerSupply,ReservedBud);
        int EmptyTray()=>Transfer(ref Data.tray,ref Data.trayGold,ref Data.joints,ref Data.goldenJoints,
            JointCapacity-Data.joints-Data.goldenJoints);
        public void ServiceRoller(bool collect,bool unload=false)
        {
            if(!AtRoller || Data.autoRoller==0)return;
            if(unload && Data.autoRoller>=7 && !Data.rollerOff)
            {
                HUD.Toast("Pause automatic loading with V first.");
                return;
            }
            int moved=collect?EmptyTray():unload?
                Transfer(ref Data.hopper,ref Data.hopperGold,ref Data.bud,ref Data.goldenBud,
                    HarvestCapacity-Data.bud-Data.goldenBud):FillHopper();
            string verb=collect?"Collected":unload?"Returned":"Loaded";
            HUD.Toast(moved>0?$"{verb} {moved:N0} "+(collect?"joints":"bud"):
                collect?(TrayLoad>0?"Joint case full":"Tray empty"):
                unload?(RollerSupply>0?"Crate full":"Hopper empty"):
                RollerSupply>=RollerCapacity?"Hopper full":"No spare bud. Check your reserve.");
            if(moved>0)Notify();
        }
        public void ToggleRoller()
        {
            if(Data.autoRoller==0)return;
            Data.rollerOff=!Data.rollerOff;
            HUD.Toast(Data.rollerOff?"Auto roller off":"Auto roller on");
            Notify();
        }
        void AdvanceRoller(float dt)
        {
            int level=Data.autoRoller;
            if(level==0 || Data.rollerOff)return;
            int moved=level>=7?FillHopper():0;
            if(level>=8)moved+=EmptyTray();
            if(RollerRunning)
            {
                AutoProgress+=dt/AutoInterval(level);
                while(AutoProgress>=1 && RollerRunning)
                {
                    AutoProgress-=1;
                    LastAutoBatch=Transfer(ref Data.hopper,ref Data.hopperGold,ref Data.tray,ref Data.trayGold,
                        Mathf.Min(AutoBatch(level),RollerCapacity-TrayLoad));
                    moved+=LastAutoBatch;
                    if(level>=8)moved+=EmptyTray();
                }
                if(!RollerRunning)AutoProgress=0;
            }
            if(moved>0)Notify();
        }
        void Pack(int limit,out int amount,out int goldenAmount)
        {
            int batch=Mathf.Min(JointCapacity-Data.joints-Data.goldenJoints,limit);
            goldenAmount=Mathf.Min(Data.goldenBud,batch);
            amount=Mathf.Min(Data.bud,batch-goldenAmount);
            Data.goldenBud-=goldenAmount; Data.goldenJoints+=goldenAmount;
            Data.bud-=amount; Data.joints+=amount;
        }
        public bool Roll()
        {
            if (Data.bud + Data.goldenBud < 1) { HUD.Toast("Harvest something first."); return false; }
            int caseLoad = Data.joints + Data.goldenJoints;
            if (caseLoad >= JointCapacity) { HUD.Toast("Joint case full. Smoke some or upgrade storage."); return false; }
            Pack(RollBatch(Data.rolling),out int amount,out int goldenAmount);
            Player.PlayRollAnimation();
            JuiceSystem.Instance.PlayRoll();
            JuiceSystem.Instance.Punch(.05f, 2f, Palette.Cream);
            HUD.PopCenter(goldenAmount > 0 ? $"ROLLED {goldenAmount} GOLDEN + {amount:N0} JOINTS!" : $"ROLLED {amount:N0}!", Palette.Gold); Notify(); return true;
        }

        public bool Smoke()
        {
            if(SelectedSmokeTool==SmokeTool.Rig)return Dab();
            bool usingBong = SelectedSmokeTool == SmokeTool.Bong;
            bool goldenJoint = !usingBong && Data.goldenJoints > 0;
            if (usingBong && Data.bong < 1) { HUD.Toast("Buy a bong first, or press 1 for joints."); return false; }
            if (usingBong && Data.bud < 1) { HUD.Toast("The bong needs fresh harvested bud."); return false; }
            if (!usingBong && Data.joints + Data.goldenJoints < 1) { HUD.Toast("Nothing is rolled. Press 2 to use the bong."); return false; }
            int available = usingBong ? Data.bud : goldenJoint ? MillionPlantFieldRenderer.GoldenPlantValue : Data.joints;
            int limit = usingBong ? BongBatch(Data.bong) : LungBatch(Data.lungs);
            int amount = goldenJoint ? MillionPlantFieldRenderer.GoldenPlantValue : Mathf.Min(available, limit);
            if (Data.smoked + amount >= GameData.Goal) { BeginRaid(usingBong ? "Put the bong down!" : "Step away from that last joint!"); return true; }
            if (usingBong) Data.bud -= amount; else if (goldenJoint) Data.goldenJoints--; else Data.joints -= amount;
            CreditSmoke(amount);
            int earned = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(amount))) * (usingBong ? 3 + Data.bong : 3); Data.vibes += earned;
            int visualPower = Mathf.Clamp(Mathf.CeilToInt(Mathf.Log10(amount + 1f) * 4f), 1, 20);
            Player.PlaySmokeAnimation(usingBong, goldenJoint, visualPower);
            JuiceSystem.Instance.PlaySmoke(usingBong);
            JuiceSystem.Instance.Punch(.2f, 10f + visualPower * .4f, Palette.Sky);
            HUD.PopCenter(goldenJoint ? $"GOLDEN JOINT  ×{amount:N0}!" : $"{amount:N0} GONE  ·  +{earned} VIBES", goldenJoint ? Palette.Gold : Palette.Sky); Notify(); return true;
        }

        public void SelectSmokeTool(SmokeTool tool)
        {
            if (tool == SmokeTool.Bong && Data.bong < 1) { HUD.Toast("Buy a bong at After Hours Lab."); return; }
            if(tool==SmokeTool.Rig && Data.rig<1){HUD.Toast("Buy the rig at After Hours Lab.");return;}
            if (SelectedSmokeTool == tool) return;
            Data.selectedSmokeTool = (int)tool;
            HUD.Toast(tool==SmokeTool.Rig?"Dab rig equipped. Uses concentrate.":tool == SmokeTool.Bong ? "Bong equipped — smokes loose bud." : "Joint equipped — smokes rolled joints.");
            Notify();
        }

        public float PressDistance => Vector3.Distance(Player.transform.position, World.PressTable.transform.position);
        public bool PortableLocked=>Data.press==0;
        public bool CanPressHere=>AtPress || Data.portablePress;
        float portableUntil;
        public float PortablePhase=>portableUntil>Time.time?Mathf.Clamp01(1-(portableUntil-Time.time)/BarnPress.Duration):-1;
        public bool AtPress => AtBarn && PressDistance <= 2.25f;

        public bool Press()
        {
            if (!CanPressHere)
            {
                HUD.Toast(AtBarn ? "Walk to the press table on the right of the barn doors." : "Visit the press at the red barn.");
                return false;
            }
            if (World.PressTable.Busy || PortablePhase>=0) return false;
            if (Data.press < 1) { HUD.Toast("Buy the farm press first."); return false; }
            int cost = Mathf.Min(Data.bud, PressBatch(Data.press));
            if (cost < 1) { HUD.Toast("Harvest fresh bud for the press."); return false; }
            Data.bud -= cost; Data.concentrate += cost;
            if(AtPress)World.PressTable.StartCycle();
            else portableUntil=Time.time+BarnPress.Duration;
            JuiceSystem.Instance.PlayPress();
            JuiceSystem.Instance.Punch(.16f, 8f, Palette.Orange); HUD.PopCenter($"+{cost:N0} PRESSED", Palette.Orange); Notify(); return true;
        }

        public bool Dab()
        {
            if (Data.rig < 1) { HUD.Toast("Buy a rig first."); return false; }
            if (Data.concentrate < 1) { HUD.Toast("Nothing is pressed."); return false; }
            int amount = Mathf.Min(Data.concentrate, DabBatch(Data.rig));
            if (Data.smoked + amount >= GameData.Goal) { BeginRaid("Step away from the rig!"); return true; }
            Data.concentrate -= amount; CreditSmoke(amount); Data.vibes += Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(amount))) * (4 + Data.rig);
            Player.PlayDabAnimation();
            JuiceSystem.Instance.PlayDab();
            JuiceSystem.Instance.Punch(.28f, 18f, Palette.Gold); HUD.PopCenter($"DABBED {amount:N0} PLANTS", Palette.Gold); Notify(); return true;
        }

        public float BarnDistance => Vector3.ProjectOnPlane(Player.transform.position - World.SupplyDoor, Vector3.up).magnitude;
        public bool InsideShop => World.Shop && World.Shop.Contains(Player.transform.position);
        public bool AtBarn => BarnDistance <= 6.5f || InsideShop;
        public int DisplaySide
        {
            get
            {
                if(World.Pickup && World.Pickup.Driving)return 0;
                if(InsideShop)return Mathf.Max(0,World.Shop.DisplayInReach(Player.View));
                var p=Player.transform.position;
                if(AtRoller)return 2;
                if(AtPress)return 3;
                if(World.Barrow && !Data.pushingBarrow && World.Barrow.Near(p))return 8;
                if(World.Shop.AtTruckDesk(p))return 4;
                if(World.Shop.AtTractorDesk(p))return 5;
                if(p.z>-15.45f && p.z<-11.72f && p.x>-22.42f && p.x<-16.64f)
                    return p.x>-19.96f?6:7;
                return 0;
            }
        }
        public bool AtCounter => InsideShop && World.Shop.InReach(Player.View) && World.Pickup?.Driving!=true;
        public const string SupplyHint = "Go inside the red barn and press F at the ledger.";

        public void BuyTobacco()
        {
            if (!AtCounter || !HUD.LedgerOpen) { HUD.Toast(SupplyHint); return; }
            if (PermaBaco) { HUD.Toast("Perma Baco is active."); return; }
            if (Data.vibes < TobaccoPrice) { HUD.Toast($"Rush Tobacco costs {TobaccoPrice} vibes."); return; }
            Data.vibes -= TobaccoPrice; Data.tobacco++; HUD.Toast("Rush Tobacco added. Press T to use."); Notify();
        }

        public bool UseTobacco()
        {
            if (Boosted) return false;
            if (Data.tobacco < 1) { HUD.Toast("Buy Rush Tobacco at Farm Supply."); return false; }
            Data.tobacco--; AdrenalineSeconds = BoostDuration;
            Player.PlaySmokeAnimation(false,false,1,true);
            JuiceSystem.Instance.PlayAdrenaline();
            JuiceSystem.Instance.Punch(.28f, 12f, Palette.Orange); HUD.PopCenter("ADRENALINE!", Palette.Orange); Notify(); return true;
        }

        public int UpgradeLevel(UpgradeType type) => type switch
        {
            UpgradeType.Lungs => Data.lungs, UpgradeType.Rolling => Data.rolling,
            UpgradeType.Harvesting => Data.harvesting, UpgradeType.Bong => Data.bong,
            UpgradeType.Press => Data.press, UpgradeType.Rig => Data.rig,
            UpgradeType.Tractor => Data.tractor, UpgradeType.HarvestCrate => Data.harvestCrate,
            UpgradeType.JointCase => Data.jointCase, UpgradeType.Tobacco => Data.tobaccoLevel, UpgradeType.Truck => Data.truck, UpgradeType.Traction=>Data.traction, UpgradeType.AutoRoller=>Data.autoRoller, UpgradeType.Hauling=>Data.hauling, UpgradeType.PortablePress=>Data.portablePress?1:0, _ => 0
        };

        static readonly int[] UpgradePrices = { 12, 9, 9, 36, 90, 120, 150, 15, 12 };
        public int UpgradeCost(UpgradeType type)=>PriceAt(type,UpgradeLevel(type));
        public static int PriceAt(UpgradeType type,int level)
        {
            if(type==UpgradeType.PortablePress)return 72000;
            if(type==UpgradeType.Hauling)return level==0?9:36000;
            if(type==UpgradeType.AutoRoller) return level switch {0=>60,1=>160,2=>450,3=>1200,4=>3200,5=>8000,6=>18000,_=>42000};
            if(type==UpgradeType.Traction) return level switch {0=>180,1=>650,2=>2400,_=>8500};
            if(type==UpgradeType.Truck) return level switch { 0=>96000, 1=>48000, 2=>90000, _=>160000 };
            if(type==UpgradeType.Tobacco)
                return level switch { 0=>90, 1=>750, 2=>4800, _=>36000 };
            // Original tiers keep their prices. Cap late inflation as larger hits pay less per plant.
            int oldMax=MaxLevel(type)-2;
            float growth=oldMax==4 ? 5f : 3.5f;
            if(level>=oldMax)
            {
                int previous=Mathf.FloorToInt(UpgradePrices[(int)type]*Mathf.Pow(growth,oldMax-1));
                return previous*(level==oldMax ? 2 : 4);
            }
            return Mathf.FloorToInt(UpgradePrices[(int)type] * Mathf.Pow(growth, level));
        }

        public static int MaxLevel(UpgradeType type) =>
            type == UpgradeType.PortablePress ? 1 : type == UpgradeType.Hauling ? 2 : type == UpgradeType.Tobacco || type == UpgradeType.Truck || type == UpgradeType.Traction ? 4 : type <= UpgradeType.Bong || type >= UpgradeType.HarvestCrate ? 8 : 6;

        public void BuyUpgrade(UpgradeType type)
        {
            if (!HUD.CanOrder(this,type)) { HUD.Toast(SupplyHint); return; }
            if(type==UpgradeType.PortablePress && PortableLocked){HUD.Toast("Buy the barn press first.");return;}
            if (type==UpgradeType.Traction && Data.truck==0) { HUD.Toast("Buy the farm truck first."); return; }
            if (type == UpgradeType.Rig && Data.press == 0) { HUD.Toast("The rig requires a press."); return; }
            int max = MaxLevel(type);
            if (UpgradeLevel(type) >= max) return;
            int cost = UpgradeCost(type);
            if (Data.vibes < cost) { HUD.Toast($"Need {cost - Data.vibes} more vibes."); return; }
            Data.vibes -= cost;
            switch (type)
            {
                case UpgradeType.Lungs: Data.lungs++; break; case UpgradeType.Rolling: Data.rolling++; break;
                case UpgradeType.Harvesting: Data.harvesting++; break; case UpgradeType.Bong: Data.bong++; break;
                case UpgradeType.Press: Data.press++; break; case UpgradeType.Rig: Data.rig++; break;
                case UpgradeType.Tractor: Data.tractor++; World.EnsureTractor(); break;
                case UpgradeType.HarvestCrate: Data.harvestCrate++; break;
                case UpgradeType.JointCase: Data.jointCase++; break;
                case UpgradeType.AutoRoller: Data.autoRoller++; break;
                case UpgradeType.Traction: Data.traction++; break;
                case UpgradeType.PortablePress: Data.portablePress=true; break;
                case UpgradeType.Hauling: Data.hauling++; break;
                case UpgradeType.Truck: Data.truck++; break;
                case UpgradeType.Tobacco:
                    Data.tobaccoLevel++;
                    if (PermaBaco) { AdrenalineSeconds=0; JuiceSystem.Instance.PlayAdrenaline(); }
                    break;
            }
            JuiceSystem.Instance.Punch(.14f, 5f, Palette.LeafLight); HUD.Toast($"{type} upgraded!"); Notify();
        }

        public string RaidWarning { get; private set; }

        internal void BeginRaid(string warning)
        {
            if (RaidActive) return;
            if(Coop)Coop.EndRaid();
            RaidWarning = warning;
            RaidActive = true; SetPaused(false); Player.enabled = false;
            SaveNow(); World.StartRaid(); SteamHooks.UnlockAchievement("ACH_ONE_LAST_PUFF");
        }

        public void FinishRaid() { SetPaused(true); HUD.ShowEnding(); }
        public void Notify() { StateChanged?.Invoke(); }

        internal void SaveNow()
        {
            if(FarmCoop.Guest)return;
            if(Coop)Coop.SavePartner();
            if (World != null) Data.harvestedField = World.ExportHarvestState();
            SaveSystem.Save(Data);
        }

        public void NewGame()
        {
            if(Coop){HUD.Toast("Leave co-op to reset a farm.");return;}
            if(!SaveSystem.ResetSolo())
            {
                HUD.Toast("Could not start a new farm. Check save folder permissions and disk space.");
                return;
            }
            Time.timeScale = 1f;
            Shader.SetGlobalFloat(Aurora,0);
            SteamHooks.Shutdown();
            // Destroy is deferred. Keep the retiring manager out of sceneLoaded searches.
            gameObject.SetActive(false);
            Destroy(World.gameObject); Destroy(Player.gameObject); Instance = null; Destroy(gameObject);
            GameBootstrap.ReloadFarm();
        }

        private void OnApplicationQuit() { if (Data != null) SaveNow(); SteamHooks.Shutdown(); }
    }
}
