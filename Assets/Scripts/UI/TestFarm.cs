using UnityEngine;
using UnityEngine.UI;

namespace SmokeYourHeartOut
{
    // One Windows distribution. Keep only a game-specific digest in source.
    internal static class WorkshopAccess
    {
        internal static readonly bool Allowed = CheckLocalInstall();

        internal static bool Matches(string value)
        {
            if (!System.Guid.TryParse(value, out var id) || id == System.Guid.Empty) return false;
            using var sha = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes("SYHO/workshop/v1/" + id.ToString("D"));
            return System.Convert.ToBase64String(sha.ComputeHash(bytes)) == "qk+wCXN+8HbgU0hc642F10QgXCPF3xjo9rGmX5sKIew=";
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
        static extern int RegGetValueW(System.IntPtr root, string path, string name, uint flags,
            out uint type, System.Text.StringBuilder data, ref uint size);
#endif
        static bool CheckLocalInstall()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            try
            {
                var machine = new System.IntPtr(unchecked((int)0x80000002));
                var value = new System.Text.StringBuilder(64);
                uint bytes = (uint)value.Capacity * 2;
                const uint stringIn64BitView = 0x10002;
                return RegGetValueW(machine, @"SOFTWARE\Microsoft\Cryptography", "MachineGuid",
                    stringIn64BitView, out _, value, ref bytes) == 0 && Matches(value.ToString());
            }
            catch (System.Exception) { return false; }
#else
            return false;
#endif
        }
    }

    public sealed partial class GameManager
    {
        public bool Testing {get;private set;}
        public bool BeginTesting()
        {
            if (!WorkshopAccess.Allowed) return false;
            if(!Started || FarmCoop.Enabled || RaidActive)return false;
            if(Testing)return true;
            if(!SaveNow()){HUD.Toast("Could not save the farm before testing.");return false;}
            Testing=true;return true;
        }
        public void EndTesting(){if(Testing)ReloadTitle();}
        bool rehearsingCoffee;
        internal bool CoffeeSetupReady=>Testing && rehearsingCoffee && CoffeePending;

        static int SmokeAtMinute(int minute)
        {
            int early=0,late=DayNightWeather.FullNight;
            while(late-early>1)
            {
                int middle=early+(late-early)/2;
                if(DayNightWeather.ClockMinutes(middle)<minute)early=middle;else late=middle;
            }
            return late;
        }

        internal void RehearseCoffee()
        {
            if(!Testing)return;
            if(CoffeeSetupReady)
            {
                rehearsingCoffee=false;
                Data.smoked=SmokeAtMinute(DayNightWeather.VisitMinute);
                CheckCoffeeVisit();
                return;
            }
            rehearsingCoffee=true;
            Data.smoked=SmokeAtMinute(DayNightWeather.VisitMinute-5);
            Data.coffeeVisit=(int)Visit.Expected;
            Data.coffeeLoss=0;
            CoffeeMessage=0;
            Data.eyeDrops=Data.carrotRow=false;
            if(carrots)carrots.ShowRow(false);
            Data.vibes=Mathf.Max(Data.vibes,DropsPrice+CarrotPrice+3000);
            var ledger=World.Shop.Ledger;
            Player.PlaceForTesting(new(ledger.x,.14f,ledger.z+1.8f),180);
            HUD.Toast("F   Shop for supplies    /    F8   Start parents visit");
        }

