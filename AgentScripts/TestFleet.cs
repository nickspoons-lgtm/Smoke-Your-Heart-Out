using SmokeYourHeartOut;
using UnityEngine;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.fleet!=0)throw new System.Exception("Fresh preview only");
g.Player.GetComponent<CharacterController>().enabled=false;
g.Player.transform.position=new Vector3(-53.12f,.08f,-18.4f);
g.HUD.SetShop(true);
if(g.DisplaySide!=8 || !g.HUD.ShopOpen)throw new System.Exception("Silo");
d.vibes=15000000;
g.Notify();
System.Action<string> click=label=>GameObject.Find(label).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
click("Accessories");
if(!GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>().interactable)throw new System.Exception("Bin requirement");
click("Main catalog");
click("Buy display item");
click("Accessories");
d.vibes=12*32000+66*8000;
g.Notify();
for(int i=1;i<=12;i++)
{
    if(g.UpgradeCost(UpgradeType.Fleet)!=32000+(i-1)*8000)throw new System.Exception("Quote");
    click("Buy display item");
    if(d.fleet!=i || d.silo!=1 || d.vibes!=(12-i)*32000+(66-i*(i-1)/2)*8000)throw new System.Exception("Order "+i);
    d.loads[i-1]=i;
}
g.BuyUpgrade(UpgradeType.Fleet);
var saved=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d));
if(saved.fleet!=12 || saved.loads[11]!=12 || saved.loads[0]!=1 || saved.rareLoads.Length<12)throw new System.Exception("Cargo");
System.Array.Clear(d.loads,0,d.loads.Length);
d.bud=2;d.goldenBud=1;
SiloFleet.Collect(g);
if(d.Stored!=0 || d.bud!=2 || d.goldenBud!=1)throw new System.Exception("Empty bin changed inventory");
d.siloBud=2;d.siloGold=1;
SiloFleet.Collect(g);
if(d.Stored!=3 || d.siloGold!=1)throw new System.Exception("Full crate changed bin");
d.bud=d.goldenBud=0;
SiloFleet.Collect(g);
if(d.Stored!=0 || d.goldenBud!=1 || d.bud!=2)throw new System.Exception("Withdrawal");
d.bud=d.goldenBud=0;
g.HUD.SetShop(false);
if(d.fleet!=12 || d.silo!=1)throw new System.Exception("Purchase "+d.fleet+" "+d.silo);
g.SetPaused(false);
"Fleet deployed"
