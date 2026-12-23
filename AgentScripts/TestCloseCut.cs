using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled || g.Data.harvested!=0)throw new System.Exception("Fresh preview only");
var field=Object.FindFirstObjectByType<MillionPlantFieldRenderer>();
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var method=field.GetType().GetMethod("AimPlant",flags);
int id=2000*80+1057;
var root=(Vector3)grid[id];
int attempts=0,correct=0;
foreach(float z in new[]{.12f,.28f,.48f,.71f,.96f})
foreach(float x in new[]{-.40f,-.37f,-.28f,-.16f,0,.16f,.28f,.37f,.40f})
foreach(float pitch in new[]{0f,8f,24f,46f})
{
    var eye=root+new Vector3(x,1.55f,-z);
    Vector3 dir=Quaternion.Euler(pitch,0,0)*Vector3.forward;
    int hit=(int)method.Invoke(field,new object[]{eye,dir,5f});
    if(hit==id)correct++;
    attempts++;
}
if(correct<attempts)throw new System.Exception($"Close targeting {correct}/{attempts}");
// Passing the stalk should immediately hand focus to the next row.
foreach(float z in new[]{.03f,.15f,.3f})
{
    var eye=root+new Vector3(.04f,1.55f,z);
    int hit=(int)method.Invoke(field,new object[]{eye,Vector3.forward,5f});
    if(hit!=id+2000)throw new System.Exception("Target behind camera "+hit);
}
var p=g.Player;
p.transform.position=root+new Vector3(.24f,1.55f,-.31f)-p.View.localPosition;
p.View.forward=Vector3.forward;
var controller=p.GetComponent<CharacterController>();
controller.enabled=true;
try
{
    g.SetPaused(false);
    try
    {
        field.GetType().GetMethod("PreviewCut",flags).Invoke(field,null);
        Vector4 focus=Shader.GetGlobalVector("_CutFocus");
        if(focus.w!=1 || Vector3.Distance((Vector3)focus,root)>.01f)throw new System.Exception("Highlight mismatch "+focus);
    }
    finally {g.SetPaused(true);}
    if(!g.HarvestNearest() || !g.World.IsHarvested(id))throw new System.Exception("Cut through foliage");
    if(!g.HarvestNearest() || !g.World.IsHarvested(id+2000))throw new System.Exception("Next plant");
    p.transform.position=root+new Vector3(.08f,1.55f,2.04f)-p.View.localPosition;
    p.View.forward=Quaternion.Euler(82,0,0)*Vector3.forward;
    if(!g.HarvestNearest() || !g.World.IsHarvested(id+4000))throw new System.Exception("Looking down");
}
finally {controller.enabled=false;}
new {correct,attempts,g.Data.harvested}
