if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
if (!g.Paused || g.Data.harvested!=0)throw new System.Exception("Needs paused fresh farm");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var m=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.MillionPlantFieldRenderer>();
var p=g.Player;
p.enabled=false;
p.GetComponent<UnityEngine.CharacterController>().enabled=false;
// Row 10 is closer, behind the player. Row 11 is directly ahead.
p.transform.position=new UnityEngine.Vector3(-.44f,0,10.05f);
p.transform.rotation=UnityEngine.Quaternion.identity;
if(!g.HarvestNearest() || !g.World.IsHarvested(SmokeYourHeartOut.FarmWorld.OriginalPlot(11499)) || g.World.IsHarvested(SmokeYourHeartOut.FarmWorld.OriginalPlot(10499)))
    throw new System.Exception("Tool did not cut forward");
var gather=g.GetType().GetMethod("Gather",flags);
var args=new object[]{p.transform.position,3.5f,1,UnityEngine.Vector3.zero,0};
if ((int)gather.Invoke(g,args)!=1 || !g.World.IsHarvested(SmokeYourHeartOut.FarmWorld.OriginalPlot(10499))) throw new System.Exception("Tractor no longer takes nearest");
var folds=(System.ValueTuple<UnityEngine.Vector3,float,bool>[])m.GetType().GetField("_folds",flags).GetValue(m);
var append=m.GetType().GetMethod("AppendFolds",flags);
var counts=new object[]{p.transform.position,UnityEngine.Time.time+.16f,0,0};
append.Invoke(m,counts);
if ((int)counts[2]!=2 || g.Data.harvested!=2 || g.Data.bud!=2)throw new System.Exception("Partial fold count");
var visible=(UnityEngine.Vector4[])m.GetType().GetField("_visiblePlants",flags).GetValue(m);
if(UnityEngine.Mathf.Abs(visible[0].w+1.5f)>.002f)throw new System.Exception("Midpoint");
counts=new object[]{p.transform.position,UnityEngine.Time.time+.33f,0,0};
append.Invoke(m,counts);
if ((int)counts[2]!=0 || g.Data.harvested!=2)throw new System.Exception("Expired fold count");
new {forward=true,tractor=true,midpoint=true,expired=true,capacity=folds.Length}
