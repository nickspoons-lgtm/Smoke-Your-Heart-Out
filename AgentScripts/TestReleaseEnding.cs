// Run in an isolated Unity solo preview with player movement disabled.
using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;
if(FarmCoop.Enabled)throw new System.Exception();
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var t=typeof(GameManager);
void Check(bool ok,string label){if(!ok)throw new System.Exception(label);}
var active=t.GetProperty("RaidActive");
void Next(){
    Check(g.RaidActive && d.smoked==GameData.Goal && !g.Smoke(),"raid");
    g.World.StopAllCoroutines();
    active.SetValue(g,false);
    d.smoked=GameData.Goal-17;d.personalSmoked=0;d.vibes=0;
}
d.bud=1;Check(g.Roll() && d.joints==1 && g.Smoke() && d.vibes==1,"starter");
d.bong=1;d.selectedSmokeTool=1;d.bud=4;Check(g.Smoke() && d.bud==1 && d.vibes==4,"base bong");
d.smoked=GameData.Goal-10001;
t.GetMethod("CreditProgress",f).Invoke(g,new object[]{1,"farm",true});
Check(!g.RaidActive,"early");
t.GetMethod("CreditProgress",f).Invoke(g,new object[]{10000,"farm",true});
Next();
t.GetMethod("CreditSale",f).Invoke(g,new object[]{23});
Check(d.marketSold==23 && d.personalSmoked==0,"shop");
Next();
d.largeBong=5;d.bud=420;
Check(g.Smoke() && d.bud==403 && d.vibes==17 && d.personalSmoked==17,"large bong");
Next();
d.largeRig=4;d.selectedSmokeTool=2;d.concentrate=3000;
Check(g.Smoke() && d.vibes==51 && d.personalSmoked==17 && d.concentrate==2983,"rig");
Next();
d.selectedSmokeTool=0;d.goldenJoints=1;
Check(g.Smoke() && d.goldenJoints==0 && d.vibes==100000 && d.personalSmoked==17,"gold");
Next();
d.lungs=10;d.joints=1680;d.smoked=GameData.Goal-1680;
Check(g.Smoke() && g.RaidActive && d.joints==0 && d.vibes==1680 && d.smoked==GameData.Goal,"joint");
(d.smoked,d.personalSmoked,d.joints,d.vibes,g.RaidActive)
