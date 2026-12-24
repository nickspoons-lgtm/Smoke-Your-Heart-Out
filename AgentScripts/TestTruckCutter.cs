if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
var t=g.World.Pickup;
var p=g.Player;
if(!g.Paused || p.enabled || d.harvested!=0 || t.Driving)throw new System.Exception("Isolate a fresh field");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var ask=t.GetType().GetMethod("RequestCut",flags);
var speed=t.GetType().GetField("speed",flags);
var sample=t.GetType().GetField("sinceSample",flags);
d.Tank(0).level=1;d.truck=4;
d.harvestCrate=8;
p.transform.position=t.transform.TransformPoint(new UnityEngine.Vector3(0,.12f,2));
g.SetPaused(false);
if(!t.Toggle(g))throw new System.Exception("Entry");
var results=new System.Collections.Generic.List<int>();
int prev=0;
System.Action<int> run=rank=>{
    d.truck=rank;
    t.transform.SetPositionAndRotation(new UnityEngine.Vector3(-220+rank*30,0,330),UnityEngine.Quaternion.Euler(0,-90,0));
    sample.SetValue(t,0f);
    speed.SetValue(t,12f);
    for(int i=0;i<200;i++)t.Drive(g,12f/(SmokeYourHeartOut.OrchardTruck.TopSpeed(rank)/3.6f),0,false,0,.02f);
};
try
{
    ask.Invoke(t,new object[]{false});
    run(4);
    if(d.harvested!=0)throw new System.Exception("Travel");
    ask.Invoke(t,new object[]{true});
    if(!t.CutterOn)throw new System.Exception("Enable cutter");
    ask.Invoke(t,new object[]{!t.CutterOn});
    if(t.CutterOn || t.Cutting)throw new System.Exception("Disable cutter");
    ask.Invoke(t,new object[]{!t.CutterOn});
    for(int rank=1;rank<=7;rank++)
    {
        int before=d.harvested;
        run(rank);
        int got=d.harvested-before;
        if(rank==1?got!=0:got<=prev)throw new System.Exception("Strip width "+rank+" "+got);
        results.Add(got);prev=got;
        run(rank);
        if(d.harvested!=before+got)throw new System.Exception("Duplicate");
    }
    float heading=t.transform.eulerAngles.y;
    for(int k=1;k<=8;k++){
        t.Drive(g,0,0,true,30,.02f);
        var orbit=(float)t.GetType().GetField("orbit",flags).GetValue(t);
        if(UnityEngine.Mathf.Abs(UnityEngine.Mathf.DeltaAngle(orbit,k*90))>.01f)throw new System.Exception("Orbit stopped");
    }
    int old=d.harvested;
    int bits=0;
    foreach(byte b in System.Convert.FromBase64String(g.World.ExportHarvestState()))for(int i=0;i<8;i++)bits+=(b>>i)&1;
    if(bits!=old || old!=d.Tank(0).bud+d.goldenBud || d.bud!=0)throw new System.Exception("Distinct plots");
    d.harvestCrate=0;d.Tank(0).bud=d.Tank(0).Capacity-1;
    t.transform.position=new UnityEngine.Vector3(100,0,600);
    for(int i=0;i<45;i++)t.Drive(g,1,0,false,0,.02f);
    if(d.Tank(0).bud!=d.Tank(0).Capacity || d.harvested!=old+1 || t.Cutting)throw new System.Exception("Overflow");
}
finally
{
    ask.Invoke(t,new object[]{false});
    speed.SetValue(t,0f);
    t.Toggle(g);
    g.SetPaused(true);
}
results.ToArray()
