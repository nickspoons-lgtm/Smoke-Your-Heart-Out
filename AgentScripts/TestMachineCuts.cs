using UnityEngine;
using SmokeYourHeartOut;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.tractor!=6 || d.combine!=4 || d.harvested!=0)throw new System.Exception("Run TestTwoMachines");
var machines=Object.FindObjectsByType<TractorController>(FindObjectsSortMode.None);
var a=machines.Single(t=>t.Sector<0);
var b=machines.Single(t=>t.Sector>0);
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var tick=typeof(TractorController).GetMethod("Update",flags);
var arrival=typeof(TractorController).GetField("arrival",flags);
arrival.SetValue(a,0f);arrival.SetValue(b,0f);
int first=0,second=0;
g.SetPaused(false);
try
{
    tick.Invoke(a,null); first=d.harvested;
    tick.Invoke(b,null); second=d.harvested-first;
}
finally{g.SetPaused(true);}
var bits=System.Convert.FromBase64String(g.World.ExportHarvestState());
int lower=0,upper=0;
for(int i=0;i<bits.Length;i++)
{
    int v=bits[i];
    while(v!=0){if(i%(FarmWorld.PlantsPerRow/8)<FarmWorld.PlantsPerRow/16)lower++;else upper++;v&=v-1;}
}
if(first==0 || second==0 || first!=lower || second!=upper || d.bud+d.goldenBud!=lower+upper)
    throw new System.Exception("Cut sectors "+first+"/"+lower+" "+second+"/"+upper);
new {lower,upper,d.harvested,d.bud}
