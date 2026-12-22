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
        public int HarvestCapacity => CrateSize(Data.harvestCrate);
        public int JointCapacity => CaseSize(Data.jointCase);
        public SmokeTool SelectedSmokeTool => Data.selectedSmokeTool == (int)SmokeTool.Bong ? SmokeTool.Bong : SmokeTool.Joint;

        public event Action StateChanged;
        private float _autosave;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Data = SaveSystem.Load();
            SteamHooks.Initialize();

            World = new GameObject("Endless Green Farm").AddComponent<FarmWorld>();
            World.Build(Data.harvested);
            Player = FirstPersonFarmer.Create(new Vector3(0f, 1.1f, .45f));
            HUD = gameObject.AddComponent<GameHUD>();
            gameObject.AddComponent<DayNightWeather>();
            gameObject.AddComponent<JuiceSystem>();
            SetPaused(true);
        }

        private void Update()
        {
            if (!Started || RaidActive) return;
            Data.playSeconds += Time.deltaTime;
            Data.day = Mathf.FloorToInt(Data.playSeconds / 180f) + 1;
            AdrenalineSeconds = Mathf.Max(0f, AdrenalineSeconds - Time.deltaTime);
            _autosave += Time.deltaTime;
            if (_autosave >= 30f) { _autosave = 0f; SaveNow(); }
        }

        public void StartGame()
        {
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
        // Index zero is starter gear (or locked). Keep purchase levels stable across saves.
        internal static int CrateSize(int level) => level switch { 0=>8, 1=>16, 2=>36, 3=>96, 4=>320, 5=>1024, _=>4096 };
        internal static int CaseSize(int level) => CrateSize(level) / 2;
        internal static int HarvestBatch(int level) => level switch { 0=>1, 1=>3, 2=>6, 3=>12, 4=>24, 5=>48, _=>96 };
        internal static float HarvestRange(int level) => 3.5f + level * .75f;
        internal static int RollBatch(int level) => level switch { 0=>1, 1=>3, 2=>8, 3=>20, 4=>64, 5=>192, _=>512 };
        internal static int LungBatch(int level) => level switch { 0=>1, 1=>2, 2=>5, 3=>12, 4=>32, 5=>96, _=>256 };
        internal static int BongBatch(int level) => level switch { 0=>0, 1=>3, 2=>6, 3=>12, 4=>30, 5=>96, _=>320 };
        internal static int PressBatch(int level) => level switch { 0=>0, 1=>8, 2=>32, 3=>128, _=>512 };
        internal static int DabBatch(int level) => PressBatch(level);
        internal static int TractorBatch(int level) => level switch { 0=>0, 1=>4, 2=>12, 3=>32, _=>80 };
        internal static float TractorInterval(int level) => Mathf.Max(.25f, 1.1f - level * .18f);

        internal int Gather(Vector3 origin, float range, int limit, out Vector3 first, out int gold)
        {
            return GatherFacing(origin, range, limit, out first, out gold, Vector3.zero);
        }

        private int GatherFacing(Vector3 origin, float range, int limit, out Vector3 first, out int gold, Vector3 forward)
        {
            int room = HarvestCapacity - Data.bud - Data.goldenBud;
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
            if (count == 0) { HUD.Toast("Move closer to a plant."); return false; }
            JuiceSystem.Instance.PlayHarvest();
            JuiceSystem.Instance.Punch(.13f, 7f, Palette.LeafLight);
            HUD.PopWorld(pos + Vector3.up * 1.5f, $"+{count} HARVEST", gold > 0 ? Palette.Gold : Palette.LeafLight);
            if (gold > 0) HUD.PopCenter($"GOLDEN PLANT  +{gold * MillionPlantFieldRenderer.GoldenPlantValue:N0}", Palette.Gold);
            Notify(); return true;
        }

        public bool Roll()
        {
            if (Data.bud + Data.goldenBud < 1) { HUD.Toast("Harvest something first."); return false; }
            int caseLoad = Data.joints + Data.goldenJoints;
            if (caseLoad >= JointCapacity) { HUD.Toast("Joint case full. Smoke some or upgrade storage."); return false; }
            int batch = Mathf.Min(JointCapacity - caseLoad, RollBatch(Data.rolling));
            int goldenAmount = Mathf.Min(Data.goldenBud, batch);
            int amount = Mathf.Min(Data.bud, batch - goldenAmount);
            Data.goldenBud -= goldenAmount; Data.goldenJoints += goldenAmount;
            Data.bud -= amount; Data.joints += amount;
            Player.PlayRollAnimation();
            HUD.PulseEquipment(0);
            JuiceSystem.Instance.PlayRoll();
            JuiceSystem.Instance.Punch(.05f, 2f, Palette.Cream);
            HUD.PopCenter(goldenAmount > 0 ? $"ROLLED {goldenAmount} GOLDEN + {amount:N0} JOINTS!" : $"ROLLED {amount:N0}!", Palette.Gold); Notify(); return true;
        }

        public bool Smoke()
        {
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
            Data.smoked += amount;
            int earned = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(amount))) * (usingBong ? 3 + Data.bong : 3); Data.vibes += earned;
            int visualPower = Mathf.Clamp(Mathf.CeilToInt(Mathf.Log10(amount + 1f) * 4f), 1, 20);
            Player.PlaySmokeAnimation(usingBong, goldenJoint, visualPower);
            HUD.PulseEquipment(usingBong ? 1 : 0);
            JuiceSystem.Instance.PlaySmoke(usingBong);
            JuiceSystem.Instance.Punch(.2f, 10f + visualPower * .4f, Palette.Sky);
            HUD.PopCenter(goldenJoint ? $"GOLDEN JOINT  ×{amount:N0}!" : $"{amount:N0} GONE  ·  +{earned} VIBES", goldenJoint ? Palette.Gold : Palette.Sky); Notify(); return true;
        }

        public void SelectSmokeTool(SmokeTool tool)
        {
            if (tool == SmokeTool.Bong && Data.bong < 1) { HUD.Toast("Buy a bong at Farm Supply first."); return; }
            if (SelectedSmokeTool == tool) return;
            Data.selectedSmokeTool = (int)tool;
            HUD.Toast(tool == SmokeTool.Bong ? "Bong equipped — smokes loose bud." : "Joint equipped — smokes rolled joints.");
            Notify();
        }

        public float PressDistance => Vector3.Distance(Player.transform.position, World.PressTable.transform.position);
        public bool AtPress => AtBarn && PressDistance <= 2.25f;

        public bool Press()
        {
            if (!AtPress)
            {
                HUD.Toast(AtBarn ? "Walk to the press table on the right of the barn doors." : "Hold B to visit the press at the red barn.");
                return false;
            }
            if (World.PressTable.Busy) return false;
            if (Data.press < 1) { HUD.Toast("Buy the farm press first."); return false; }
            int cost = Mathf.Min(Data.bud, PressBatch(Data.press));
            if (cost < 1) { HUD.Toast("Harvest fresh bud for the press."); return false; }
            Data.bud -= cost; Data.concentrate += cost;
            World.PressTable.StartCycle();
            HUD.PulseEquipment(2);
            JuiceSystem.Instance.PlayPress();
            JuiceSystem.Instance.Punch(.16f, 8f, Palette.Orange); HUD.PopCenter($"+{cost:N0} PRESSED", Palette.Orange); Notify(); return true;
        }

        public bool Dab()
        {
            if (Data.rig < 1) { HUD.Toast("Buy a rig first."); return false; }
            if (Data.concentrate < 1) { HUD.Toast("Nothing is pressed."); return false; }
            int amount = Mathf.Min(Data.concentrate, DabBatch(Data.rig));
            if (Data.smoked + amount >= GameData.Goal) { BeginRaid("Step away from the rig!"); return true; }
            Data.concentrate -= amount; Data.smoked += amount; Data.vibes += Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(amount))) * (4 + Data.rig);
            Player.PlayDabAnimation();
            HUD.PulseEquipment(3);
            JuiceSystem.Instance.PlayDab();
            JuiceSystem.Instance.Punch(.28f, 18f, Palette.Gold); HUD.PopCenter($"DABBED {amount:N0} PLANTS", Palette.Gold); Notify(); return true;
        }

        public float BarnDistance => Vector3.ProjectOnPlane(Player.transform.position - World.SupplyDoor, Vector3.up).magnitude;
        public bool AtBarn => BarnDistance <= 6.5f;
        public const string SupplyHint = "Buy supplies at the red barn. Hold B to travel there.";

        public void BuyTobacco()
        {
            if (!AtBarn) { HUD.Toast(SupplyHint); return; }
            if (Data.vibes < TobaccoPrice) { HUD.Toast($"Rush Tobacco costs {TobaccoPrice} vibes."); return; }
            Data.vibes -= TobaccoPrice; Data.tobacco++; HUD.Toast("Rush Tobacco added. Press T to use."); Notify();
        }

        public bool UseTobacco()
        {
            if (AdrenalineSeconds > 0f) return false;
            if (Data.tobacco < 1) { HUD.Toast("Buy Rush Tobacco at Farm Supply."); return false; }
            Data.tobacco--; AdrenalineSeconds = 15f;
            JuiceSystem.Instance.PlayAdrenaline();
            JuiceSystem.Instance.Punch(.28f, 12f, Palette.Orange); HUD.PopCenter("ADRENALINE!", Palette.Orange); Notify(); return true;
        }

        public int UpgradeLevel(UpgradeType type) => type switch
        {
            UpgradeType.Lungs => Data.lungs, UpgradeType.Rolling => Data.rolling,
            UpgradeType.Harvesting => Data.harvesting, UpgradeType.Bong => Data.bong,
            UpgradeType.Press => Data.press, UpgradeType.Rig => Data.rig,
            UpgradeType.Tractor => Data.tractor, UpgradeType.HarvestCrate => Data.harvestCrate,
            UpgradeType.JointCase => Data.jointCase, _ => 0
        };

        static readonly int[] UpgradePrices = { 12, 9, 9, 36, 90, 120, 150, 15, 12 };
        public int UpgradeCost(UpgradeType type)
        {
            float growth = MaxLevel(type) == 4 ? 5f : 3.5f;
            return Mathf.FloorToInt(UpgradePrices[(int)type] * Mathf.Pow(growth, UpgradeLevel(type)));
        }

        public static int MaxLevel(UpgradeType type) =>
            type <= UpgradeType.Bong || type >= UpgradeType.HarvestCrate ? 6 : 4;

        public void BuyUpgrade(UpgradeType type)
        {
            if (!AtBarn) { HUD.Toast(SupplyHint); return; }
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
            }
            JuiceSystem.Instance.Punch(.14f, 5f, Palette.LeafLight); HUD.Toast($"{type} upgraded!"); Notify();
        }

        public string RaidWarning { get; private set; }

        private void BeginRaid(string warning)
        {
            if (RaidActive) return;
            RaidWarning = warning;
            RaidActive = true; SetPaused(false); Player.enabled = false;
            SaveNow(); World.StartRaid(); SteamHooks.UnlockAchievement("ACH_ONE_LAST_PUFF");
        }

        public void FinishRaid() { SetPaused(true); HUD.ShowEnding(); }
        public void Notify() { StateChanged?.Invoke(); }

        private void SaveNow()
        {
            if (World != null) Data.harvestedField = World.ExportHarvestState();
            SaveSystem.Save(Data);
        }

        public void NewGame()
        {
            SaveSystem.Delete(); Time.timeScale = 1f; SteamHooks.Shutdown();
            Destroy(World.gameObject); Destroy(Player.gameObject); Instance = null; Destroy(gameObject);
            UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }

        private void OnApplicationQuit() { if (Data != null) SaveNow(); SteamHooks.Shutdown(); }
    }
}
