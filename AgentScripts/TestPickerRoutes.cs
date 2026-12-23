using UnityEngine;
using SmokeYourHeartOut;
using System.Collections.Generic;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(g.Data.harvested!=0)throw new System.Exception("Fresh field");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var survey=g.World.GetType().GetProperty("Survey",flags).GetValue(g.World);
var nearest=survey.GetType().GetMethod("NearestAvailable",flags);
var taken=new HashSet<int>();
int checks=0;
foreach(int center in new[]{0,2999,6000*224+3074,GameData.Goal-1})
{
    taken.Clear();
    int x=center%6000,z=center/6000;
    var p=new Vector3((x-2999.5f)*.88f+.13f,0,FarmWorld.RowStart+z*1.02f-.16f);
    for(int j=0;j<120;j++)
    {
        int found=(int)nearest.Invoke(survey,new object[]{p,taken});
        float best=float.PositiveInfinity;
        int expected=-1;
        for(int c=Mathf.Max(x-20,0);c<=Mathf.Min(5999,x+20);c++)
        for(int r=Mathf.Max(z-20,0);r<=Mathf.Min(6999,z+20);r++)
        {
            int key=r*6000+c;
            if(taken.Contains(key))continue;
            float a=(c-2999.5f)*.88f-p.x,b=FarmWorld.RowStart+r*1.02f-p.z;
            float ds=a*a+b*b;
            if(ds<best){best=ds;expected=key;}
        }
        if(found<0 || taken.Contains(found))throw new System.Exception("Reservation "+found);
        float u=(found%6000-2999.5f)*.88f-p.x,v=FarmWorld.RowStart+(found/6000)*1.02f-p.z;
        if(u*u+v*v-best>.02f)throw new System.Exception("Distance "+expected+" "+found);
        taken.Add(found);checks++;
    }
}
var cruise=typeof(TractorController).GetMethod("Cruise",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
for(int tier=7;tier<=10;tier++)
    if((float)cruise.Invoke(null,new object[]{tier})!=5+(tier-7)*.75f)throw new System.Exception("Speed");
new {checks,combineTiers=4}
