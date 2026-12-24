using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || !d.marketOwned)throw new System.Exception("Run TestMarketCatalog first");
var market=Object.FindFirstObjectByType<BackMarket>();
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var type=market.GetType();
var visit=type.GetMethod("Visit",flags);
var count=type.GetField("visitors",flags);
System.Action<float> tick=t=>visit.Invoke(market,new object[]{g,t});
var waits=new System.Collections.Generic.HashSet<float>();
type.GetMethod("ResetVisit",flags).Invoke(market,null);
d.customerWait=0;d.marketing=0;d.marketDabs=420;d.marketStock=420;
tick(0);
if((int)count.GetValue(market)==0)throw new System.Exception("First customer");
for(int i=0;i<30;i++)
{
    d.marketDabs=420;d.marketStock=420;
    tick(42);
    d.marketDabs=420;d.marketStock=420;
    float wait=d.customerWait;
    if((int)count.GetValue(market)!=0 || wait<1 || wait>75)throw new System.Exception("Invalid delay "+wait);
    waits.Add(wait);
    if(i==0)
    {
        var save=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d));
        if(save.customerWait!=wait)throw new System.Exception("Save");
        type.GetMethod("Update",flags).Invoke(market,null);
        if(d.customerWait!=wait)throw new System.Exception("Pause");
    }
    tick(wait-.5f);
    if((int)count.GetValue(market)!=0)throw new System.Exception("Arrived early");
    tick(.5f);
    if((int)count.GetValue(market)==0 || d.customerWait!=0)throw new System.Exception("Late");
}
tick(42);
d.marketDabs=d.marketStock=0;
tick(601);
if((int)count.GetValue(market)!=0 || waits.Count<2)throw new System.Exception("Stock or randomization");
new {trials=30,unique=waits.Count}
