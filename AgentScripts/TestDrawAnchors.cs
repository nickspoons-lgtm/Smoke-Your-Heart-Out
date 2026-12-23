using UnityEngine;
using SmokeYourHeartOut;
// Run with a paused preview farm. Sample both wrapper thicknesses without touching a save.
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Pause preview and disable player first");
var p=g.Player;
var h=p.GetType();
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var j=(Transform)h.GetField("_joint",f).GetValue(p);
var e=(Transform)h.GetField("_ember",f).GetValue(p);
var w=(MeshRenderer)h.GetField("_jointRenderer",f).GetValue(p);
var line=(LineRenderer)h.GetField("_tipSmoke",f).GetValue(p);
float drift=0,maxSmoke=0;int steps=0;
foreach(bool tobacco in new[]{true,false})
{
    p.PlaySmokeAnimation(false,false,1,tobacco);
    float total=(float)h.GetField("_smokeAnimationTotal",f).GetValue(p);
    for(int i=1;i<40;i++)
    {
        h.GetField("_smokeAnimation",f).SetValue(p,total*(1-i/40f));
        h.GetMethod("UpdateHandAnimation",f).Invoke(p,null);
        float mouth=tobacco?-.51f:-.52f;
        drift=Mathf.Max(drift,Mathf.Abs(w.transform.localPosition.y+w.transform.localScale.y*mouth-mouth));
        maxSmoke=Mathf.Max(maxSmoke,Vector3.Distance(e.position,line.transform.TransformPoint(line.GetPosition(0))));
        steps++;
    }
}
if(drift>.0001f || maxSmoke>.0001f)throw new System.Exception("Wrapper or smoke detached");
new {steps,drift,maxSmoke,error=UnityEditor.ShaderUtil.ShaderHasError(Resources.Load<Shader>("RagPaper"))}
