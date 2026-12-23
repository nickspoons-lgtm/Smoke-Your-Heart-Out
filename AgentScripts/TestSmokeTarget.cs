if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.Started || g.RaidActive || d.smoked!=0)throw new System.Exception("Start a fresh preview");
d.harvested=4200000;
d.smoked=4199994;
d.bong=d.rig=1;
d.bud=3;
d.joints=2;
d.concentrate=1;
d.goldenJoints=0;
d.lungs=0;
g.SelectSmokeTool(SmokeYourHeartOut.SmokeTool.Bong);
if(!g.Smoke() || d.smoked!=4199997)throw new System.Exception("Bong");
if(!g.Dab() || d.smoked!=4199998)throw new System.Exception("Rig");
g.SelectSmokeTool(SmokeYourHeartOut.SmokeTool.Joint);
if(!g.Smoke() || d.smoked!=4199999 || g.RaidActive)throw new System.Exception("Penultimate");
if(!g.Smoke() || !g.RaidActive || d.joints!=1)throw new System.Exception("Final");
g.RaidWarning
