if(!SmokeYourHeartOut.SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
System.Action<float> tick=dt=>g.GetType().GetMethod("TickTobacco",flags).Invoke(g,new object[]{dt});
var before=UnityEngine.JsonUtility.ToJson(d);
try
{
    foreach(int rank in new[]{0,1,2,3})
    {
        d.tolerance=rank;d.tobaccoLevel=3;d.tobacco=50;
        d.tobaccoStreak=0;d.sickSeconds=d.rushSeconds=0;
        int limit=new[]{3,4,6,9}[rank];
        for(int i=1;i<=limit;i++)
        {
            if(!g.UseTobacco() || !g.Boosted || d.tobaccoStreak!=i)throw new System.Exception("Streak");
            tick(g.BoostDuration);
            if(d.tobaccoBreak!=30 || g.Boosted)throw new System.Exception("Rest starts after boost");
            tick(29.5f);
            if(d.tobaccoStreak!=i)throw new System.Exception("Early reset");
        }
        tick(.5f);
        if(d.tobaccoStreak!=0)throw new System.Exception("Rest");
        for(int i=0;i<limit;i++){g.UseTobacco();tick(2);}
        if(!g.UseTobacco() || !g.NicSick || g.WalkingRate>=1 || g.WorkRate>=1 || g.Boosted || g.UseTobacco())throw new System.Exception("Sickness");
        tick(18);
        if(g.NicSick || g.Boosted || g.WalkingRate!=1 || g.WorkRate!=1)throw new System.Exception("Recovery");
    }
}
finally{UnityEngine.JsonUtility.FromJsonOverwrite(before,d);}
"Streaks, 30s rest, active refresh and sickness passed at all four limits"
