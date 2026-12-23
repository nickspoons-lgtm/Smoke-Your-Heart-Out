using UnityEngine;
using SmokeYourHeartOut;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.tractor!=0 || d.combine!=0)throw new System.Exception("Fresh preview only");
g.Player.transform.SetPositionAndRotation(new Vector3(-13.42f,.1f,-13.1f),Quaternion.Euler(0,180,0));
g.Player.View.localRotation=Quaternion.identity;
d.vibes=209999;g.HUD.SetShop(true);
g.BuyUpgrade(UpgradeType.Tractor);
if(d.tractor!=0 || d.vibes!=209999)throw new System.Exception("Early debit");
d.vibes++;
g.BuyUpgrade(UpgradeType.Tractor);
if(d.tractor!=1 || d.vibes!=0)throw new System.Exception("Tractor price");
var original=Object.FindFirstObjectByType<TractorController>();
d.vibes=734000;
System.Action<string> click=s=>GameObject.Find(s).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
click("Accessories");
if(!GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>().interactable)throw new System.Exception("Tractor tier lock");
click("Main catalog");
for(int i=1;i<6;i++)g.BuyUpgrade(UpgradeType.Tractor);
if(d.tractor!=6 || d.vibes!=290000)throw new System.Exception("Tractor tiers");
click("Accessories");
g.BuyUpgrade(UpgradeType.Combine);
if(d.combine!=1 || d.vibes!=0)throw new System.Exception("Combine purchase");
d.vibes=610000;
for(int i=1;i<4;i++)g.BuyUpgrade(UpgradeType.Combine);
if(d.combine!=4 || d.vibes!=0)throw new System.Exception("Combine tiers");
g.HUD.SetShop(false);g.SetPaused(true);
var machines=Object.FindObjectsByType<TractorController>(FindObjectsSortMode.None);
var second=machines.Single(t=>t.CombineLevel==4);
if(machines.Length!=2 || !machines.Contains(original) || original.CombineLevel!=0 ||
   original.Sector!=-1 || second.Sector!=1 || original.transform.position.x>=0 || original.transform.position.magnitude>14 ||
   second.transform.position.x<=0 || second.transform.position.magnitude>14)throw new System.Exception("Pair routing");
d.harvestCrate=8;
new {d.tractor,d.combine,tractorPos=original.transform.position,combinePos=second.transform.position}
