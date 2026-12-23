using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled || g.Data.harvested!=0)throw new System.Exception("Fresh preview only");
var field=Object.FindFirstObjectByType<MillionPlantFieldRenderer>();
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var method=field.GetType().GetMethod("AimPlant",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
int center=2000*60+1057;
int side=center-2000*2-1;
var eye=(Vector3)grid[center]+new Vector3(-.13f,1.52f,-4);
var view=new Vector3(0,-.17f,1).normalized;
for(int r=-10;r<3;r++)
for(int c=-7;c<=7;c++)
{
    int id=center+r*2000+c;
    if(id!=center && id!=side)g.World.MarkHarvested(id);
}
System.Func<float,int> aim=range=>(int)method.Invoke(field,new object[]{eye,view,range});
if(aim(5)!=center || aim(3)!=side || aim(1)!=-1)throw new System.Exception("Aim or reach");
var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
try
{
    wall.transform.position=eye+new Vector3(0,-.5f,3);
    wall.transform.localScale=new Vector3(1,3,.15f);
    Physics.SyncTransforms();
    if(aim(5)!=side)throw new System.Exception("Wall");
}
finally {wall.SetActive(false);Object.Destroy(wall);}
g.Player.transform.position=eye-g.Player.View.localPosition;
g.Player.View.forward=view;
if(!g.HarvestNearest() || !g.World.IsHarvested(center) || g.World.IsHarvested(side))throw new System.Exception("Cut mismatch");
if(aim(5)!=side || !g.HarvestNearest() || !g.World.IsHarvested(side) || aim(5)!=-1)throw new System.Exception("Gap fallback");
g.Data.harvested
