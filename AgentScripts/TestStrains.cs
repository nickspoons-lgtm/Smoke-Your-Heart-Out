using UnityEngine;
using SmokeYourHeartOut;
using Field=SmokeYourHeartOut.MillionPlantFieldRenderer;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.harvested!=0)throw new System.Exception("Fresh paused farm required");
var grid=new Field.PlantGrid(g.World);
var p=g.Player;
d.harvestCrate=5;
p.transform.rotation=Quaternion.identity;
p.View.localRotation=Quaternion.identity;
int checks=0,total=0;
int stage=0;
foreach(int percent in new[]{0,5,30,60,85})
{
    d.smoked=GameData.Goal*percent/100;
    if(Field.StrainSeason(d.smoked)!=stage || (percent>0 && Field.StrainSeason(d.smoked-1)!=stage-1))throw new System.Exception("Threshold");
    int mask=0;
    for(int i=0;i<17;i++)
    {
        int id=(stage*20+11)*FarmWorld.PlantsPerRow+1025+i*5;
        int grade=Field.Strain(id,stage);
        mask|=1<<grade;
        p.transform.position=(Vector3)grid[id]+new Vector3(0,-.11f,-.72f);
        if(!g.HarvestNearest() || !g.World.IsHarvested(id) || d.vibes!=(total+=grade))throw new System.Exception("Harvest "+id);
        checks++;
    }
    if(mask!=new[]{1,3,7,14,12}[stage])throw new System.Exception("Distribution "+stage+" "+mask);
    if(Field.Strain(FarmWorld.OriginalPlot(87341),stage)!=0)throw new System.Exception("Golden");
    stage++;
}
new {checks,d.bud,d.vibes,stage}
