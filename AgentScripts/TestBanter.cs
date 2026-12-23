using UnityEngine;
using SmokeYourHeartOut;
using System.Collections.Generic;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Preview paused");
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var fleet=Object.FindFirstObjectByType<SiloFleet>();
var store=Object.FindFirstObjectByType<BarnStore>();
var next=fleet.GetType().GetMethod("NextGreeting",f);
var entry=store.GetType().GetMethod("CheckEntry",f);
var lines=new HashSet<string>();
for(int i=0;i<500;i++)if(!lines.Add((string)next.Invoke(fleet,null)))throw new System.Exception("Robot repeat");
lines.Clear();
g.SetPaused(false);
try
{
    for(int i=0;i<500;i++)
    {
        g.Player.transform.position=store.transform.TransformPoint(0,.1f,4);
        entry.Invoke(store,new object[]{g});
        entry.Invoke(store,new object[]{g});
        if(g.Data.shopVisits!=(i+1)%500 || ((Transform)g.HUD.GetType().GetField("speaker",f).GetValue(g.HUD)).parent.name!="Farm Supply attendant")throw new System.Exception("Entry speech");
        g.Player.transform.position=store.transform.TransformPoint(0,.1f,7);
        entry.Invoke(store,new object[]{g});
        entry.Invoke(store,new object[]{g});
        if(!lines.Add(((UnityEngine.UI.Text)g.HUD.GetType().GetField("words",f).GetValue(g.HUD)).text))throw new System.Exception("Repeated at "+i);
        if(g.Data.shopVisits!=(i+1)%500)throw new System.Exception("Entry double count");
    }
}
finally{g.SetPaused(true);}
new {entries=lines.Count,robots=500}
