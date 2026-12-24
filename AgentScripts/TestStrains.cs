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
    foreach(int row in new[]{1,314,315,505,839,840,1020,1469,1470,1660,2099})
    for(int i=0;i<4;i++)
    {
        int id=row*FarmWorld.PlantsPerRow+1000+i*5+stage;
        int grade=Field.Strain(id,stage);
        int ceiling=Mathf.Min(stage,row<315?0:row<840?1:row<1470?2:3);
        if(grade>ceiling || (row==505 || row==1020 || row==1660 || row==2099) && grade!=ceiling)
            throw new System.Exception($"Depth {row} grade {grade}");
        p.transform.position=(Vector3)grid[id]+new Vector3(0,-.11f,-.72f);
        if(!g.HarvestNearest() || !g.World.IsHarvested(id) || d.vibes!=(total+=grade*2))throw new System.Exception("Harvest "+id);
        checks++;
        if(d.bud!=checks || d.harvested!=checks)throw new System.Exception("Extra bud");
    }
    if(Field.Strain(FarmWorld.OriginalPlot(87341),stage)!=0)throw new System.Exception("Golden");
    stage++;
}
new {checks,d.bud,d.vibes,stage}
