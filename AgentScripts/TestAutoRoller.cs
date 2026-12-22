if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.HUD.ShopOpen || !g.AtBarn || d.autoRoller!=0)throw new System.Exception("Use counter");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var buttons=(UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD);
var tick=g.GetType().GetMethod("AdvanceRoller",flags);
System.Action<float> advance=t=>tick.Invoke(g,new object[]{t});
d.vibes=100000;
d.bud=4;
buttons[13].onClick.Invoke();
if(d.autoRoller!=1 || d.vibes!=99940)throw new System.Exception("Purchase");
advance(5.9f);
if(d.bud!=4)throw new System.Exception("Rolled early");
advance(.11f);
if(d.bud!=3 || d.joints!=1)throw new System.Exception("First roll");
g.ToggleRoller();advance(7);
if(d.bud!=3)throw new System.Exception("Roller off");
g.ToggleRoller();
float rate=0;
for(int level=1;level<=8;level++)
{
    if(level>1)buttons[13].onClick.Invoke();
    float speed=SmokeYourHeartOut.GameManager.AutoBatch(level)/SmokeYourHeartOut.GameManager.AutoInterval(level);
    if(d.autoRoller!=level || speed<=rate)throw new System.Exception("Progression");
    rate=speed;
}
d.goldenBud=1;
d.joints=3;
advance(.36f);
if(d.goldenJoints!=1 || d.bud!=3 || d.goldenBud!=0)throw new System.Exception("Last free slot");
advance(.36f);
if(d.bud!=3)throw new System.Exception("Case full");
d.jointCase=d.harvestCrate=8;
d.bud=5000;
advance(.36f);
if(d.joints!=2051 || d.bud!=2952 || buttons[13].interactable)throw new System.Exception("Final batch");
var result=new {d.autoRoller,rate,d.joints};
d.bud=d.joints=d.goldenJoints=d.autoRoller=d.harvestCrate=d.jointCase=0;
result
