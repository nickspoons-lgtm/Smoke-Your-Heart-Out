using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled || g.AtPress)throw new System.Exception("Pause in field with camera locked");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var remaining=g.GetType().GetField("portableRemaining",flags);
var render=p.GetType().GetMethod("UpdateHandAnimation",flags);
var root=p.View.Find("Animated First Person Hands/Pocket press");
var lever=root.Find("Clamshell hinge");
if(!lever || root.Find("Lever pivot") || !lever.Find("Domed cover") || !root.Find("Thumb latch"))
    throw new System.Exception("Expected dedicated portable model");
var d=g.Data;
var before=(d.bud,d.press,d.portablePress,d.concentrate);
int frames=0;
try
{
    d.bud=3;d.press=1;d.portablePress=true;d.concentrate=0;
    g.SetPaused(false);
    if(!g.Press() || g.Press() || d.bud!=0 || d.concentrate!=3)throw new System.Exception("Field conversion");
    g.SetPaused(true);
    var start=Quaternion.identity;
    for(int i=0;i<41;i++)
    {
        float phase=i/40f;
        remaining.SetValue(g,BarnPress.Duration*(1-phase));
        render.Invoke(p,null);
        if(g.World.PressTable.Busy || root.gameObject.activeSelf!=(i!=40))throw new System.Exception("Visibility "+i);
        if(i==0)start=lever.localRotation;
        if(i==20 && Quaternion.Angle(start,lever.localRotation)<32)throw new System.Exception("Lever travel");
        if(i==36 && Quaternion.Angle(start,lever.localRotation)>2)throw new System.Exception("Lever release");
        if(i<40 && Mathf.Abs(g.PortablePhase-phase)>.001f)throw new System.Exception("Cycle timing");
        frames++;
    }
}
finally
{
    g.SetPaused(true);
    remaining.SetValue(g,0f);
    (d.bud,d.press,d.portablePress,d.concentrate)=before;
    render.Invoke(p,null);
}
frames
