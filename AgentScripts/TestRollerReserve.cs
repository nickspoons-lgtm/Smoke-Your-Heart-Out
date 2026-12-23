if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Disable input first");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var mill=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.RollingBench>();
var animate=mill.GetType().GetMethod("Refresh",flags);
var tick=g.GetType().GetMethod("AdvanceRoller",flags);
var progress=g.GetType().GetProperty("AutoProgress");
var start=g.Player.transform.position;
g.Player.transform.position=g.World.RollerPosition+UnityEngine.Vector3.forward*1.6f;
var old=g.Data;
var oldPhase=g.AutoProgress;
int cases=0;
try
{
    var d=new SmokeYourHeartOut.GameData();
    g.GetType().GetProperty("Data").SetValue(g,d);
    for(int rank=1;rank<=8;rank++)
    {
        d.autoRoller=rank;
        d.rollerReserve=0;
        d.press=d.bong=1;
        animate.Invoke(mill,new object[]{g});
        if((UnityEngine.GameObject.Find("Reserve needle")!=null)!=(rank>=2) ||
           (UnityEngine.GameObject.Find("Second paper spool")!=null)!=(rank>=4) ||
           (UnityEngine.GameObject.Find("High speed governor")!=null)!=(rank>=6) ||
           (UnityEngine.GameObject.Find("Batch selector")!=null)!=(rank>=8))
            throw new System.Exception("Attachment "+rank);
        int max=rank==8?5:rank/2;
        for(int mode=0;mode<=max;mode++)
        {
            if(d.rollerReserve!=mode)throw new System.Exception("Cycle "+rank);
            for(int crate=0;crate<=8;crate++)
            {
                d.harvestCrate=crate;d.jointCase=8;
                int keep=mode==5?3:mode==4?8:mode*g.HarvestCapacity/4;
                keep=UnityEngine.Mathf.Min(keep,g.HarvestCapacity);
                if(g.ReservedBud!=keep)throw new System.Exception("Threshold");
                d.bud=UnityEngine.Mathf.Min(g.HarvestCapacity,keep+1);
                d.goldenBud=1;d.joints=d.goldenJoints=0;
                int total=d.bud+1;
                g.ServiceRoller(false);
                progress.SetValue(g,0f);
                for(int j=0;j<4;j++)tick.Invoke(g,new object[]{SmokeYourHeartOut.GameManager.AutoInterval(rank)});
                g.ServiceRoller(true);
                if(d.bud!=keep || d.goldenJoints!=1 || d.joints+d.bud+1!=total || g.RollerRunning)
                    throw new System.Exception("Reserve "+rank+" "+mode+" "+crate);
                cases++;
            }
            g.CycleReserve();
        }
        if(d.rollerReserve!=0)throw new System.Exception("Cycle wrap");
    }
    d.press=d.bong=0;d.rollerReserve=3;g.CycleReserve();
    if(d.rollerReserve!=0)throw new System.Exception("Unowned modes");
    d.press=6; d.bong=8;d.rollerReserve=3;g.CycleReserve();
    if(g.ReservedBud!=4200)throw new System.Exception("Press upgrade");
    g.CycleReserve();
    if(g.ReservedBud!=2625)throw new System.Exception("Bong upgrade");
    var saved=UnityEngine.JsonUtility.FromJson<SmokeYourHeartOut.GameData>(UnityEngine.JsonUtility.ToJson(d,true));
    if(saved.rollerReserve!=5)throw new System.Exception("Save");
    d.bud=1280;d.rolling=1;
    if(!g.Roll() || d.bud!=1278)throw new System.Exception("Manual roll blocked");
}
finally
{
    g.GetType().GetProperty("Data").SetValue(g,old);
    g.Player.transform.position=start;
    progress.SetValue(g,oldPhase);
    animate.Invoke(mill,new object[]{g});
}
cases
