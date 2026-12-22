if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.HUD.ShopOpen || !g.AtBarn || d.autoRoller!=0)throw new System.Exception("Use counter");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var buttons=(UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD);
var tick=g.GetType().GetMethod("AdvanceRoller",flags);
System.Action<float> advance=t=>tick.Invoke(g,new object[]{t});
d.vibes=100000;
d.harvestCrate=2;
d.bud=15;
buttons[13].onClick.Invoke();
if(d.autoRoller!=1 || d.vibes!=99940)throw new System.Exception("Purchase");
advance(7);
g.ServiceRoller(false);
if(d.bud!=15 || g.RollerSupply!=0)throw new System.Exception("Loaded remotely");
g.HUD.SetShop(false);
g.SetPaused(true);
var p=g.Player;
p.transform.position=g.World.RollerPosition+UnityEngine.Vector3.forward*1.6f;
g.ServiceRoller(false);
if(d.bud!=3 || g.RollerSupply!=12)throw new System.Exception("Hopper capacity");
advance(5.9f);
if(g.TrayLoad!=0)throw new System.Exception("Early");
advance(.11f);
if(d.joints!=0 || g.TrayLoad!=1 || g.RollerSupply!=11)throw new System.Exception("First roll");
g.ToggleRoller();advance(7);
if(g.TrayLoad!=1)throw new System.Exception("Pause");
g.ToggleRoller();
advance(66);
g.ServiceRoller(false);advance(12);
if(g.TrayLoad!=12 || g.RollerSupply!=3)throw new System.Exception("Tray overflow");
g.ServiceRoller(true);
if(d.joints!=3 || g.TrayLoad!=9)throw new System.Exception("Partial collection");
g.ServiceRoller(false,true);
if(d.bud!=3 || g.RollerSupply!=0)throw new System.Exception("Unload");
var save=UnityEngine.JsonUtility.FromJson<SmokeYourHeartOut.GameData>(UnityEngine.JsonUtility.ToJson(d));
if(save.tray!=9 || save.bud!=3)throw new System.Exception("Save");
p.transform.position=g.World.Shop.Ledger+new UnityEngine.Vector3(0,-1.08f,1.8f);
p.View.LookAt(g.World.Shop.Ledger);
g.HUD.SetShop(true);
d.joints=d.tray=0;
int cap=0;
for(int level=1;level<=8;level++)
{
    if(level>1)buttons[13].onClick.Invoke();
    if(d.autoRoller!=level || g.RollerCapacity<=cap)throw new System.Exception("Tier "+level);
    cap=g.RollerCapacity;
    if(level==7){
        advance(.56f);
        if(d.bud!=0 || d.tray!=3 || d.joints!=0)throw new System.Exception("Loading only");
    }
}
d.goldenBud=1;
advance(.37f);
if(d.joints!=3 || d.trayGold!=1 || d.goldenBud!=0)throw new System.Exception("Full case");
d.jointCase=d.harvestCrate=8;
d.bud=5000;
advance(.36f);
if(d.goldenJoints!=1 || d.joints!=2051 || d.hopper!=2952 || buttons[13].interactable)throw new System.Exception("Final batch");
"All eight roller levels, manual transfers, limits, storage save and both automatic transfers passed"
