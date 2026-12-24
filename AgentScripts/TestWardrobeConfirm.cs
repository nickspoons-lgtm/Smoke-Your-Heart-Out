using UnityEngine;using SmokeYourHeartOut;using System.Collections.Generic;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var hud=g.HUD;var f=(System.Reflection.BindingFlags)36;var t=typeof(GameHUD);object Get(string key)=>t.GetField(key,f).GetValue(hud);void Set(string key,object value)=>t.GetField(key,f).SetValue(hud,value);void Call(string key,params object[] args)=>t.GetMethod(key,f).Invoke(hud,args);var table=(Farmhouse)Get("casinoTable");object Field(string key)=>typeof(Farmhouse).GetField(key,f).GetValue(table);var id=(int)Get("draft");
Call("EndWardrobe",true);
if(!g.Started || g.Paused || d.outfit!=id || !d.outfitChosen || JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d)).outfit!=id)throw new System.Exception("Commit");
p.enabled=false;p.GetComponent<CharacterController>().enabled=false;
p.transform.position=TestWorkshop.Site+Vector3.forward;
Call("VisitWardrobe");Call("CycleLook",7,1);Call("EndWardrobe",false);
if(d.outfit!=id || g.Paused)throw new System.Exception("Cancel");
Call("VisitWardrobe");Call("CycleLook",7,1);Call("EndWardrobe",true);
if(d.outfit==id || g.Paused)throw new System.Exception("Save outfit");
var path=System.IO.Path.GetTempFileName();
try
{
    var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
    var save=typeof(SaveSystem);
    var needs=typeof(GameData).GetProperty("NeedsOutfit",f);
    bool Fresh(GameData data)=>(bool)needs.GetValue(data);
    GameData Reload()=>(GameData)save.GetMethod("LoadFile",flags).Invoke(null,new object[]{path});
    System.IO.File.WriteAllText(path,JsonUtility.ToJson(d));
    var stored=Reload();
    if(stored.outfit!=d.outfit || Fresh(stored))throw new System.Exception("Restore outfit");
    System.IO.File.WriteAllText(path,JsonUtility.ToJson(new GameData{outfitChosen=true}));
    if(Fresh(Reload()))throw new System.Exception("Default style");
    System.IO.File.WriteAllText(path,JsonUtility.ToJson(new GameData{harvested=1}));
    if(Fresh(Reload()))throw new System.Exception("Legacy farm");
    System.IO.File.WriteAllText(path,JsonUtility.ToJson(new GameData()));
    if(!Fresh(Reload()))throw new System.Exception("Reset farm");
}
finally{System.IO.File.Delete(path);}
"PASS start, hut edit, cancel, reload, default style, legacy and reset"
