if(!SmokeYourHeartOut.SaveSystem.PreviewOnly)throw new System.Exception("Isolated preview required");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(d.lungs!=0 || d.rolling!=0 || d.tractor!=0 || d.bong!=0 || d.rig!=0)throw new System.Exception("Starter upgrades");
g.World.EnsureTractor();
if(UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.TractorController>() || UnityEngine.GameObject.Find("Parked Loader Tractor"))throw new System.Exception("Free tractor");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var slots=(UnityEngine.RectTransform[])g.HUD.GetType().GetField("slots",flags).GetValue(g.HUD);
var refresh=g.HUD.GetType().GetMethod("UpdateReadouts",flags);
for(int bits=0;bits<=7;bits++)
{
    d.bong=bits&1;d.rig=(bits>>1)&1;d.portablePress=(bits&4)!=0;
    refresh.Invoke(g.HUD,new object[]{g});
    float last=0;
    foreach(int i in new[]{0,1,3,2})
    {
        bool owned=i==0 || (i==1?d.bong>0:i==3?d.rig>0:d.portablePress);
        if(slots[i].gameObject.activeSelf!=owned)throw new System.Exception("Wrong slot "+i);
        if(!owned)continue;
        if(UnityEngine.Mathf.Abs(slots[i].anchorMin.x-last)>.01f)throw new System.Exception("Layout gap");
        last=slots[i].anchorMax.x;
    }
    if(last<.99f)throw new System.Exception("Trailing gap");
}
d.bong=d.rig=0;d.portablePress=false;
refresh.Invoke(g.HUD,new object[]{g});
var dir=System.IO.Directory.CreateDirectory(System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath,System.Guid.NewGuid().ToString("N"))).FullName;
var path=System.IO.Path.Combine(dir,"farm-save.json");
var legacy=System.IO.Path.Combine(dir,"old.json");
var save=typeof(SmokeYourHeartOut.SaveSystem);
var stat=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
var read=save.GetMethod("ReadFarm",stat);
var write=save.GetMethod("Write",stat);
System.Func<SmokeYourHeartOut.GameData> load=()=>(SmokeYourHeartOut.GameData)read.Invoke(null,new object[]{path,legacy});
System.IO.File.WriteAllText(legacy,UnityEngine.JsonUtility.ToJson(new SmokeYourHeartOut.GameData{lungs=3,rolling=6,smoked=386}));
if(load().lungs!=3 || load().rolling!=6 || !System.IO.File.Exists(path))throw new System.Exception("Legacy import");
if(!(bool)write.Invoke(null,new object[]{path,new SmokeYourHeartOut.GameData()}))throw new System.Exception("Reset write");
var fresh=load();
if(fresh.lungs!=0 || fresh.rolling!=0 || fresh.smoked!=0 || load().rolling!=0)throw new System.Exception("Legacy returned");
fresh.lungs=1;fresh.rolling=2;
write.Invoke(null,new object[]{path,fresh});
if(load().lungs!=1 || load().rolling!=2)throw new System.Exception("Continue lost progress");
var slotPath=save.GetMethod("SlotPath",stat);
string[] files=new string[5];
for(int i=0;i<files.Length;i++)
{
    string actual=(string)slotPath.Invoke(null,new object[]{i+1});
    files[i]=System.IO.Path.Combine(dir,System.IO.Path.GetFileName(actual));
    if(i==0 && files[i]!=path)throw new System.Exception("Slot one moved");
    write.Invoke(null,new object[]{files[i],new SmokeYourHeartOut.GameData{vibes=i+1}});
}
write.Invoke(null,new object[]{files[2],new SmokeYourHeartOut.GameData()});
for(int i=0;i<files.Length;i++)
{
    var farm=(SmokeYourHeartOut.GameData)read.Invoke(null,new object[]{files[i],null});
    if(farm.vibes!=(i==2?0:i+1))throw new System.Exception("Slot overlap");
    if(i!=0)System.IO.File.Delete(files[i]);
}
System.IO.File.Delete(legacy);System.IO.File.Delete(path);System.IO.Directory.Delete(dir);
"Fresh farm, eight belt layouts, tractor gate, legacy import, five independent saves, reset and Continue passed"
