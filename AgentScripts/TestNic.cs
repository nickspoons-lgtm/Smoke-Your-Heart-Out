if(!SmokeYourHeartOut.SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
System.Action<float> tick=dt=>g.GetType().GetMethod("TickTobacco",flags).Invoke(g,new object[]{dt});
d.tobaccoLevel=0;d.tobacco=9;d.tobaccoStreak=0;d.sickSeconds=d.rushSeconds=0;
for(int i=1;i<=3;i++)
{
    if(!g.UseTobacco() || d.tobaccoStreak!=i || !g.Boosted || g.UseTobacco())throw new System.Exception("Streak");
    tick(g.BoostDuration);
}
tick(30);
if(d.tobaccoStreak!=0)throw new System.Exception("Rest");
for(int i=0;i<3;i++){g.UseTobacco();tick(g.BoostDuration);}
if(!g.UseTobacco() || !g.NicSick || g.WalkingRate>=1 || g.WorkRate>=1 || g.Boosted || g.UseTobacco() || d.tobacco!=2)throw new System.Exception("Sickness");
tick(18);
if(g.NicSick || g.WalkingRate!=1 || g.WorkRate!=1)throw new System.Exception("Recovery");
d.tobaccoStreak=3;g.UseTobacco();
new {g.NicSick,g.WalkingRate,g.WorkRate,d.tobacco}
