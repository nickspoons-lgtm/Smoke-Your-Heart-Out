using SmokeYourHeartOut;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.bong!=0 || d.lungs!=0 || d.rolling!=0 || d.vibes!=0)throw new System.Exception("Fresh preview only");
var p=g.Player;
System.Action<float,float> open=(x,z)=>{
    g.HUD.SetShop(false);
    g.SetPaused(true);
    p.transform.SetPositionAndRotation(new Vector3(x,.1f,z),Quaternion.Euler(0,180,0));
    p.View.localRotation=Quaternion.identity;
    g.HUD.SetShop(true);
    if(!g.HUD.ShopOpen)throw new System.Exception("Shop");
};
open(-36,-20.4f);
var labels=Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t=>t.text).ToArray();
if(!labels.Any(s=>s.Contains("Bacco tolerance")) || labels.Any(s=>s.Contains("packets in a row")))throw new System.Exception("Tolerance");
d.vibes=280;
foreach(var type in new[]{UpgradeType.Lungs,UpgradeType.Rolling})
{
    for(int i=0;i<10;i++)
    {
        if(i>0 && GameManager.PriceAt(type,i)<=GameManager.PriceAt(type,i-1))throw new System.Exception("Tier price");
        if(i<3)g.BuyUpgrade(type);
    }
}
if(d.vibes!=0 || d.lungs!=3 || d.rolling!=3)throw new System.Exception("Early prices");
open(-18.98f,-12.58f);
if(g.UpgradeCost(UpgradeType.Bong)!=4200)throw new System.Exception("Bong price");
d.vibes=4199;
g.BuyUpgrade(UpgradeType.Bong);
if(d.bong!=0 || d.vibes!=4199)throw new System.Exception("Underpayment");
d.vibes++;
g.BuyUpgrade(UpgradeType.Bong);
if(d.bong!=1 || d.vibes!=0 || g.UpgradeCost(UpgradeType.Bong)!=12500)throw new System.Exception("Bong debit");
g.HUD.SetShop(false);
g.SetPaused(true);
var lines=(string[])typeof(GameHUD).GetField("Rules",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
if(!lines[0].EndsWith("Litalations 3.7:4") || !lines[9].EndsWith("Smokalations 2.9.7"))throw new System.Exception("Scroll");
new {d.bong,d.lungs,d.rolling,d.vibes}
