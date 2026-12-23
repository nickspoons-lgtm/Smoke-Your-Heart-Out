if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
var method=typeof(SmokeYourHeartOut.MillionPlantFieldRenderer).GetMethod("MeshReach",flags);
var reach=(System.Func<int,float>)method.CreateDelegate(typeof(System.Func<int,float>));
var bins=new int[256];
double squared=0;
int total=SmokeYourHeartOut.MillionPlantFieldRenderer.TotalPlants;
for(int i=0;i<total;i++)
{
    float radius=reach(i);
    if(radius<28 || radius>53)throw new System.Exception("Reach out of bounds");
    bins[UnityEngine.Mathf.RoundToInt((53-radius)*255/25)]++;
    squared+=radius*radius;
}
foreach(int n in bins)if(n<150000 || n>180000)throw new System.Exception("Uneven switch density");
var field=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.MillionPlantFieldRenderer>();
var instance=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
int actual=(int)field.GetType().GetField("_standingNormal",instance).GetValue(field)+(int)field.GetType().GetField("_standingGold",instance).GetValue(field);
var eye=UnityEngine.Camera.main.transform.position;
var planes=(UnityEngine.Plane[])field.GetType().GetField("_planes",instance).GetValue(field);
var bounds=((UnityEngine.Mesh)field.GetType().GetField("_mesh",instance).GetValue(field)).bounds;
bounds.Expand(.24f);
var offset=bounds.center;
int oldCount=0,newCount=0;
var roots=(SmokeYourHeartOut.MillionPlantFieldRenderer.PlantGrid)field.GetType().GetField("_plantData",instance).GetValue(field);
for(int i=0;i<roots.Length;i++)
{
    if(roots[i].w<=0)continue;
    var v=roots[i];
    float dist=(v.x-eye.x)*(v.x-eye.x)+(v.z-eye.z)*(v.z-eye.z);
    if(dist>53*53)continue;
    bounds.center=offset+(UnityEngine.Vector3)v;
    if(!UnityEngine.GeometryUtility.TestPlanesAABB(planes,bounds))continue;
    float previous=44-(unchecked((uint)i*2654435761u)>>24)*(6f/255f);
    if(dist<=previous*previous)oldCount++;
    if(dist<=reach(i)*reach(i))newCount++;
}
if(newCount!=actual)throw new System.Exception("Visible set mismatch "+actual+" vs "+newCount);
new {total,oldCount,newCount,actual,meanSquaredReach=squared/total}
