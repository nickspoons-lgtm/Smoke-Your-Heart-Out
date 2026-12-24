using System;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public GameData Data { get; private set; }
        public FarmWorld World { get; private set; }
        public FirstPersonFarmer Player { get; private set; }
        public GameHUD HUD { get; private set; }
        public bool Started { get; private set; }
        public bool RaidActive { get; private set; }
        public bool Paused { get; private set; }
        public float AdrenalineSeconds { get=>Data.rushSeconds; private set=>Data.rushSeconds=value; }
        public const float SickDuration=18, BreakDuration=30;
        public bool NicSick=>Data.sickSeconds>0;
        public float WalkingRate=>NicSick?.55f:Boosted?1.65f:1f;
        public float WorkRate=>NicSick?.7f:Boosted?1.5f:1f;
        void TickTobacco(float dt)
        {
            if(NicSick)Data.sickSeconds=Mathf.Max(0,Data.sickSeconds-dt);
            else if(Data.tobaccoStreak>0 || AdrenalineSeconds>0)
            {
                // Only time beyond the end of the active boost counts as rest.
                float boosted=Mathf.Min(AdrenalineSeconds,dt);
                AdrenalineSeconds-=boosted;
                Data.tobaccoBreak=Mathf.Max(0,Data.tobaccoBreak-(dt-boosted));
                if(Data.tobaccoBreak<=0)Data.tobaccoStreak=0;
            }
        }
        public int HarvestCapacity => BudLimit(Data.harvestCrate);
        public int JointCapacity => RollLimit(Data.jointCase);
        public int BudLimit(int rank)=>CrateSize(rank);
        public int RollLimit(int rank)=>CaseSize(rank);
        public SmokeTool SelectedSmokeTool => Data.selectedSmokeTool switch
        {
            1 when Data.BongTier>0=>SmokeTool.Bong,
            2 when Data.RigTier>0=>SmokeTool.Rig,
            3 when Data.portablePress=>SmokeTool.PocketPress,
            _=>SmokeTool.Joint
        };
        public void CycleSmokeTool(int direction)
        {
            int current=(int)SelectedSmokeTool;
            for(int step=1;step<4;step++)
            {
                var candidate=(SmokeTool)((current+(direction>0?step:-step)+4)%4);
                if(candidate==SmokeTool.Bong && Data.BongTier<1 || candidate==SmokeTool.Rig && Data.RigTier<1 || candidate==SmokeTool.PocketPress && !Data.portablePress)continue;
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
            if(!FarmCoop.Enabled && Data.marketSold==0)Data.personalSmoked=Data.smoked;
            skyStrength=AuroraStrength(Data.personalSmoked);
            Shader.SetGlobalFloat(Aurora,skyStrength);
            SteamHooks.Initialize();

            World = new GameObject("Endless Green Farm").AddComponent<FarmWorld>();
            World.Build(Data.harvested);
            Player = FirstPersonFarmer.Create(new Vector3(MillionPlantFieldRenderer.SpacingX*.5f, 1.1f, .14f));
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
            if(Started && !RaidActive && !Paused && !HUD.PlayingRoulette)CheckCoffeeVisit();
            if(Started)TickPatrol(Time.deltaTime);
            float desired=AuroraStrength(Data.personalSmoked);
            if(Mathf.Abs(desired-skyStrength)<.000001f)return;
            skyStrength=Mathf.MoveTowards(skyStrength,desired,.14f*Time.unscaledDeltaTime);
            Shader.SetGlobalFloat(Aurora,skyStrength);
        }
        readonly RaidSequence.HourlyPatrol patrol=new();
        int FarmHour=>DayNightWeather.StartHour+EveningMinute/60;
        internal void PreviewPatrol()
        {
            if(!Testing)return;
            patrol.Begin(this,DayNightWeather.StartHour+1);
        }
        void TickPatrol(float dt)
        {
            if(RaidActive){patrol.End(this);return;}
            if(Paused || HUD.PlayingRoulette || HUD.Visiting || dt<=0)
            {
                patrol.Quiet();
                return;
            }
            if(Data.lastPatrolHour==0)Data.lastPatrolHour=FarmHour;
            if(!Testing && !patrol.Active && Data.lastPatrolHour<FarmHour)
                patrol.Begin(this,Mathf.Max(DayNightWeather.StartHour,Data.lastPatrolHour)+1);
            patrol.Advance(this,dt);
        }
        // The last joint in the scene is a prop. Settle the gameplay transaction
        // before the raid takes its snapshot, including purchases at the shop.
        internal void CreditSale(int jars)
        {
            if(jars<=0 || RaidActive || Data.smoked>=GameData.Goal)return;
            Data.marketSold+=jars;
            CreditProgress(jars,"Step away from the farm!");
        }

        internal void CreditProgress(int amount,string warning,bool fromPartner=false)
        {
            if(RaidActive || amount<=0)return;
            int credit=Mathf.Min(amount,GameData.Goal-Data.smoked);
            Data.smoked+=credit;
            if(Coop && !fromPartner)Coop.Smoked(credit);
            // Guests send their profile and wait for the host's reliable raid message.
            if(Data.smoked==GameData.Goal && !FarmCoop.Guest)BeginRaid(warning);
        }

        bool SettleSmoke(int amount,int earned,string warning)
        {
            Data.personalSmoked+=Mathf.Min(amount,GameData.Goal-Data.smoked);
            Data.vibes=(int)Math.Min(int.MaxValue,(long)Data.vibes+earned);
            CreditProgress(amount,warning);
            return Data.smoked==GameData.Goal;
        }

        private void Update()
        {
            SteamHooks.Tick();
            if (!Started || RaidActive || Paused) return;
            if(portableRemaining>0)portableRemaining=Mathf.Max(0,portableRemaining-Time.deltaTime*WorkRate);
            AdvanceRoller(Time.deltaTime);
            Data.playSeconds += Time.deltaTime;
            TickTobacco(Time.deltaTime);
            _autosave += Time.deltaTime;
            if (_autosave >= 30f) { _autosave = 0f; SaveNow(); }
        }

        public void StartGame()
        {
            if(Coop && !Coop.Ready)return;
            Player.Wear(Data.outfit);
            Data.SplitGlass();
            Data.RestorePipeline();
            if(Data.pipeline>0)World.GetComponent<BackMarket>().UpdatePipe(Data,0);
            if(Data.tractor>0 || Data.combine>0)World.EnsureTractor();
            if(Data.tobaccoLevel>3)
            {
                Data.tobaccoLevel=3;
                Data.tolerance=MaxLevel(UpgradeType.Tolerance);
            }
            BeginCoffeeVisit();
            // Old saves and joining guests start at the current farm hour.
            if(Data.lastPatrolHour==0 || FarmCoop.Guest)Data.lastPatrolHour=FarmHour;
            Started = true;
            TrackStorage(false);
            HUD.EnterGameplay();
            SetPaused(false);
            if(Data.smoked>=GameData.Goal)
            {
                Data.smoked=GameData.Goal;
                RaidActive=true;
                if(!Testing)SteamHooks.CompleteFarm();
                Player.enabled=false;
                FinishRaid();
                return;
            }
            HUD.Toast("The whole horizon is yours.");
        }

        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        internal const int TobaccoPrice = 180;
        internal const int TicketPrice = 120;
        public static int StreakLimit(int level)=>level switch {0=>3,1=>4,2=>6,_=>9};
        public int Tolerance=>StreakLimit(Data.tolerance);
        public bool Boosted => !NicSick && AdrenalineSeconds>0;
        public static int BoostSeconds(int level)=>level switch {<=0=>45,1=>60,2=>90,_=>120};
        public int BoostDuration => BoostSeconds(Data.tobaccoLevel);
        public void BuyTicket()
        {
            if (!HUD.SupplyPageOpen(this)) { HUD.Toast(SupplyHint); return; }
            if (Data.vibes < TicketPrice) { HUD.Toast($"A barn ticket costs {TicketPrice} vibes."); return; }
            Data.vibes -= TicketPrice;
            Data.barnTickets++;
            Notify();
        }

        // Index zero is starter gear (or locked). Keep purchase levels stable across saves.
        internal static int CrateSize(int level) => level switch { 0=>3, 1=>16, 2=>36, 3=>128, 4=>512, 5=>2048, 6=>10500, 7=>70000, _=>GameData.Goal/10 };
        internal static int CaseSize(int level) => level==0?3:CrateSize(level) / 2;
        // Reach extends the leading edge. Only a tool upgrade can change
        // the width or plant budget of a swing.
        public static int SweepLimit(int tier)=>tier switch
        {
            1=>3,2=>5,3=>7,4=>9,5=>12,6=>16,7=>22,8=>28,_=>1
        };
        public static int SweepDegrees(int tier)=>tier switch
        {
            1=>30,2=>34,3=>38,4=>42,5=>48,6=>54,7=>60,8=>66,_=>0
        };
        public static float ReachBonus(int level)=>level switch {0=>0,1=>.5f,2=>1,3=>1.5f,4=>2,_=>2.5f};
        public float HandReach=>HarvestRange(Data.harvesting)+ReachBonus(Data.reach);
        internal static float SweepRadius(int level)=>5f+Mathf.Max(0,level-ForkLimit)*.5f;
        internal static float HarvestRange(int level)=>SweepRadius(level)+1f;
        internal static float TractorRange(int level)=>level<=6?3+.75f*level:8+(level-7);
        internal static int RollBatch(int level) => level switch {0=>1,1=>2,2=>4,3=>8,4=>16,5=>36,6=>84,7=>210,8=>420,9=>840,_=>1680};
        internal static int LungBatch(int level) => level switch {0=>1,1=>2,2=>4,3=>8,4=>16,5=>32,6=>64,7=>140,8=>280,9=>630,_=>1680};
        internal static int BongBatch(int level) => level switch {0=>0,1=>3,2=>6,3=>12,4=>20,5=>36,6=>72,7=>140,8=>280,9=>525,_=>2100};
        internal static int PressBatch(int level) => level switch {0=>0,1=>8,2=>16,3=>32,4=>72,5=>168,6=>420,7=>1050,_=>4200};
        internal static int DabBatch(int level) => PressBatch(level);

        // Timings are shared by input, hand animations and the equipment catalogs.
        internal static float RollSeconds(int level)=>Mathf.Max(.12f,1.25f*Mathf.Pow(.79f,level));
        internal static float JointSeconds(int level)=>Mathf.Lerp(1.4f,1.28f,level/10f);
        internal static float BongSeconds(int level)=>Mathf.Lerp(1.08f,1f,(level-1)/9f);
        internal static float RigSeconds(int level)=>Mathf.Lerp(1.1f,1.01f,(level-1)/7f);
        // Faster tools get a smaller handling bonus per rank.
        public static float CutInterval(int tool,int speed)
        {
            float multiplier=.85f+.012f*Mathf.Clamp(tool,0,8);
            return HarvestSeconds(tool)*Mathf.Pow(multiplier,Mathf.Clamp(speed,0,5));
        }
        internal static float HarvestSeconds(int level)=>Mathf.Max(.12f,.76f*Mathf.Pow(.79f,level));
        internal static int TractorBatch(int level) => level switch { 0=>0, 1=>20, 2=>28, 3=>38, 4=>50, 5=>64, 6=>80, 7=>100, 8=>125, 9=>155, _=>190 };
        internal static float TractorInterval(int level) => level>6 ? .20f-.025f*(level-6) : Mathf.Max(.20f, .68f - level * .08f);

        internal int Gather(Vector3 origin, float range, int limit, out Vector3 first, out int gold)
        {
            return GatherFacing(origin, range, limit, out first, out gold, Vector3.zero);
        }

        internal int GatherMachine(Vector3 position,int level,int sector,out Vector3 first,out int gold)
            => GatherTank(level>6?2:1,position,TractorRange(level),TractorBatch(level),out first,out gold,sector);

        internal int GatherTank(int id,Vector3 origin,float range,int limit,out Vector3 first,out int gold,int sector=0)
        {
            first=origin;gold=0;
            var tank=Data.Tank(id);
            int amount=Mathf.Min(limit,tank.Capacity-tank.bud);
            if(amount<=0)return 0;
            if(FarmCoop.Guest)
            {
                if(Coop)Coop.Request(origin,range,amount,Vector3.zero,robot:-2-id,sector:sector);
                return 0;
            }
            int n=World.HarvestBatch(origin,range,amount,out first,out gold,Vector3.zero,0,sector);
            if(n>0)
            {
                CreditStrain(World.HarvestBonus);
                Data.harvested+=n;
                Data.goldenBud+=gold;
                tank.bud+=n-gold;
                tank.lot.Add(World.CutLot);
            }
            return n;
        }

        private int GatherFacing(Vector3 origin, float range, int limit, out Vector3 first, out int gold, Vector3 forward,int sector=0)
        {
            int room = HarvestCapacity - Data.bud - Data.goldenBud;
            if(FarmCoop.Guest)
            {
                first=origin;gold=0;
                if(Coop && room>0)Coop.Request(origin,range,Mathf.Min(room,limit),forward,tool:forward==Vector3.zero?0:Data.harvesting,sector:sector);
                return 0;
            }
            int count = World.HarvestBatch(origin, range, Mathf.Min(room, limit), out first, out gold, forward,forward==Vector3.zero?0:Data.harvesting,sector);
            CreditStrain(World.HarvestBonus);
            Data.harvested += count;
            Data.goldenBud += gold;
            Data.bagLot.Add(World.CutLot);
            Data.bud += count - gold;
            return count;
        }

        internal void CreditStrain(int bonus)
        {
            if(bonus>0)Data.vibes=(int)Math.Min(int.MaxValue,(long)Data.vibes+bonus);
        }

        public bool HarvestNearest()
        {
            if (Data.bud + Data.goldenBud >= HarvestCapacity) { HUD.Toast("Crate full. Roll, smoke or upgrade storage."); return false; }
            int count = GatherFacing(Player.View.position, HandReach, SweepLimit(Data.harvesting), out var pos, out int gold, Player.View.forward);
            if (count == 0) return FarmCoop.Guest && Coop && Coop.Waiting;
            bool saw=Data.harvesting>ForkLimit;
            JuiceSystem.Instance.PlayHarvest(saw);
            JuiceSystem.Instance.Punch(saw?.045f:.13f,saw?2f:7f,Palette.LeafLight);
            HUD.ShowHarvest(pos,count,gold>0);
            if (gold > 0) HUD.PopCenter($"GOLDEN PLANT  ·  ROLL FOR {gold * MillionPlantFieldRenderer.GoldenVibes:N0} VIBES", Palette.Gold);
            Notify(); return true;
        }

        public const int ForkLimit=4;
        public static int AutoBatch(int level)=>level switch {0=>0,1=>1,2=>2,3=>6,4=>12,5=>24,6=>60,7=>168,_=>420};
        public static float AutoInterval(int level)=>level switch {1=>6,2=>4,3=>2.5f,4=>1.6f,5=>1.2f,6=>.85f,7=>.55f,_=>.36f};
        public float AutoProgress { get; private set; }
        public int LastAutoBatch { get; private set; }
        // Options 1–3 protect a fraction of the crate. Tool modes follow live upgrades.
        bool HasReserve(int option)=>option switch
        {
            0=>true, 1 or 2 or 3=>Data.autoRoller>=2*option,
            4=>Data.autoRoller>=8 && Data.press>0,
            5=>Data.autoRoller>=8 && Data.BongTier>0, _=>false
        };
        int ReserveMode=>HasReserve(Data.rollerReserve)?Data.rollerReserve:0;
        public int ReservedBud=>Mathf.Min(HarvestCapacity,ReserveMode switch
        {
            4=>PressBatch(Data.press),5=>BongBatch(Data.BongTier),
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
            HUD.Toast(next==0?"Roller can load all your bud":$"Roller leaves {ReservedBud:N0} bud in your backpack ({ReserveLabel})");
            Notify();
        }
        // Only loose ordinary bud feeds the press and bong.
        public static int BinSize(int level)=>level switch
        {
            0=>0,1=>12,2=>36,3=>120,4=>512,5=>2048,6=>10500,7=>70000,_=>GameData.Goal/10
        };
        public int RollerCapacity=>BinSize(Data.autoRoller);
        public int RollerSupply=>Data.hopper+Data.hopperGold;
        public int TrayLoad=>Data.tray+Data.trayGold;
        public bool AtRoller=>!InsideShop && World.Pickup?.Driving!=true &&
            (Player.transform.position-World.RollerPosition).sqrMagnitude<5.76f;
        public bool RollerRunning=>Data.autoRoller>0 && !Data.rollerOff && RollerSupply>0 && TrayLoad<RollerCapacity;

        // A transfer never takes reserved stock or consumes inventory beyond the destination's free space.
        internal static int Transfer(ref int normal,ref int rare,ref int target,ref int targetRare,int room,int keep=0)
        {
            if(room<=0)return 0;
            int special=Mathf.Min(rare,room);
            int regular=Mathf.Min(Mathf.Max(0,normal-keep),room-special);
            normal-=regular;rare-=special;
            target+=regular;targetRare+=special;
            return regular+special;
        }
        internal static int MoveStock(ref StrainLot source,ref StrainLot destination,
            ref int normal,ref int rare,ref int target,ref int targetRare,int room,int keep=0)
        {
            int before=normal;
            int moved=Transfer(ref normal,ref rare,ref target,ref targetRare,room,keep);
            destination.Add(source.Take(before-normal));
            return moved;
        }
        int FillHopper()=>MoveStock(ref Data.bagLot,ref Data.hopperLot,ref Data.bud,ref Data.goldenBud,ref Data.hopper,ref Data.hopperGold,
            RollerCapacity-RollerSupply,ReservedBud);
        int EmptyTray()=>MoveStock(ref Data.trayLot,ref Data.jointLot,ref Data.tray,ref Data.trayGold,ref Data.joints,ref Data.goldenJoints,
            JointCapacity-Data.joints-Data.goldenJoints);
        public void ServiceRoller(bool collect)
        {
            if(!AtRoller || Data.autoRoller==0)return;
            int moved=collect?EmptyTray():FillHopper();
            string verb=collect?"Collected":"Loaded";
            HUD.Toast(moved>0?$"{verb} {moved:N0} "+(collect?"joints":"bud"):
                collect?(TrayLoad>0?"Joint case full":"Tray empty"):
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
                    LastAutoBatch=MoveStock(ref Data.hopperLot,ref Data.trayLot,ref Data.hopper,ref Data.hopperGold,ref Data.tray,ref Data.trayGold,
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
            var rolled=Data.bagLot.Take(amount);
            Data.jointLot.Add(rolled);
            Player.ProductTint(rolled.Best);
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
            HUD.PopCenter(goldenAmount > 0 ? $"ROLLED {goldenAmount} GOLDEN" + (amount > 0 ? $" + {amount:N0} REGULAR" : "") : $"ROLLED {amount:N0}!", Palette.Gold); Notify(); return true;
        }

        public bool Smoke()
        {
            if(RaidActive || Data.smoked>=GameData.Goal)return false;
            if(SelectedSmokeTool==SmokeTool.PocketPress)return Press(true);
            if(SelectedSmokeTool==SmokeTool.Rig)return Dab();
            bool usingBong = SelectedSmokeTool == SmokeTool.Bong;
            bool goldenJoint = !usingBong && Data.goldenJoints > 0;
            if (usingBong && Data.bud < 1)
            {
                HUD.Toast(Data.joints + Data.goldenJoints > 0 ? "No loose bud. Press 1 for joints." :
                    Data.goldenBud > 0 ? "Hold R to roll golden bud." : "Hold E near plants to harvest bud.");
                return false;
            }
            if (!usingBong && Data.joints + Data.goldenJoints < 1)
            {
                HUD.Toast(Data.BongTier > 0 && Data.bud > 0 ? "Hold R to roll or press 2 for the bong." :
                    Data.bud + Data.goldenBud > 0 ? "Hold R to roll a joint." :
                    TrayLoad > 0 ? "Press Z at the roller to collect joints." :
                    Data.RigTier > 0 && Data.concentrate > 0 ? "Press 3 to use concentrate." :
                    "Hold E near plants to harvest, then R to roll.");
                return false;
            }
            int available = usingBong ? Data.bud : Data.joints;
            int limit = usingBong ? BongBatch(Data.BongTier) : LungBatch(Data.lungs);
            int amount = goldenJoint ? 1 : Mathf.Min(available, limit);
            // A golden joint is indivisible and still pays its full reward.
            if(!goldenJoint)amount=Mathf.Min(amount,GameData.Goal-Data.smoked);
            var lot=goldenJoint?default:usingBong?Data.bagLot.Take(amount):Data.jointLot.Take(amount);
            Player.ProductTint(lot.Best);
            if (usingBong) Data.bud -= amount; else if (goldenJoint) Data.goldenJoints--; else Data.joints -= amount;
            int earned=goldenJoint ? MillionPlantFieldRenderer.GoldenVibes : amount;
            if(SettleSmoke(amount,earned,usingBong ? "Put the bong down!" : "Step away from that last joint!"))return true;
            int visualPower = Mathf.Clamp(Mathf.CeilToInt(Mathf.Log10(amount + 1f) * 4f), 1, 20);
            Player.PlaySmokeAnimation(usingBong, goldenJoint, visualPower);
            JuiceSystem.Instance.PlaySmoke(usingBong);
            JuiceSystem.Instance.Punch(.2f, 10f + visualPower * .4f, Palette.Sky);
            string used = goldenJoint ? "GOLDEN JOINT" : usingBong ? $"{amount:N0} BUD" :
                amount == 1 ? "1 JOINT" : $"{amount:N0} JOINTS";
            if(goldenJoint)HUD.GoldBurst(amount,earned);
            else HUD.PopCenter($"{used}  ·  +{earned:N0} {(earned==1?"VIBE":"VIBES")}", goldenJoint ? Palette.Gold : Palette.Sky);
            Notify(); return true;
        }

        public void SelectSmokeTool(SmokeTool tool)
        {
            if (tool == SmokeTool.Bong && Data.BongTier < 1) { HUD.Toast("Buy a bong at After Hours Lab."); return; }
            if(tool==SmokeTool.Rig && Data.RigTier<1){HUD.Toast("Buy the rig at After Hours Lab.");return;}
            if(tool==SmokeTool.PocketPress && !Data.portablePress)return;
            if (SelectedSmokeTool == tool)
            {
                if(tool==SmokeTool.Bong && Data.bong>0 && Data.largeBong>0)
                    Data.smallBongSelected=!Data.smallBongSelected;
                else if(tool==SmokeTool.Rig && Data.rig>0 && Data.largeRig>0)
                    Data.smallRigSelected=!Data.smallRigSelected;
                else return;
                HUD.Toast(tool==SmokeTool.Bong?(Data.BongTier>5?"Large bong":"Bong"):(Data.RigTier>4?"Large dab rig":"Dab rig"));
                Notify();return;
            }
            Data.selectedSmokeTool = (int)tool;
            HUD.Toast(tool==SmokeTool.PocketPress?"Pocket press equipped. Click to press bud.":tool==SmokeTool.Rig?"Dab rig equipped. Uses concentrate.":tool == SmokeTool.Bong ? "Bong equipped — smokes loose bud." : "Joint equipped — smokes rolled joints.");
            Notify();
        }

        public float PressDistance => Vector3.Distance(Player.transform.position, World.PressTable.transform.position);
        public bool CanPressHere=>AtPress || Data.portablePress;
        float portableRemaining;
        public float PortablePhase=>portableRemaining>0?Mathf.Clamp01(1-portableRemaining/BarnPress.Duration):-1;
        public bool AtPress => AtBarn && PressDistance <= 2.25f;

        public bool Press(bool pocket=false)
        {
            if (!CanPressHere || (pocket && !Data.portablePress))
            {
                HUD.Toast(AtBarn ? "Walk to the press table on the right of the barn doors." : "Visit the press at the red barn.");
                return false;
            }
            if (World.PressTable.Busy || PortablePhase>=0) return false;
            if (Data.press < 1 && !Data.portablePress) { HUD.Toast("Buy the farm press first."); return false; }
            int cost = Mathf.Min(Data.bud, PressBatch(Mathf.Max(1,Data.press)));
            if (cost < 1) { HUD.Toast("Harvest fresh bud for the press."); return false; }
            var pressed=Data.bagLot.Take(cost);
            Data.dabLot.Add(pressed);
            Player.ProductTint(pressed.Best);
            Data.bud -= cost; Data.concentrate += cost;
            if(AtPress && !pocket)World.PressTable.StartCycle(cost);
            else portableRemaining=BarnPress.Duration;
            JuiceSystem.Instance.PlayPress();
            JuiceSystem.Instance.Punch(.16f, 8f, Palette.Orange); HUD.PopCenter($"+{cost:N0} PRESSED", Palette.Orange); Notify(); return true;
        }

        public bool Dab()
        {
            if(RaidActive || Data.smoked>=GameData.Goal)return false;
            if (Data.RigTier < 1) { HUD.Toast("Buy a rig to smoke your pressed dabs."); return false; }
            if (Data.concentrate < 1) { HUD.Toast("Nothing is pressed."); return false; }
            int amount = Mathf.Min(Data.concentrate, DabBatch(Data.RigTier));
            amount=Mathf.Min(amount,GameData.Goal-Data.smoked);
            Player.ProductTint(Data.dabLot.Take(amount).Best);
            Data.concentrate-=amount;
            int earned=amount*3;
            if(SettleSmoke(amount,earned,"Step away from the rig!"))return true;
            Player.PlayDabAnimation();
            JuiceSystem.Instance.PlayDab();
            JuiceSystem.Instance.Punch(.28f, 18f, Palette.Gold); HUD.PopCenter($"{amount:N0} CONCENTRATE  ·  +{earned:N0} VIBES", Palette.Gold); Notify(); return true;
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
                if(FlightStand.Near(p))return 9;
                if(SiloFleet.Near(p))return 8;
                if(AtRoller)return 2;
                if(AtPress)return 3;
                if(World.Shop.AtTruckDesk(p))return 4;
                if(World.Shop.AtTractorDesk(p))return 5;
                if(Mathf.Abs(p.x+20.5f)<=4.85f && p.z>=-16.5f && p.z<=-11.55f && p.y<3)
                    return p.x>-20.5f?6:7;
                return 0;
            }
        }
        public bool AtCounter => InsideShop && World.Pickup?.Driving!=true &&
            (World.Shop.InReach(Player.View) || World.Shop.DisplayInReach(Player.View)==-1);
        public const string SupplyHint = "Press F at the barn counter or the Supplies shelves.";

        public void BuyTobacco()
        {
            if (!HUD.SupplyPageOpen(this)) { HUD.Toast(SupplyHint); return; }
            if (Data.vibes < TobaccoPrice) { HUD.Toast($"Rush Tobacco costs {TobaccoPrice} vibes."); return; }
            Data.vibes -= TobaccoPrice; Data.tobacco++; HUD.Toast("Rush Tobacco added. Press T to use."); Notify();
        }

        public bool UseTobacco()
        {
            if (NicSick) return false;
            if (Data.tobacco < 1) { HUD.Toast("Buy Rush Tobacco at Farm Supply."); return false; }
            Data.tobacco--;
            if(++Data.tobaccoStreak>Tolerance)
            {
                AdrenalineSeconds=0;
                Data.sickSeconds=SickDuration;
                Data.tobaccoStreak=0;Data.tobaccoBreak=0;
                Player.PlaySmokeAnimation(false,false,1,true);
                HUD.Toast($"{Tolerance+1} tobacco packets in a row. Movement and actions slowed.");
                HUD.PopCenter("NIC SICK",Palette.LeafLight);
                Notify();return true;
            }
            Data.tobaccoBreak=BreakDuration;
            AdrenalineSeconds = BoostDuration;
            Player.PlaySmokeAnimation(false,false,1,true);
            JuiceSystem.Instance.PlayAdrenaline();
            JuiceSystem.Instance.Punch(.28f, 12f, Palette.Orange); HUD.PopCenter("ADRENALINE!", Palette.Orange); Notify(); return true;
        }

        public int UpgradeLevel(UpgradeType type) => type switch
        {
            UpgradeType.LargeBong=>Data.largeBong, UpgradeType.LargeRig=>Data.largeRig,
            UpgradeType.Delivery=>Data.directDelivery?1:0, UpgradeType.Pipeline=>Data.pipeline, UpgradeType.ClipperSpeed => Data.clipperSpeed, UpgradeType.Reach => Data.reach, UpgradeType.Lungs => Data.lungs, UpgradeType.Rolling => Data.rolling,
            UpgradeType.Harvesting => Data.harvesting, UpgradeType.Bong => Data.bong,
            UpgradeType.Press => Data.press, UpgradeType.Rig => Data.rig,
            UpgradeType.Jetpack=>Data.jetpack, UpgradeType.Fleet => Data.fleet, UpgradeType.Silo => Data.silo, UpgradeType.Combine => Data.combine, UpgradeType.Tractor => Data.tractor, UpgradeType.HarvestCrate => Data.harvestCrate,
            UpgradeType.JointCase => Data.jointCase, UpgradeType.Tolerance=>Data.tolerance, UpgradeType.Tobacco => Data.tobaccoLevel, UpgradeType.Truck => Data.truck, UpgradeType.Traction=>Data.traction, UpgradeType.AutoRoller=>Data.autoRoller, UpgradeType.PortablePress=>Data.portablePress?1:0, _ => 0
        };

        // One entry per purchasable rank. Rank zero buys the device or first upgrade.
        static readonly System.Collections.Generic.Dictionary<UpgradeType,int[]> Prices = new()
        {
            [UpgradeType.Lungs] = new[] { 8, 32, 72, 480, 1_800, 4_800, 9_600, 18_000, 36_000, 84_000 },
            [UpgradeType.Rolling] = new[] { 6, 24, 54, 360, 1_400, 3_600, 7_200, 15_000, 30_000, 68_000 },
            [UpgradeType.Harvesting] = new[] { 500, 3_600, 7_800, 75_000, 88_000, 120_000, 145_000, 670_000 },
            [UpgradeType.Bong] = new[] { 4_200, 8_500, 10_000, 16_000, 22_000 },
            [UpgradeType.LargeBong] = new[] { 32_000, 48_000, 72_000, 110_000, 270_000 },
            [UpgradeType.Press] = new[] { 18_000, 22_000, 25_000, 36_000, 48_000, 65_000, 100_000, 215_000 },
            [UpgradeType.Rig] = new[] { 24_000, 30_000, 34_000, 48_000 },
            [UpgradeType.LargeRig] = new[] { 63_000, 84_000, 125_000, 265_000 },
            [UpgradeType.Tractor] = new[] { 210_000, 28_000, 36_000, 75_000, 115_000, 190_000 },
            [UpgradeType.HarvestCrate] = new[] { 12, 90, 280, 2_700, 7_500, 18_000, 42_000, 180_000 },
            [UpgradeType.JointCase] = new[] { 18, 105, 320, 3_000, 6_500, 15_000, 36_000, 150_000 },
            [UpgradeType.ClipperSpeed] = new[] { 20, 100, 350, 3_600, 24_000 },
            [UpgradeType.Tolerance] = new[] { 6_000, 24_000, 56_000 },
            [UpgradeType.Tobacco] = new[] { 3_600, 16_000, 39_000 },
            [UpgradeType.Truck] = new[] { 145_000, 160_000, 170_000, 295_000, 425_000, 625_000, 900_000 },
            [UpgradeType.AutoRoller] = new[] { 1_200, 5_400, 7_800, 18_000, 32_000, 54_000, 88_000, 235_000 },
            [UpgradeType.Traction] = new[] { 8_500, 14_500, 21_000, 85_000 },
            [UpgradeType.PortablePress] = new[] { 115_000 },
            [UpgradeType.Reach] = new[] { 36, 650, 3_500, 65_000, 520_000 },
            [UpgradeType.Combine] = new[] { 290_000, 115_000, 150_000, 345_000 },
            [UpgradeType.Fleet] = new[] { 29_000 },
            [UpgradeType.Silo] = new[] { 8_500, 14_000, 18_000, 33_000, 52_000, 145_000 },
            [UpgradeType.Delivery] = new[] { 95_000 },
            [UpgradeType.Pipeline] = new[] { 120_000, 180_000 },
            [UpgradeType.Jetpack] = new[] { 18_000, 24_000, 28_000, 48_000, 140_000 },
        };
        public int UpgradeCost(UpgradeType type)=>PriceAt(type,UpgradeLevel(type));
        public static int PriceAt(UpgradeType type,int level)
        {
            var prices=Prices[type];
            if(type==UpgradeType.Fleet)
                return (int)System.Math.Min(int.MaxValue,prices[0]+7_000L*System.Math.Max(level,0));
            return prices[Mathf.Clamp(level,0,prices.Length-1)];
        }
        public static int MaxLevel(UpgradeType type)=>Prices[type].Length;

        // Forks and saws have independent upgrade rows. Older saves owned every preceding fork.
        public int ToolLevel(int rank)=>rank<ForkLimit?Mathf.Min(ForkLimit,Data.harvesting)-Data.skippedForks:Mathf.Max(ForkLimit,Data.harvesting);
        public void BuyUpgrade(UpgradeType type,int toolRank=-1)
        {
            if (!HUD.CanOrder(this,type)) { HUD.Toast(SupplyHint); return; }
            if(type==UpgradeType.Harvesting)
            {
                if(toolRank<0)toolRank=Data.harvesting;
                if(toolRank>=MaxLevel(type) || ToolLevel(toolRank)!=toolRank)return;
            }
            int max = MaxLevel(type);
            if (type!=UpgradeType.Fleet && type!=UpgradeType.Harvesting && UpgradeLevel(type) >= max) return;
            int cost = type==UpgradeType.Harvesting?PriceAt(type,toolRank):UpgradeCost(type);
            if (Data.vibes < cost) { HUD.Toast($"Need {cost - Data.vibes} more vibes."); return; }
            Data.vibes -= cost;
            switch (type)
            {
                case UpgradeType.LargeBong: Data.largeBong++;Data.smallBongSelected=false;break;
                case UpgradeType.LargeRig: Data.largeRig++;Data.smallRigSelected=false;break;
                case UpgradeType.Lungs: Data.lungs++; break; case UpgradeType.Rolling: Data.rolling++; break;
                case UpgradeType.Harvesting:
                    if(toolRank<ForkLimit && Data.harvesting>ForkLimit)Data.skippedForks--;
                    else
                    {
                        if(toolRank==ForkLimit)Data.skippedForks=ForkLimit-Data.harvesting;
                        Data.harvesting=toolRank+1;
                    }
                    break; case UpgradeType.Bong: Data.bong++; break;
                case UpgradeType.Press: Data.press++; break; case UpgradeType.Rig: Data.rig++; break;
                case UpgradeType.Jetpack: Data.jetpack++;break;
                case UpgradeType.Pipeline:
                    Data.pipeline++;
                    World.GetComponent<BackMarket>().UpdatePipe(Data,0);
                    break;
                case UpgradeType.Delivery: Data.directDelivery=true;break;
                case UpgradeType.Silo: Data.silo++; break;
                case UpgradeType.Fleet: Data.fleet++; Data.EnsureCargo(); break;
                case UpgradeType.Combine: Data.combine++; World.EnsureTractor(); break;
                case UpgradeType.Tractor: Data.tractor++; World.EnsureTractor(); break;
                case UpgradeType.Reach: Data.reach++; break;
                case UpgradeType.HarvestCrate: Data.harvestCrate++; break;
                case UpgradeType.JointCase: Data.jointCase++; break;
                case UpgradeType.AutoRoller: Data.autoRoller++; break;
                case UpgradeType.Traction: Data.traction++; break;
                case UpgradeType.PortablePress: Data.portablePress=true; break;
                case UpgradeType.Truck: Data.truck++; break;
                case UpgradeType.ClipperSpeed: Data.clipperSpeed++;break;
                case UpgradeType.Tolerance: Data.tolerance++;break;
                case UpgradeType.Tobacco:
                    Data.tobaccoLevel++;
                    break;
            }
            JuiceSystem.Instance.Punch(.14f, 5f, Palette.LeafLight); HUD.Toast(type==UpgradeType.Fleet?$"Robot #{Data.fleet} deployed.":$"{type} upgraded!"); Notify();
            if(type is UpgradeType.Tractor or UpgradeType.Combine or UpgradeType.Pipeline or UpgradeType.Silo or UpgradeType.Delivery or UpgradeType.LargeBong or UpgradeType.LargeRig)
                SavePurchase();
        }

        public string RaidWarning { get; private set; }

        internal void BeginRaid(string warning)
        {
            if (RaidActive) return;
            if(Coop)Coop.EndRaid();
            if(HUD.PlayingRoulette)HUD.CloseRoulette(this);
            RaidWarning = warning;
            RaidActive = true; SetPaused(false); Player.enabled = false;
            if(!SaveNow() && !FarmCoop.Guest)HUD.Toast("Could not save the completed farm.");
            if(!Testing && Data.smoked==GameData.Goal)SteamHooks.CompleteFarm();
            World.StartRaid();
        }

        public void FinishRaid() { SetPaused(true); HUD.ShowEnding(); }
        bool crateWasFull,caseWasFull;
        void TrackStorage(bool audible)
        {
            bool crate=Data.bud+Data.goldenBud>=HarvestCapacity;
            bool jointCase=Data.joints+Data.goldenJoints>=JointCapacity;
            if(audible && JuiceSystem.Instance)
            {
                if(crate && !crateWasFull)JuiceSystem.Instance.StorageFull(false);
                if(jointCase && !caseWasFull)JuiceSystem.Instance.StorageFull(true);
            }
            crateWasFull=crate;
            caseWasFull=jointCase;
        }
        public void Notify()
        {
            if(Started)TrackStorage(!RaidActive);
            StateChanged?.Invoke();
        }

        internal void SavePurchase()
        {
            if(!FarmCoop.Enabled && !Testing && !SaveNow())HUD.Toast("Purchase active. Could not save the farm.");
        }
        internal bool SaveNow()
        {
            if(Instance!=this)return false;
            if(Testing)return true;
            if(FarmCoop.Guest)return false;
            if(Coop)Coop.SavePartner();
            if (World != null) Data.harvestedField = World.ExportHarvestState();
            return SaveSystem.Save(Data);
        }

        public void NewGame(bool confirmed=false)
        {
            if(Testing && !confirmed){EndTesting();return;}
            if(Coop){HUD.Toast("Leave co-op to reset a farm.");return;}
            if(!SaveSystem.ResetSolo())
            {
                HUD.Toast("Could not start a new farm. Check save folder permissions and disk space.");
                return;
            }
            Data=new GameData();
            ReloadTitle();
        }

        internal void OpenSlot(int slot)
        {
            if (FarmCoop.Enabled) return;
            if (Started && !SaveNow())
            {
                HUD.Toast("Could not save this farm. Check disk space.");
                return;
            }
            SaveSystem.SelectSlot(slot);
            ReloadTitle();
        }

        void ReloadTitle()
        {
            Started=false;
            Time.timeScale = 1f;
            Shader.SetGlobalFloat(Aurora,0);
            SteamHooks.Shutdown();
            // Destroy is deferred. Keep the retiring manager out of sceneLoaded searches.
            gameObject.SetActive(false);
            Destroy(World.gameObject); Destroy(Player.gameObject); Instance = null; Destroy(gameObject);
            GameBootstrap.ReloadFarm();
        }

        private void OnApplicationQuit() { if (Started && Data != null) SaveNow(); SteamHooks.Shutdown(); }
    }
}
