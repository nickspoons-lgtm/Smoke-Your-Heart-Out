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
var exit=store.GetType().GetMethod("CheckExit",f);
var lines=new HashSet<string>();
for(int i=0;i<25;i++)if(!lines.Add((string)next.Invoke(fleet,null)))throw new System.Exception("Robot repeat");
lines.Clear();
g.SetPaused(false);
try
{
    for(int i=0;i<500;i++)
    {
        g.Player.transform.position=store.transform.TransformPoint(0,.1f,4);
        exit.Invoke(store,new object[]{g});
        g.Player.transform.position=store.transform.TransformPoint(0,.1f,7);
        exit.Invoke(store,new object[]{g});
        exit.Invoke(store,new object[]{g});
        if(!lines.Add(GameObject.Find("Parting words").GetComponent<UnityEngine.UI.Text>().text))throw new System.Exception("Repeated at "+i);
        if(g.Data.shopVisits!=(i+1)%500)throw new System.Exception("Exit double count");
    }
}
finally{g.SetPaused(true);}
new {exits=lines.Count,robots=25}
