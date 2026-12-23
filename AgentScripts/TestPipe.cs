using UnityEngine;
using UnityEngine.UI;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || d.marketOwned || g.Player.enabled)throw new System.Exception("Fresh preview only");
System.Func<string,Button> find=s=>GameObject.Find(s).GetComponent<Button>();
System.Action<string> click=s=>{
    var b=find(s);
    if(!b.interactable)throw new System.Exception("Disabled "+s);
    b.onClick.Invoke();
};
g.SetPaused(false);
g.Player.transform.position=new Vector3(-36,.08f,-56);
g.HUD.OpenMarket(g);
if(g.HUD.MarketOpen)throw new System.Exception("Remote access");
g.Player.transform.position=new Vector3(-36,.08f,-61);
d.marketOwned=true;d.marketTier=2;d.vibes=300000;
d.marketReserve=840;d.marketStock=d.marketDabs=420;
g.HUD.OpenMarket(g);
if(find("Buy market upgrade").interactable)throw new System.Exception("Missing silo");
click("Leave market");
d.silo=3;d.siloBud=840;d.siloGold=1;
g.HUD.OpenMarket(g);
click("Buy market upgrade");
if(d.vibes!=180000 || d.marketTier!=3)throw new System.Exception("Pipe price");
var m=Object.FindFirstObjectByType<BackMarket>();
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
System.Action<float> tick=dt=>{
    m.GetType().GetMethod("TickSupply",f).Invoke(m,new object[]{d,dt});
    m.GetType().GetMethod("UpdatePipe",f).Invoke(m,new object[]{d,dt});
};
tick(1);
if(!GameObject.Find("Buried road crossing") || GameObject.Find("Inline press") || d.marketStock!=462 || d.marketDabs!=420 || d.siloBud!=798)throw new System.Exception("Pipe flow");
click("Buy market upgrade");
if(d.vibes!=0 || d.marketTier!=4)throw new System.Exception("Press price");
for(int i=0;i<21;i++)tick(1);
if(!GameObject.Find("Inline press") || d.marketDabs!=840 || d.marketStock!=840 || d.exchangeBud!=840 || d.siloGold!=1 || d.siloBud!=0)throw new System.Exception("Shelf balance");
d.siloBud=1;tick(1);
if(d.siloBud!=1 || d.exchangeBud!=840)throw new System.Exception("Overflow");
d.siloBud=0;d.marketStock-=10;tick(1);
if(d.marketStock!=830 || d.siloGold!=1)throw new System.Exception("Starved");
var saved=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d));
if(saved.exchangeBud!=840 || saved.marketTier!=4)throw new System.Exception("Save");
click("Leave market");
g.SetPaused(true);
SiloFleet.Collect(g);
if(d.bud!=2 || d.goldenBud!=1 || d.exchangeBud!=838)throw new System.Exception("Pickup");
SiloFleet.Collect(g);
if(d.exchangeBud!=838 || d.bud!=2 || d.siloBud!=0)throw new System.Exception("Full crate");
g.SetPaused(false);
try
{
    var update=m.GetType().GetMethod("Update",f);
    update.Invoke(m,null);
    m.GetType().GetField("timer",f).SetValue(m,14.1f);
    update.Invoke(m,null);
    if(d.marketEarnings!=2730 || d.marketStock!=620 || d.marketDabs!=630)
        throw new System.Exception("Bulk sale "+d.marketEarnings);
}
finally{g.SetPaused(true);}
new {d.marketEarnings,d.marketTier,d.marketStock,d.marketDabs,d.exchangeBud,d.goldenBud}
