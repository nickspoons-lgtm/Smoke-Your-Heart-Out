using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Isolated preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.BeginTesting())throw new System.Exception("Test mode");
d.smoked=4000000;d.vibes=600000;d.lungs=6;d.rolling=5;d.fleet=14;d.marketOwned=true;d.jetpack=5;
g.World.MarkHarvested(2917);
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
var write=typeof(SaveSystem).GetMethod("Write",flags);
var read=typeof(SaveSystem).GetMethod("ReadFarm",flags);
var tmp=System.IO.Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N"));
System.Action<GameData> save=value=>{if(!(bool)write.Invoke(null,new object[]{tmp,value}))throw new System.Exception("Save failed");};
try
{
    save(d);
    save(new GameData());
    var fresh=(GameData)read.Invoke(null,new object[]{tmp,null});
    if(fresh.fleet!=0 || fresh.lungs!=0 || fresh.smoked!=0 || fresh.marketOwned || fresh.vibes!=0)throw new System.Exception("Rewrite");
}
finally{if(System.IO.File.Exists(tmp))System.IO.File.Delete(tmp);}
g.HUD.TogglePause();
GameObject.Find("Restart").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
GameObject.Find("Delete farm").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
if(g.Started || g.Data.smoked!=0 || g.Data.fleet!=0)throw new System.Exception("Old manager");
"Confirmed reset from test mode"
