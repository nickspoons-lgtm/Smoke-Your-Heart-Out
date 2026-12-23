using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled || g.Data.harvested!=0)throw new System.Exception("Fresh preview only");
var field=Object.FindFirstObjectByType<MillionPlantFieldRenderer>();
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var method=field.GetType().GetMethod("CenteredPlant",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
int target=2000*108+1000;
var root=(Vector3)grid[target];
for(int j=-22;j<=22;j++)
for(int i=-22;i<=22;i++)if(i!=0 || j!=0)g.World.MarkHarvested(target+2000*j+i);
int checks=0;
foreach(int tier in new[]{0,1,4,5,8})
for(int reach=0;reach<=5;reach++)
foreach(float height in new[]{1.5f,2.65f})
foreach(float angle in new[]{0f,39f,91f,168f,279f})
foreach(float offset in new[]{-.01f,.01f})
{
    g.Data.harvesting=tier;g.Data.reach=reach;
    var eye=root+Vector3.up*height-Quaternion.Euler(0,angle,0)*Vector3.forward*(g.HandReach+offset);
    var forward=(root+Vector3.up*.43f-eye).normalized;
    int id=(int)method.Invoke(field,new object[]{eye,forward,g.HandReach,tier});
    if(id!=(offset<0?target:-1))throw new System.Exception($"Range mismatch {tier} {reach} {height} {angle} {offset} {id}");
    checks++;
}
checks
