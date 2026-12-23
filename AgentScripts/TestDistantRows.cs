if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("isolated preview only");
var g=SmokeYourHeartOut.GameManager.Instance;var d=g.Data;
if(!g.Paused || d.harvested!=0 || g.Player.enabled)throw new System.Exception("Needs empty test farm and locked camera");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var m=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.MillionPlantFieldRenderer>();
var dist=m.GetType().GetField("_distance",flags).GetValue(m);
var gather=g.GetType().GetMethod("Gather",flags);
d.harvestCrate=6;
for(int i=0;i<6;i++)
{
  var pos=new UnityEngine.Vector3(0,0,61+i*10);
  var args=new object[]{pos,7.4f,224,UnityEngine.Vector3.zero,0};
  gather.Invoke(g,args);
}
var goldPos=new UnityEngine.Vector3(-.44f,0,508.63f);
gather.Invoke(g,new object[]{goldPos,.55f,1,UnityEngine.Vector3.zero,0});
var bits=(uint[])dist.GetType().GetField("alive",flags).GetValue(dist);
var occupancy=(int[])dist.GetType().GetField("occupied",flags).GetValue(dist);
var plants=(SmokeYourHeartOut.MillionPlantFieldRenderer.PlantGrid)m.GetType().GetField("_plantData",flags).GetValue(m);
int standing=0,byTile=0;
foreach(int amount in occupancy)byTile+=amount;
for(int i=0;i<plants.Length;i++)
{
    bool present=(bits[i>>5]&(1u<<(i&31)))!=0;
    if(present == g.World.IsHarvested(i) || present!=(plants[i].w>0)) throw new System.Exception("Mismatch at "+i);
    if(present)standing++;
}
if(standing+d.harvested!=42000000 || standing!=byTile || d.goldenBud!=1 || d.harvested<700)throw new System.Exception("Inventory mismatch");
g.Notify();
new {standing,byTile,d.harvested,d.goldenBud}
