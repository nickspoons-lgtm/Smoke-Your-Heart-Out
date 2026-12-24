using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var m=g.World.GetComponent<BackMarket>();var f=(System.Reflection.BindingFlags)36;var t=typeof(BackMarket);if(!g.HUD.MarketOpen || d.marketing!=0)throw new System.Exception("Run TestMarketCatalog first");
d.vibes=500000;d.customerWait=75;
foreach(int seconds in new[]{50,30,16,6}){
GameObject.Find("Marketing").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
if(Mathf.Abs(d.customerWait-seconds)>.02f)throw new System.Exception("Wait limit "+d.customerWait);}
GameObject.Find("Leave market").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
d.marketStock=210;d.marketDabs=100;d.shopBud=new StrainLot{violet=180,red=30};d.shopDabs=new StrainLot{orange=100};int before=d.smoked;
t.GetMethod("Advance",f).Invoke(m,new object[]{g,0,15f});
if(d.smoked!=before+210 || d.marketStock!=0 || d.marketDabs!=100)throw new System.Exception("Sale "+d.smoked+" "+d.marketStock+" "+d.marketDabs);
d.goldenJoints=1;g.SelectSmokeTool(SmokeTool.Joint);
if(!g.Smoke() || d.smoked!=before+211 || d.goldenJoints!=0)throw new System.Exception("Golden");
"PASS four marketing tiers, high value first sale, 210 sold + 1 smoked"