        internal void TestVisit(bool pass)
        {
            if(!Testing)return;
            rehearsingCoffee=false;
            Data.smoked=SmokeAtMinute(DayNightWeather.VisitMinute);
            Data.coffeeVisit=(int)Visit.Expected;
            Data.coffeeLoss=0;
            Data.eyeDrops=Data.carrotRow=pass;
            if(pass)PlantCarrots();
            if(carrots)carrots.ShowRow(pass);
            Data.vibes=Mathf.Max(500,Data.vibes);
            CheckCoffeeVisit();
        }
    }
    public sealed partial class GameHUD
    {
        GameObject bench;
        Text coffeeTestLabel;
        bool TestMenu(GameManager g)
        {
            if (!WorkshopAccess.Allowed) return false;
            if(bench && bench.activeSelf)
            {
                if(FarmInput.DownKey(KeyCode.F8)||FarmInput.DownKey(KeyCode.Escape))CloseBench(g);
                return true;
            }
            if(!FarmInput.DownKey(KeyCode.F8)||g.Paused || !g.Started || _ending || PlayingRoulette)return false;
            return OpenTestBench(g);
        }
        public bool OpenTestBench(GameManager g)
        {
            if (!WorkshopAccess.Allowed) return false;
            if(FarmCoop.Enabled){Toast("Farm testing is solo only.");return true;}
            if(g.World.Pickup && g.World.Pickup.Driving){Toast("Park and get out first.");return true;}
            if(!bench)MakeBench(g);
            coffeeTestLabel.text=g.CoffeeSetupReady?"Start visit with my supplies":"Parents   /   Prep at 6:55 PM";
            bench.SetActive(true);g.SetPaused(true);_hudRoot.SetActive(false);
            return true;
        }
        void CloseBench(GameManager g)
        {
            bench.SetActive(false);_hudRoot.SetActive(true);g.SetPaused(false);
        }
        void MakeBench(GameManager g)
        {
            bench=CreatePanel("Test farm",_canvas.transform,Pine,new(.214f,.118f),new(.786f,.882f),default,default);
            var t=bench.transform;
            CreateText("Heading",t,"Farm testing",44,Palette.Cream,TextAnchor.MiddleCenter,FontStyle.Bold,new(0,.862f),new(1,.993f)).font=Resources.Load<Font>("Fonts/Rye-Regular");
            CreateText("Save notice",t,"Your first test saves the farm. Test changes are temporary.",26,Ochre,TextAnchor.MiddleCenter,FontStyle.Normal,new(.02f,.8f),new(.98f,.89f));
            Button Option(int index,string title,System.Action action,bool test=true)
            {
                float x=.045f+(index%2)*.465f,y=.792f-.071f*(index/2);
                var button=CreateButton(title,t,title,new(x,y-.062f),new(x+.442f,y),index<10?Palette.Cream:Ochre,Pine,26);
                button.onClick.AddListener(()=>{
                    if(test && !g.BeginTesting()){CloseBench(g);return;}
                    CloseBench(g);action();
                    if(g && g.gameObject.activeInHierarchy)g.Notify();
                });
                return button;
            }
            void Go(float x,float z,float heading)
            {
                g.Player.PlaceForTesting(new(x,.14f,z),heading);
            }
            void Machine(int level)
            {
                g.Data.tractor=6;g.Data.combine=level;g.Data.harvestCrate=8;g.Data.bud=0;
                g.World.EnsureTractor();
                var p=(level>0?g.World.Combine:g.World.Tractor).transform.position;
                Go(p.x+7,p.z-7,-29);
            }
            Option(0,"Robot crew at silo",()=>{
                var d=g.Data;d.fleet=Mathf.Max(d.fleet,6);d.EnsureCargo();d.silo=6;d.siloBud=0;
                g.World.GetComponent<SiloFleet>().Recall();
                Go(-53.12f,-11.6f,180);
            });
            Option(1,"Watch a robot",()=>{
                var d=g.Data;d.silo=Mathf.Max(1,d.silo);d.fleet=Mathf.Max(1,d.fleet);
                g.World.GetComponent<SiloFleet>().Watch(g);
            });
            Option(2,"Parents at 7 PM   /   Fail",()=>g.TestVisit(false));
            Option(3,"Parents at 7 PM   /   Pass",()=>g.TestVisit(true));
            Option(4,"Tractor   /   Level 6",()=>Machine(0));
            Option(5,"Combine   /   Max",()=>Machine(4));
            Option(6,"100 million vibes + 90% smoked",()=>{
                var d=g.Data;d.vibes=100000000;d.smoked=GameData.Goal*9/10;d.personalSmoked=d.smoked;
                d.coffeeVisit=(int)GameManager.Visit.Past;Go(48.5f,-15.8f,180);
            });
            Option(7,"Farmhouse roulette",()=>{g.Data.vibes+=10000;Go(-61,-21.85f,180);});
            Option(8,"Silo and fleet upgrades",()=>{g.Data.smoked=Mathf.Max(210000,g.Data.smoked);g.Data.vibes=15000000;Go(-53.12f,-18.2f,180);});
            Option(9,"Shop scroll",()=>Go(-34.19f,-12.88f,180));
            Option(10,"Jetpack   /   Cycle level",()=>{
                var d=g.Data;d.jetpack=d.jetpack%5+1;d.vibes+=100000;
                Go(FlightStand.Site.x,FlightStand.Site.z+2.14f,180);Toast(FlightStand.Modes[d.jetpack-1]);
            });
            Option(11,"Truck + 100 joints",()=>{
                g.Data.truck=GameManager.MaxLevel(UpgradeType.Truck);g.Data.jointCase=8;g.Data.joints=100;g.Data.selectedSmokeTool=0;
                var p=g.World.Pickup.transform.position;Go(p.x,p.z+1.96f,180);
            });
            void Sky(int count)
            {
                g.Data.smoked=count;
                g.Data.coffeeVisit=(int)GameManager.Visit.Past;
                Toast($"Shared smoke    {count:N0} / {GameData.Goal:N0}");
            }
            Option(12,"Sky   /   Next quarter",()=>Sky(g.Data.smoked>=GameData.Goal-1?0:
                Mathf.Min(GameData.Goal-1,(g.Data.smoked/(GameData.Goal/4)+1)*(GameData.Goal/4))));
            Option(13,"Sky   /   Full night",()=>Sky(DayNightWeather.FullNight));
            // This is an audio preview only. Keep the menu open for replays and never enter test-save mode.
            var preview=CreateButton("Test thunder",t,"Test thunder",new(.045f,.233f),new(.487f,.295f),Ochre,Pine,26);
            preview.onClick.AddListener(()=>g.GetComponent<DayNightWeather>().PreviewThunder());
            Option(15,"Green jackpot ceremony",ShowJackpot,false);
            Option(16,"Sheriff patrol",()=>{Go(6,-.4f,180);g.PreviewPatrol();});
            Option(17,"End test and reload",()=>g.EndTesting(),false);
            Option(18,"Final shootout",()=>{
                g.Data.smoked=GameData.Goal;
                g.BeginRaid("Step away from that last joint!");
            });
            coffeeTestLabel=Option(19,"Parents prep",g.RehearseCoffee).GetComponentInChildren<Text>();
            CreateText("Hint",t,"F8 to reopen     /     Space skips a scene",21,Palette.Cream,TextAnchor.MiddleCenter,FontStyle.Normal,new(0,.007f),new(1,.082f));
        }
    }
}
