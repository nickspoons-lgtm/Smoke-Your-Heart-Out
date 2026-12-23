using UnityEngine;
using SmokeYourHeartOut;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || d.marketOwned || g.Player.enabled)throw new System.Exception("Fresh paused preview required");
var market=Object.FindFirstObjectByType<BackMarket>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var type=market.GetType();
var bud=(Transform[])type.GetField("houseReserve",flags).GetValue(market);
var dabs=(Transform[])type.GetField("localGrowers",flags).GetValue(market);
if(bud.Length!=40 || dabs.Length!=40 ||
    bud.Any(t=>t.parent.name!="HOUSE RESERVE" || t.name!="Bud") ||
    dabs.Any(t=>t.parent.name!="LOCAL GROWERS" || t.name!="Amber dabs"))
    throw new System.Exception("Wrong shelf or product");
System.Action<int,int> check=(b,a)=>{
    type.GetMethod("Update",flags).Invoke(market,null);
    int nb=bud.Count(t=>t.gameObject.activeInHierarchy);
    int na=dabs.Count(t=>t.gameObject.activeInHierarchy);
    if(nb!=b || na!=a)throw new System.Exception("Unexpected jars "+nb+"/"+na+" expected "+b+"/"+a);
};
g.Player.transform.position=new Vector3(-36,.08f,-61);
g.SetPaused(false);
try
{
    d.vibes=84000;
    BackMarket.Use(g);
    check(0,0);
    BackMarket.Restock(g);
    check(40,0);
    d.vibes=126000;
    BackMarket.Use(g);
    check(20,0);
    d.marketReserve=420;
    BackMarket.Restock(g,true);
    check(20,20);
    type.GetField("timer",flags).SetValue(market,14.1f);
    check(15,15);
    if(d.marketEarnings!=1365 || d.marketStock!=315 || d.marketDabs!=315)
        throw new System.Exception("Sale");
    d.marketStock=0;d.marketDabs=840;
    check(0,40);
    d.marketStock=420;d.marketDabs=420;
    check(20,20);
}
finally { g.SetPaused(true); }
new {d.marketStock,d.marketDabs,d.marketEarnings}
