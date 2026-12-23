if(!SmokeYourHeartOut.SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Paused preview only");
var t=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.RollingBench>();
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var rolls=(UnityEngine.Transform[])t.GetType().GetField("rolls",f).GetValue(t);
var hopper=(UnityEngine.Transform)t.GetType().GetField("hopperFill",f).GetValue(t);
var label=(UnityEngine.TextMesh)t.GetType().GetField("plate",f).GetValue(t);
var refresh=t.GetType().GetMethod("Refresh",f);
var snapshot=UnityEngine.JsonUtility.ToJson(d);
try
{
    d.hopperGold=d.trayGold=0;
    for(int tier=1;tier<=8;tier++)
    {
        d.autoRoller=tier;
        foreach(int amount in new[]{0,1,g.RollerCapacity/2,g.RollerCapacity,0})
        {
            d.hopper=d.tray=amount;
            refresh.Invoke(t,new object[]{g});
            int visible=0;
            foreach(var r in rolls)if(r.gameObject.activeSelf)visible++;
            if(visible!=System.Math.Min(amount,12) || hopper.gameObject.activeSelf!=(amount>0))throw new System.Exception("Display "+tier);
            if(amount>0 && (System.Math.Abs(hopper.localScale.y/.379f-amount/(float)g.RollerCapacity)>.0001f || !label.text.Contains(amount.ToString("N0"))))throw new System.Exception("Quantity "+tier);
        }
    }
}
finally
{
    UnityEngine.JsonUtility.FromJsonOverwrite(snapshot,d);
    refresh.Invoke(t,new object[]{g});
}
"Eight tiers, empty through full hopper, tray and exact counts passed"
