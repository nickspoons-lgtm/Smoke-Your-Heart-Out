using UnityEngine;
using SmokeYourHeartOut;
var nav=typeof(SiloFleet).Assembly.GetType("SmokeYourHeartOut.PickerRoutes");
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
var next=nav.GetMethod("Next",f);
var clear=nav.GetMethod("Clear",f);
var meet=nav.GetMethod("Meet",f);
int runs=0;
foreach(var start in new Vector3[]{new(-51,0,-15),new(-400,0,12),new(440,0,10),new(-36,0,-54),new(32,0,-25)})
foreach(var p in new Vector3[]{new(-36,0,-22),new(-36,0,-61),new(-61,0,-23),new(-51,0,-15),new(-120,0,2),new(60,0,-25),new(4,0,4)})
{
    var dest=(Vector3)meet.Invoke(null,new object[]{p});
    var at=start;
    for(int i=0;i<20 && at!=dest;i++)
    {
        var step=(Vector3)next.Invoke(null,new object[]{at,dest});
        if(!(bool)clear.Invoke(null,new object[]{at,step}))throw new System.Exception("Blocked segment");
        at=step;
    }
    if(at!=dest)throw new System.Exception("Stuck "+start+" to "+dest+" at "+at);
    runs++;
}
runs
