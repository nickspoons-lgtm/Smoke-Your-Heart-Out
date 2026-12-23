if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Pause isolated preview and lock camera first");
var d=g.Data;
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var gather=g.GetType().GetMethod("Gather",flags);
var field=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.MillionPlantFieldRenderer>();
var roots=(SmokeYourHeartOut.MillionPlantFieldRenderer.PlantGrid)field.GetType().GetField("_plantData",flags).GetValue(field);
if(roots.Length!=42000000 || SmokeYourHeartOut.GameData.Goal!=42000000)throw new System.Exception("Goal mismatch");
d.harvestCrate=6;
foreach(int index in new[]{0,5999,41994000,41999999})
{
    var root=(UnityEngine.Vector3)roots[index];
    if(!UnityEngine.Physics.Raycast(root+UnityEngine.Vector3.up*2,UnityEngine.Vector3.down,3))throw new System.Exception("Missing ground");
    if((int)gather.Invoke(g,new object[]{root,.31f,1,UnityEngine.Vector3.zero,0})!=1 || !g.World.IsHarvested(index))
        throw new System.Exception("Could not cut "+index);
}
var copy=new UnityEngine.GameObject("Save round trip").AddComponent<SmokeYourHeartOut.FarmWorld>();
var restore=copy.GetType().GetMethod("LoadHarvestState",flags);
string previous=d.harvestedField;
int migrated=0;
try
{
    byte[] old=new byte[125000];
    for(int i=0;i<old.Length;i++)old[i]=(byte)((i*19+33)&255);
    d.harvestedField=System.Convert.ToBase64String(old);
    restore.Invoke(copy,new object[]{0});
    for(int i=0;i<1000000;i++)
    {
        bool cut=(old[i>>3]&(1<<(i&7)))!=0;
        int plot=i/1000*6000+i%1000+2500;
        if(copy.IsHarvested(plot)!=cut)throw new System.Exception("Legacy position "+i);
        if(cut)migrated++;
    }
    var previousField=new byte[525000];
    previousField[0]=1;previousField[previousField.Length-1]=128;
    d.harvestedField=System.Convert.ToBase64String(previousField);
    restore.Invoke(copy,new object[]{0});
    if(!copy.IsHarvested(2000) || !copy.IsHarvested(2099*6000+3999) || copy.IsHarvested(0))
        throw new System.Exception("4.2M save migration");
    d.harvestedField=g.World.ExportHarvestState();
    restore.Invoke(copy,new object[]{d.harvested});
    if(copy.ExportHarvestState()!=d.harvestedField || !copy.IsHarvested(41999999)) throw new System.Exception("Save mismatch");
}
finally {d.harvestedField=previous; UnityEngine.Object.Destroy(copy.gameObject);}
new {plots=roots.Length,corners=4,migrated,roundTrip=true}
