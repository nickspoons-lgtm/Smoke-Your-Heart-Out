if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Use a preview save");
var g=SmokeYourHeartOut.GameManager.Instance;
if(!g.HUD.ShopOpen || !g.AtBarn || g.Data.tobaccoLevel!=0 || g.Data.press!=0 || g.Data.harvestCrate!=0)throw new System.Exception("Start at a fresh barn counter");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var buttons=(UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD);
var effects=(UnityEngine.UI.Text[])g.HUD.GetType().GetField("_benefits",flags).GetValue(g.HUD);
var refresh=g.HUD.GetType().GetMethod("RefreshShop",flags);
var data=g.Data;
data.vibes=125;
refresh.Invoke(g.HUD,new object[]{g});
if(buttons[5].interactable || buttons[6].interactable || !effects[7].text.Contains("3 \u2192 16"))
    throw new System.Exception("Opening prices or requirement");
buttons[7].onClick.Invoke();
if(data.vibes!=110 || data.harvestCrate!=1 || !effects[7].text.Contains("16 \u2192 36"))
    throw new System.Exception("Crate comparison");
buttons[4].onClick.Invoke();
if(data.vibes!=110 || data.press!=0 || buttons[5].interactable)throw new System.Exception("Press price");
data.vibes=2000000;
refresh.Invoke(g.HUD,new object[]{g});
if(buttons[5].interactable)throw new System.Exception("Rig not unlocked");
int purchases=2;
foreach(int i in new[]{0,1,7,8})
{
    var item=(SmokeYourHeartOut.UpgradeType)i;
    while(g.UpgradeLevel(item)<SmokeYourHeartOut.GameManager.MaxLevel(item))
    {
        int previous=data.vibes,price=g.UpgradeCost(item);
        if(!buttons[i].interactable)throw new System.Exception("Missing purchase "+i);
        buttons[i].onClick.Invoke();
        if(previous-data.vibes!=price || ++purchases>66)throw new System.Exception("Wrong debit");
    }
    if(buttons[i].interactable || effects[i].text.Contains("\u2192"))throw new System.Exception("Max level "+i);
}
buttons[9].onClick.Invoke();
if(data.tobacco!=1)throw new System.Exception("Supply");
g.HUD.SetShop(false);
g.HUD.TogglePause();
new {purchases,data.tobacco,g.HUD.PauseOpen}

