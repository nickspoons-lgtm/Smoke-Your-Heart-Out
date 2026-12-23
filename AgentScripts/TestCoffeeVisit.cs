if(!SmokeYourHeartOut.SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.Started || !g.Paused || g.Player.enabled)throw new System.Exception("Isolated paused preview required");
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var check=g.GetType().GetMethod("CheckCoffeeVisit",f);
var begin=g.GetType().GetMethod("BeginCoffeeVisit",f);
System.Action tick=()=>check.Invoke(g,null);
d.smoked=0;
d.personalSmoked=3500000;
if(g.EveningMinute!=0)throw new System.Exception("Clock must use team progress");
d.eyeDrops=d.carrotRow=false; d.coffeeVisit=1;
d.vibes=200000;
g.BuyCoffeeSupply(true);
if(d.carrotRow || d.vibes!=200000)throw new System.Exception("Remote purchase");
g.Player.transform.position=g.World.Shop.Ledger+new UnityEngine.Vector3(0,-1.08f,1.8f);
g.Player.View.LookAt(g.World.Shop.Ledger);
d.vibes=44;g.HUD.SetShop(true);
var buttons=(UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",f).GetValue(g.HUD);
if(!g.HUD.ShopOpen || buttons[16].interactable || buttons[17].interactable)throw new System.Exception("Prices");
g.BuyCoffeeSupply(false);
if(d.eyeDrops || d.vibes!=44)throw new System.Exception("Overdraft");
d.vibes=200000;g.HUD.SetShop(false);g.HUD.SetShop(true);
foreach(int i in new[]{17,16})
{
    if(!buttons[i].interactable)throw new System.Exception("Locked");
    buttons[i].onClick.Invoke();
    if(i==17?!d.carrotRow:!d.eyeDrops)throw new System.Exception("Shop click");
    g.BuyCoffeeSupply(i==17);
}
if(!d.eyeDrops || !d.carrotRow || d.vibes!=65000)throw new System.Exception("Payment");
g.HUD.SetShop(false);g.SetPaused(true);
int lo=0,hi=SmokeYourHeartOut.GameData.Goal;
while(hi-lo>1){d.smoked=(lo+hi)/2;if(g.EveningMinute>=180)hi=d.smoked;else lo=d.smoked;}
for(int i=0;i<4;i++)
{
    d.smoked=lo;d.coffeeVisit=1;d.vibes=212;
    d.eyeDrops=(i&1)!=0;d.carrotRow=(i&2)!=0;
    tick();
    if(d.vibes!=212 || g.EveningMinute!=179 || !g.CoffeePending)throw new System.Exception("Before 7");
    d.smoked=hi;tick();
    if(g.EveningMinute!=180 || d.vibes!=(i==3?212:0) || d.coffeeVisit!=(i==3?2:3))throw new System.Exception("Visit "+i);
    d.vibes=123;tick();
    if(d.vibes!=123)throw new System.Exception("Double charge");
    var copy=UnityEngine.JsonUtility.FromJson<SmokeYourHeartOut.GameData>(UnityEngine.JsonUtility.ToJson(d));
    if(copy.coffeeVisit!=d.coffeeVisit || copy.eyeDrops!=d.eyeDrops || copy.carrotRow!=d.carrotRow)throw new System.Exception("Persistence");
}
d.coffeeVisit=0;begin.Invoke(g,null);tick();
if(d.coffeeVisit!=4 || d.vibes!=123)throw new System.Exception("Late save");
d.coffeeVisit=1;d.eyeDrops=d.carrotRow=true;tick();
new {deadline=hi,g.EveningMinute,d.vibes,g.CoffeeState}
