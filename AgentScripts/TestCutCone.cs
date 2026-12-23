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
{
    int row=120+tier*92;
    d.harvesting=tier;
    d.reach=tier==8?5:0;
    p.transform.position=new Vector3(.02f,0,FarmWorld.RowStart+row*1.02f+.133f);
    p.View.forward=new Vector3(0,-.26f,1).normalized;
    int before=d.harvested;
    if(!g.HarvestNearest())throw new System.Exception("Miss at tier "+tier);
    int expected=0;
    for(int j=-32;j<=32;j++)
    for(int k=-36;k<=36;k++)
    {
        int id=(row+j)*FarmWorld.PlantsPerRow+3000+k;
        var delta=(Vector3)grid[id]-p.View.position;
        delta.y=0;
        bool inside=delta.magnitude<=g.HandReach && Vector3.Angle(Vector3.forward,delta)<=GameManager.SweepDegrees(tier)*.5f;
        if(inside)expected++;
        if(inside!=g.World.IsHarvested(id))throw new System.Exception("Mismatch "+tier+" "+delta);
    }
    if(expected!=d.harvested-before || expected<=1)throw new System.Exception("Unexpected count "+tier);
    counts.Add(expected);
}
p.transform.position=new Vector3(0,0,1032);
d.bud=g.HarvestCapacity-1;d.goldenBud=0;
if(!g.HarvestNearest() || d.bud+d.goldenBud!=g.HarvestCapacity || g.HarvestNearest())throw new System.Exception("Crate limit");
string.Join(", ",counts)
