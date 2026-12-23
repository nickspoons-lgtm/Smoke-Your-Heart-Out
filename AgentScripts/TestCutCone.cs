using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.harvested!=0)throw new System.Exception("Fresh preview only");
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var p=g.Player;
d.harvestCrate=8;
p.transform.position=new Vector3(0,0,35);
p.View.forward=new Vector3(0,-.28f,1).normalized;
if(!g.HarvestNearest() || d.harvested!=1)throw new System.Exception("Shears in gap");
var counts=new System.Collections.Generic.List<int>();
for(int tier=1;tier<=8;tier++)
for(int reach=0;reach<=5;reach++)
{
    int row=50+(6*tier+reach)*30;
    d.harvesting=tier;
    d.reach=reach;
    p.transform.position=new Vector3(.02f,0,FarmWorld.RowStart+row*1.02f+.133f);
    p.View.forward=new Vector3(0,-.26f,1).normalized;
    int before=d.harvested;
    if(!g.HarvestNearest())throw new System.Exception("Miss at tier "+tier);
    int candidates=0;
    float arc=GameManager.SweepDegrees(tier)*.5f;
    float width=(g.HandReach-1f-GameManager.ReachBonus(reach))*Mathf.Sin(arc*Mathf.Deg2Rad);
    for(int j=-12;j<=12;j++)
    for(int k=-12;k<=12;k++)
    {
        int id=(row+j)*FarmWorld.PlantsPerRow+FarmWorld.PlantsPerRow/2+k;
        var delta=(Vector3)grid[id]-p.View.position;
        delta.y=0;
        bool inside=delta.magnitude<=g.HandReach && delta.z>0 && (Vector3.Angle(Vector3.forward,delta)<=arc || Mathf.Abs(delta.x)<=.68f) && Mathf.Abs(delta.x)<=width;
        if(inside)candidates++;
        if(!inside && g.World.IsHarvested(id))throw new System.Exception("Outside arc "+tier+" "+delta);
    }
    int actual=d.harvested-before;
    if(actual!=Mathf.Min(candidates,GameManager.SweepLimit(tier)))throw new System.Exception("Unexpected count "+tier+" "+actual);
    if(reach==0)counts.Add(actual);
    else if(counts[tier-1]!=actual)throw new System.Exception($"Reach increased yield {tier} {counts[tier-1]} to {actual}");
}
p.transform.position=new Vector3(0,0,1900);
d.bud=g.HarvestCapacity-1;d.goldenBud=0;
if(!g.HarvestNearest() || d.bud+d.goldenBud!=g.HarvestCapacity || g.HarvestNearest())throw new System.Exception("Crate limit");
string.Join(", ",counts)
