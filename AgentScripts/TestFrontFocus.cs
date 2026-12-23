using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled || g.Data.harvested!=0)throw new System.Exception("Fresh preview only");
var p=g.Player;
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var field=Object.FindFirstObjectByType<MillionPlantFieldRenderer>();
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var focus=field.GetType().GetMethod("PreviewCut",flags);
var controller=p.GetComponent<CharacterController>();
g.Data.harvestCrate=6;
int checks=0,row=0;
p.transform.rotation=Quaternion.identity;
g.SetPaused(false);
try
{
    foreach(int tier in new[]{0,1,4,5,8})
    foreach(float offset in new[]{-.37f,.37f})
    foreach(float gap in new[]{.14f,.38f,.91f,1.6f})
    {
        row+=13;
        int id=row*FarmWorld.PlantsPerRow+1057;
        var root=(Vector3)grid[id];
        // Beyond one row, the plant in front of the requested root is closer.
        if(gap>1.02f){id-=FarmWorld.PlantsPerRow;}
        var expected=(Vector3)grid[id];
        g.Data.harvesting=tier;
        controller.enabled=false;
        p.transform.position=root+new Vector3(offset,-.11f,-gap);
        controller.enabled=true;
        Physics.SyncTransforms();
        foreach(float pitch in new[]{-7f,0f,15f,35f,60f,78f})
        {
            p.View.localRotation=Quaternion.Euler(pitch,0,0);
            focus.Invoke(field,null);
            var mark=Shader.GetGlobalVector("_CutFocus");
            if(mark.w!=1 || Vector3.Distance((Vector3)mark,expected)>.01f)
                throw new System.Exception($"Lost plant {tier} {gap} {pitch}, {expected} vs {mark}");
            checks++;
        }
        int before=g.Data.harvested;
        g.Data.clipperSpeed=before%6;
        p.GetType().GetMethod("BeginHarvest",flags).Invoke(p,new object[]{g});
        float delay=(float)p.GetType().GetField("_actionCooldown",flags).GetValue(p);
        if(!Mathf.Approximately(delay,GameManager.CutInterval(tier,g.Data.clipperSpeed)))
            throw new System.Exception("Wrong cut interval");
        if(!g.World.IsHarvested(id) || g.Data.harvested-before>GameManager.SweepLimit(tier))
            throw new System.Exception("Highlight and cut differ at "+id);
    }
}
finally {controller.enabled=false;g.SetPaused(true);}
new {checks,swings=row/13}
