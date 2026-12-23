using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.autoRoller!=0 || !g.HUD.ShopOpen || g.DisplaySide!=2)throw new System.Exception("Open the roller");
d.vibes=1199;
g.BuyUpgrade(UpgradeType.AutoRoller);
if(d.autoRoller!=0 || d.vibes!=1199)throw new System.Exception("Underpayment");
d.vibes++;
g.BuyUpgrade(UpgradeType.AutoRoller);
if(d.autoRoller!=1 || d.vibes!=0 || g.UpgradeCost(UpgradeType.AutoRoller)!=24000)throw new System.Exception("Roller debit");
new {d.autoRoller,d.vibes}
