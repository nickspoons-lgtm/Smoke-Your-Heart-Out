if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.smoked!=0 || d.rig!=0 || d.bong!=0)throw new System.Exception("Fresh preview");
g.CycleSmokeTool(1);
if(d.selectedSmokeTool!=0)throw new System.Exception("Locked equipment");
d.rig=1;d.concentrate=2;
g.CycleSmokeTool(1);
if(d.selectedSmokeTool!=2 || !g.Smoke() || d.concentrate!=0)throw new System.Exception("Rig");
d.bong=1;d.bud=3;
g.CycleSmokeTool(-1);
if(d.selectedSmokeTool!=1 || !g.Smoke() || d.bud!=0)throw new System.Exception("Bong");
d.joints=2;
g.CycleSmokeTool(-1);
if(d.selectedSmokeTool!=0 || !g.Smoke() || d.joints!=1)throw new System.Exception("Joint");
g.CycleSmokeTool(-1);
if(d.selectedSmokeTool!=2)throw new System.Exception("Wrap");
int cash=d.vibes;
d.tobacco=1;
if(!g.UseTobacco() || g.UseTobacco() || d.tobacco!=0 || d.joints!=1 || d.vibes!=cash || d.smoked!=6 || d.personalSmoked!=6)
    throw new System.Exception("Tobacco accounting");
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var p=g.Player;
var t=p.GetType();
var mesh=(UnityEngine.MeshFilter)t.GetField("_wrapper",f).GetValue(p);
if(mesh.sharedMesh.name!="Leaf wrapped blunt")throw new System.Exception(mesh.sharedMesh.name);
t.GetField("_smokeAnimation",f).SetValue(p,1.02f);
t.GetMethod("UpdateHandAnimation",f).Invoke(p,null);
"Wheel selection, locked skips, wrap, three devices, separate tobacco and both totals passed"
