if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var game=SmokeYourHeartOut.GameManager.Instance;
if(!game.Paused || game.Player.enabled || game.Data.harvested!=0)throw new System.Exception("Lock camera on fresh paused farm");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var field=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.MillionPlantFieldRenderer>();
var survey=field.GetType().GetField("_distance",flags).GetValue(field);
var cut=(System.Action<int>)survey.GetType().GetMethod("Cut").CreateDelegate(typeof(System.Action<int>),survey);
var nearest=survey.GetType().GetMethod("FindStanding",flags);
var roots=(SmokeYourHeartOut.MillionPlantFieldRenderer.PlantGrid)field.GetType().GetField("_plantData",flags).GetValue(field);
var cover=(byte[])survey.GetType().GetField("cover",flags).GetValue(survey);
System.Action<int> check=expected=>{
 int total=0;foreach(byte c in cover)total+=c;
 if(total!=expected)throw new System.Exception("Wrong coverage "+total);
 foreach(var pos in new[]{new UnityEngine.Vector3(-800,0,2),new UnityEngine.Vector3(76,0,647),new UnityEngine.Vector3(920,0,2155),new UnityEngine.Vector3(-36,0,-10)})
 {
   var args=new object[]{pos,UnityEngine.Vector3.zero};
   bool got=(bool)nearest.Invoke(survey,args);
   if(got!=(expected>0))throw new System.Exception("Wrong availability");
   if(!got)continue;
   float best=float.PositiveInfinity;
   for(int j=0;j<roots.Length;j++)if(!game.World.IsHarvested(j)){var r=roots[j];float dx=r.x-pos.x,dz=r.z-pos.z;best=System.Math.Min(best,dx*dx+dz*dz);}
   if(UnityEngine.Mathf.Abs(UnityEngine.Mathf.Sqrt(best)-UnityEngine.Vector3.Distance(pos,(UnityEngine.Vector3)args[1]))>.002f)throw new System.Exception("Wrong nearest");
 }
};
check(42000000);
System.Action<int> remove=i=>{cut(i);game.World.MarkHarvested(i);game.Data.harvested++;};
for(int i=0;i<roots.Length;i++){
 int row=i/6000,col=i%6000;
 if(row<570 || (col>1190 && col<1700 && row<1080) || (row>1600 && col<410))remove(i);
}
field.GetType().GetField("_visibleSetDirty",flags).SetValue(field,true);
check(42000000-game.Data.harvested);
game.Notify();
int partial=game.Data.harvested;
for(int i=0;i<roots.Length-1;i++) if(roots[i].w>0)remove(i);
check(1);
remove(roots.Length-1);
check(0);
game.Notify();
new {partial,game.Data.harvested,samples=16,lastPlant=true,empty=true}