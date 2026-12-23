using UnityEngine;
using SmokeYourHeartOut;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled || d.harvested!=0 || d.joints!=0)throw new System.Exception("Fresh preview only");
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var fx=JuiceSystem.Instance;
var crate=fx.GetType().GetField("crateReady",f);
var latch=fx.GetType().GetField("caseReady",f);
System.Action clear=()=>{crate.SetValue(fx,0f);latch.SetValue(fx,0f);};
System.Func<bool> bud=()=>(float)crate.GetValue(fx)>Time.unscaledTime;
System.Func<bool> joints=()=>(float)latch.GetValue(fx)>Time.unscaledTime;
var peaks=new System.Collections.Generic.List<float>();
foreach(string name in new[]{"crateFull","caseFull"})
{
    var clip=(AudioClip)fx.GetType().GetField(name,f).GetValue(fx);
    float[] samples=new float[clip.samples];
    if(!clip.GetData(samples,0))throw new System.Exception("Unreadable audio");
    float peak=samples.Max(v=>Mathf.Abs(v));
    if(peak<.1f || peak>.99f || Mathf.Abs(samples.Last())>.001f)throw new System.Exception(name+" level "+peak);
    peaks.Add(peak);
    System.IO.File.WriteAllBytes("Temp/"+name+".pcm",samples.SelectMany(x=>System.BitConverter.GetBytes(x)).ToArray());
}
clear();
g.Notify();
d.bud=2;g.Notify();
if(bud() || joints())throw new System.Exception("Premature");
d.goldenBud=1;g.Notify();
if(!bud() || joints())throw new System.Exception("Bud cue");
clear();
g.Notify();
if(bud() || joints())throw new System.Exception("Repeated");
d.joints=2;
if(!g.Roll() || bud() || !joints())throw new System.Exception("Hand rolling");
clear();
d.joints=0;d.goldenJoints=0;d.bud=0;d.goldenBud=0;g.Notify();
d.autoRoller=8;d.tray=3;
g.GetType().GetMethod("AdvanceRoller",f).Invoke(g,new object[]{0f});
if(!joints() || bud() || d.joints!=3)throw new System.Exception("Automatic collection");
new {basket=peaks[0],latch=peaks[1],d.joints}
