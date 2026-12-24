using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Pause preview first");
var market=Object.FindFirstObjectByType<BackMarket>();
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var type=market.GetType();
System.Action<float> tick=t=>type.GetMethod("Visit",f).Invoke(market,new object[]{g,t});
System.Func<int> count=()=>(int)type.GetField("visitors",f).GetValue(market);
type.GetMethod("ResetVisit",f).Invoke(market,null);
d.marketOwned=true;d.marketStock=419;d.marketDabs=0;d.customerWait=0;
tick(0);
if(count()!=1)throw new System.Exception("Small shop");
tick(14);tick(25);
if(count()!=0 || d.marketStock!=209)throw new System.Exception("Solo");
d.marketStock=210;d.marketDabs=210;d.customerWait=0;
int before=d.vibes,progress=d.smoked;
tick(14.1f);
var walkers=(Transform[])type.GetField("walkers",f).GetValue(market);
var trucks=(OrchardTruck[])type.GetField("trucks",f).GetValue(market);
if(trucks[0].transform.position.z>-50 || trucks[1].transform.position.z>-50)throw new System.Exception("Parking");
if(count()!=2 || !walkers[0].gameObject.activeSelf || !walkers[1].gameObject.activeSelf ||
   Vector3.Distance(walkers[0].position,walkers[1].position)<.8f || d.vibes-before!=1365)
    throw new System.Exception("First checkout");
// Second customer is staggered by 4.3 seconds to let the other truck park.
tick(4f);
if(d.vibes-before!=1365)throw new System.Exception("Second customer paid early");
tick(.3f);
if(d.smoked-progress!=420 || d.vibes-before!=2730 || d.marketStock!=0 || d.marketDabs!=0)throw new System.Exception("Double checkout");
tick(23);
if(count()!=0 || d.customerWait<1 || d.customerWait>90)throw new System.Exception("Departure");
new {income=d.vibes-before,d.customerWait}
