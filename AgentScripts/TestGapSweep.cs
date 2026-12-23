using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.harvested!=0)throw new System.Exception("Fresh preview only");
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var p=g.Player;
var field=Object.FindFirstObjectByType<MillionPlantFieldRenderer>();
var focus=field.GetType().GetMethod("PreviewCut",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
d.harvestCrate=7;
int checks=0;
p.transform.rotation=Quaternion.identity;
g.SetPaused(false);
try
{
    for(int tier=1;tier<=8;tier++)
    foreach(float offset in new[]{-.16f,0,.16f})
    foreach(float gap in new[]{.14f,.5f,5.9f})
    {
        int row=24+checks*24;
        int right=row*FarmWorld.PlantsPerRow+1000;
        for(int j=-11;j<=11;j++)
        for(int i=-11;i<=11;i++)
            if(j!=0 || (i!=-1 && i!=0))g.World.MarkHarvested(right+j*FarmWorld.PlantsPerRow+i);
        d.harvesting=tier;
        p.transform.position=new Vector3(offset,0,grid[right].z-gap);
        p.View.localRotation=Quaternion.Euler(gap<1?70:5,0,0);
        focus.Invoke(field,null);
        int before=d.harvested;
        if(Shader.GetGlobalVector("_CutFocus").w!=1 || !g.HarvestNearest() ||
           d.harvested-before!=2 || !g.World.IsHarvested(right-1) || !g.World.IsHarvested(right))
            throw new System.Exception($"Gap miss {tier} {gap} {offset}");
        checks++;
    }
    p.View.localRotation=Quaternion.Euler(-75,0,0);
    if(g.HarvestNearest())throw new System.Exception("Sky");
}
finally{g.SetPaused(true);}
new {checks,d.harvested}
