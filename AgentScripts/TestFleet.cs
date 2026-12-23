using SmokeYourHeartOut;
using UnityEngine;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.fleet!=0)throw new System.Exception("Fresh preview only");
g.Player.GetComponent<CharacterController>().enabled=false;
g.Player.transform.position=new Vector3(-51.62f,.08f,-18.4f);
g.HUD.SetShop(true);
if(g.DisplaySide!=8 || !g.HUD.ShopOpen)throw new System.Exception("Silo");
d.vibes=15000000;
g.Notify();
System.Action<string> click=label=>GameObject.Find(label).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
click("Accessories");
g.BuyUpgrade(UpgradeType.Fleet);
if(d.fleet!=0)throw new System.Exception("No bin");
for(int i=1;i<=6;i++)
{
    click("Main catalog");
    click("Buy display item");
    click("Accessories");
    click("Buy display item");
    g.BuyUpgrade(UpgradeType.Fleet);
    if(d.fleet!=i || d.silo!=i)throw new System.Exception("Silo requirement "+i);
}
d.bud=2;d.goldenBud=1;
SiloFleet.Store(g);
if(d.Stored!=3 || d.siloGold!=1 || d.bud!=0 || d.goldenBud!=0)throw new System.Exception("Deposit");
SiloFleet.Collect(g);
if(d.Stored!=0 || d.goldenBud!=1 || d.bud!=2)throw new System.Exception("Withdrawal");
d.bud=d.goldenBud=0;
g.HUD.SetShop(false);
if(d.fleet!=6 || d.silo!=6)throw new System.Exception("Purchase "+d.fleet+" "+d.silo);
g.SetPaused(false);
"Fleet deployed"
