// Run in an isolated Unity solo preview with player movement disabled.
using UnityEngine;
using SmokeYourHeartOut;
using System.IO;
using System.Reflection;
if(!SaveSystem.PreviewOnly || FarmCoop.Enabled)throw new System.Exception("Isolated solo preview required");
var root=Path.Combine(Application.temporaryCachePath,"farm-check-"+System.Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var flags=BindingFlags.NonPublic|BindingFlags.Static;
var write=typeof(SaveSystem).GetMethod("Write",flags);
var read=typeof(SaveSystem).GetMethod("ReadFarm",flags);
var file=Path.Combine(root,"farm.json");
void Save(GameData state){
    if(!(bool)write.Invoke(null,new object[]{file,state}))throw new System.Exception("save failed");
}
GameData Load()=> (GameData)read.Invoke(null,new object[]{file,null});
void Check(bool passed,string test){if(!passed)throw new System.Exception(test);}
var data=Load();
Check(data.smoked==0 && data.bud==0 && data.vibes==0,"fresh");
data.harvested=21000000;data.smoked=21000000;data.tractor=4;data.vibes=137;
Save(data);
var migrated=Load();
Check(migrated.smoked==2100000 && migrated.tractor==4 && migrated.vibes==137 && migrated.harvested==2100000 && File.Exists(file+".42m.bak"),"migration");
Save(migrated);
migrated.smoked=GameData.Goal;
Save(migrated);
Check(Load().smoked==GameData.Goal,"finish");
File.WriteAllText(file,"{");
var recovered=Load();
Check(recovered.smoked==2100000 && Load().smoked==2100000 && Directory.GetFiles(root,"*.damaged").Length==1,"recovery");
var g=GameManager.Instance;
Check(g.HarvestCapacity==3 && g.JointCapacity==3 && g.Data.harvesting==0,"starter");
int ranks=0;long cost=0;
foreach(UpgradeType kind in System.Enum.GetValues(typeof(UpgradeType))){
    for(int i=0;i<GameManager.MaxLevel(kind);i++){
        int price=GameManager.PriceAt(kind,i);
        Check(price>0,kind.ToString());
        cost+=price;ranks++;
    }
}
for(int i=1;i<=8;i++)Check(g.BudLimit(i)>g.BudLimit(i-1) && g.RollLimit(i)>g.RollLimit(i-1),"capacity");
Directory.Delete(root,true);
(ranks,cost,g.BudLimit(8),g.RollLimit(8),recovered.smoked)
