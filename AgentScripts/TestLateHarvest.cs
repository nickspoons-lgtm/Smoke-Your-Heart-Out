if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.harvesting!=8 || d.tractor!=6 || d.smoked!=0)throw new System.Exception("Run TestCounter first");
if(g.HarvestCapacity!=4200000 || g.JointCapacity!=2100000)throw new System.Exception("Storage");
g.Player.transform.position=new UnityEngine.Vector3(124.52f,0,180);
g.Player.View.forward=new UnityEngine.Vector3(0,-.45f,1).normalized;d.reach=2;
if(!g.HarvestNearest() || d.harvested!=472)throw new System.Exception("Actual sweep "+d.harvested);
d.bud=g.HarvestCapacity;
d.goldenBud=d.goldenJoints=0;
for(int i=0;i<500;i++)if(!g.Roll())throw new System.Exception("Roll "+i);
if(g.Roll() || d.joints!=2100000 || d.bud!=2100000)throw new System.Exception("Full case");
g.SelectSmokeTool(SmokeYourHeartOut.SmokeTool.Joint);
if(!g.Smoke() || d.smoked!=2100)throw new System.Exception("Lungs");
g.SelectSmokeTool(SmokeYourHeartOut.SmokeTool.Bong);
if(!g.Smoke() || d.smoked!=4725 || d.bud!=2097375)throw new System.Exception("Bong");
g.Player.transform.position=g.World.PressTable.transform.position+UnityEngine.Vector3.forward*1.48f;
if(!g.Press() || d.concentrate!=4200 || !g.Dab() || d.smoked!=8925)throw new System.Exception("Press and rig");
new {d.harvested,g.HarvestCapacity,g.JointCapacity,d.smoked}
