using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(Time.deltaTime<=0 || g.Paused || g.Player.enabled || d.fleet!=0)throw new System.Exception("Run unpaused preview with player disabled");
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var fleet=Object.FindFirstObjectByType<SiloFleet>();
var plot=typeof(SiloFleet).GetMethod("Plot",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
System.Func<int,Vector3> point=i=>(Vector3)plot.Invoke(null,new object[]{FarmWorld.OriginalPlot(i)});
d.harvestCrate=8;
var truck=Object.FindFirstObjectByType<OrchardTruck>(FindObjectsInactive.Include);
d.truck=2;
typeof(OrchardTruck).GetField("requested",f).SetValue(truck,true);
typeof(OrchardTruck).GetMethod("Work",f).Invoke(truck,new object[]{g,point(87341)+Vector3.right*2.94f,Quaternion.identity,1f});
if(d.goldenBud!=1)throw new System.Exception("Truck");
foreach(int i in new[]{263197,731006})
{
    var pos=point(i);
    var args=new object[]{pos,1,pos.x<0?-1:1,Vector3.zero,0};
    typeof(GameManager).GetMethod("GatherMachine",f).Invoke(g,args);
    if((int)args[4]!=1)throw new System.Exception("Machine "+i);
}
if(d.goldenBud!=3 || d.siloGold!=0)throw new System.Exception("Inventory");
d.harvestCrate=0;d.goldenBud=0;d.bud=3;
d.fleet=1;d.silo=1;d.EnsureCargo();d.rareLoads[0]=1;d.loads[0]=2;
d.siloBud=120;
g.Player.transform.position=new Vector3(-53,0,-10);
var update=fleet.GetType().GetMethod("Update",f);
g.SetPaused(false);
try
{
    for(int i=0;i<3000 && d.goldenBud==0;i++)update.Invoke(fleet,null);
    if(d.goldenBud!=1 || d.bud!=2 || d.rareLoads[0]!=0 || d.loads[0]!=3 || d.siloGold!=0 || d.siloBud!=120)
        throw new System.Exception("Handoff "+d.goldenBud+" "+d.loads[0]+" "+Time.deltaTime);
}
finally{g.SetPaused(true);}
new {vehicles=3,d.goldenBud,d.bud,cargo=d.loads[0],d.siloGold}
