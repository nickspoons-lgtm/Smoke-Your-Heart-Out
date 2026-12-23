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
var car=type.GetField("car",flags);
System.Action<float> tick=t=>visit.Invoke(market,new object[]{g,t});
var waits=new System.Collections.Generic.HashSet<float>();
d.marketDabs=420;d.marketStock=420;
tick(0);
if(car.GetValue(market)==null)throw new System.Exception("First customer");
for(int i=0;i<30;i++)
{
    tick(38);
    float wait=d.customerWait;
    if(car.GetValue(market)!=null || wait<1 || wait>600)throw new System.Exception("Invalid delay "+wait);
    waits.Add(wait);
    if(i==0)
    {
        var save=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d));
        if(save.customerWait!=wait)throw new System.Exception("Save");
        type.GetMethod("Update",flags).Invoke(market,null);
        if(d.customerWait!=wait)throw new System.Exception("Pause");
    }
    tick(wait-.5f);
    if(car.GetValue(market)!=null)throw new System.Exception("Arrived early");
    tick(.5f);
    if(car.GetValue(market)==null || d.customerWait!=0)throw new System.Exception("Late");
}
tick(38);
d.marketDabs=d.marketStock=0;
tick(601);
if(car.GetValue(market)!=null || waits.Count<2)throw new System.Exception("Stock or randomization");
new {trials=30,unique=waits.Count}
