using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Started || !g.Paused || g.Player.enabled || d.smoked!=0)throw new System.Exception("Fresh paused farm required");
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var tick=g.GetType().GetMethod("TickPatrol",f);
System.Action<float> run=dt=>tick.Invoke(g,new object[]{dt});
var lines=new System.Collections.Generic.HashSet<string>();
int balance=d.vibes;
d.lastPatrolHour=4;
g.SetPaused(false);
try
{
    for(int hour=5;hour<=8;hour++)
    {
        int a=0,b=DayNightWeather.FullNight;
        while(b-a>1)
        {
            int m=(a+b)/2;
            if(DayNightWeather.ClockMinutes(m)<60*(hour-4))a=m;else b=m;
        }
        d.smoked=a;
        run(.1f);
        if(GameObject.Find("County Sheriff Patrol"))throw new System.Exception("Early patrol");
        d.smoked=b;
        run(.5f);
        var car=GameObject.Find("County Sheriff Patrol");
        if(!car || car.transform.position.x<40)throw new System.Exception("Arrival");
        g.SetPaused(true);
        run(10);
        if(GameObject.Find("County radio"))throw new System.Exception("Paused");
        g.SetPaused(false);
        run(5);
        var line=GameObject.Find("Patrol warning").GetComponent<UnityEngine.UI.Text>();
        if(!lines.Add(line.text) || Mathf.Abs(car.transform.position.x-6)>.01f || d.lastPatrolHour!=hour)throw new System.Exception("Warning");
        if(JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d)).lastPatrolHour!=hour)throw new System.Exception("Save");
        run(8);
        if(line.gameObject.activeInHierarchy || car.transform.position.x<=6)throw new System.Exception("Departure");
        run(5);
        run(45);
        if(car.activeSelf || d.vibes!=balance || g.RaidActive)throw new System.Exception("Repeat or penalty");
    }
}
finally{g.SetPaused(true);}
new {lines=lines.Count,d.lastPatrolHour,d.vibes}
