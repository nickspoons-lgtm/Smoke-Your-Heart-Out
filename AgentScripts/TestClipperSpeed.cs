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
var type=UpgradeType.ClipperSpeed;
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var buttons=(Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD);
var button=buttons.Last();
if(!button.gameObject.activeInHierarchy || d.clipperSpeed!=0 || GameManager.MaxLevel(type)!=5)throw new System.Exception("Missing clipper");
int rank=0;
foreach(int price in new[]{20,100,350,3600,24000})
{
    if(g.UpgradeCost(type)!=price)throw new System.Exception("Price");
    d.vibes=price-1;
    g.BuyUpgrade(type);
    if(d.vibes!=price-1 || d.clipperSpeed!=rank)throw new System.Exception("Unaffordable");
    d.vibes=price;
    button.onClick.Invoke();
    if(d.vibes!=0 || d.clipperSpeed!=++rank || d.harvesting!=0 || d.reach!=0)throw new System.Exception("Purchase");
    for(int tool=0;tool<=8;tool++)
        if(GameManager.CutInterval(tool,rank)>=GameManager.CutInterval(tool,rank-1))throw new System.Exception("Speed");
}
d.vibes=50000;
g.BuyUpgrade(type);
if(button.gameObject.activeInHierarchy || d.vibes!=50000 || JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d)).clipperSpeed!=5)throw new System.Exception("Cap or save");
d.clipperSpeed=2;
d.harvesting=1;
g.HUD.SetShop(false);
open(-36,-20.4f);
g.BuyUpgrade(type);
if(button.gameObject.activeInHierarchy || d.vibes!=50000 || d.clipperSpeed!=2)throw new System.Exception("Fork should retire clipper sales");
d.harvesting=8;
open(-36,-20.4f);
if(button.gameObject.activeInHierarchy)throw new System.Exception("Chainsaw should retire clipper sales");
new {rank,initial=GameManager.CutInterval(0,0),final=GameManager.CutInterval(0,rank)}
