using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled || g.Data.harvested!=0)throw new System.Exception("Fresh preview only");
var field=Object.FindFirstObjectByType<MillionPlantFieldRenderer>();
var grid=new MillionPlantFieldRenderer.PlantGrid(g.World);
var method=field.GetType().GetMethod("AimPlant",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
int checks=0;
for(int tier=0;tier<=5;tier++)
{
    g.Data.reach=tier;
    int target=3057+6000*(100+tier*50);
    var root=(Vector3)grid[target];
    for(int r=-20;r<3;r++)
    for(int c=-21;c<=21;c++)
        if(c!=0 || (r!=0 && r!=1))g.World.MarkHarvested(target+r*6000+c);
    foreach(float offset in new[]{-.13f,.13f,-.22f,.22f})
    {
        float z=g.HandReach-1.65f;
        var eye=root+new Vector3(offset*(1+z/1.02f),1.52f,-z);
        // Aim directly at the second stalk, clipping the nearer one only
        // for the smaller offset. Both stalks are inside the reach limit.
        if(Vector3.Distance(eye,(Vector3)grid[target+6000]+Vector3.up*.95f)>g.HandReach)
            throw new System.Exception("Test setup exceeded reach");
        Vector3 dir=((Vector3)grid[target+6000]+Vector3.up*.95f-eye).normalized;
        int expected=Mathf.Abs(offset)<.14f?target:target+6000;
        int hit=(int)method.Invoke(field,new object[]{eye,dir,g.HandReach});
        if(hit!=expected)throw new System.Exception($"Tier {tier} offset {offset} expected {expected} got {hit}");
        if((int)method.Invoke(field,new object[]{eye,dir,z-.01f})!=-1)throw new System.Exception("Reach leak");
        checks+=2;
    }
}
checks
