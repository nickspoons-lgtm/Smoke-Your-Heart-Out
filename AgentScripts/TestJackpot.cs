using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var hud=g.HUD;
if(g.Player.enabled || hud.PlayingRoulette || hud.Visiting)throw new System.Exception("Isolated preview only");
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
g.Player.transform.position=new Vector3(-61,1,-21.85f);
g.SetPaused(false);
hud.GetType().GetMethod("OpenRoulette",f).Invoke(hud,new object[]{g});
if(!hud.PlayingRoulette)throw new System.Exception("Table did not open");
var old=Random.state;
try
{
    int seed=0;
    do{Random.InitState(++seed);}while(Random.Range(0,37)!=0);
    foreach(int choice in new[]{0,2})
    {
        g.Data.vibes=1000;
        hud.GetType().GetField("choice",f).SetValue(hud,choice);
        hud.GetType().GetField("stake",f).SetValue(hud,10);
        Random.InitState(seed);
        hud.GetType().GetMethod("SpinWheel",f).Invoke(hud,null);
        hud.GetType().GetField("elapsed",f).SetValue(hud,4f);
        hud.GetType().GetMethod("UpdateRoulette",f).Invoke(hud,new object[]{g});
        if(hud.Visiting!=(choice==2) || g.Data.vibes!=(choice==2?1350:990))throw new System.Exception("Wrong award "+choice);
    }
}
finally {Random.state=old;}
new {hud.Visiting,g.Data.vibes,g.Paused}
