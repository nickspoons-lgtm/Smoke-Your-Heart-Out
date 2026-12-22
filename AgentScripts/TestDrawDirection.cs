if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var f=g.Player;
if(!g.Paused || f.enabled)throw new System.Exception("Disable input");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var j=(UnityEngine.Transform)f.GetType().GetField("_joint",flags).GetValue(f);
var end=j.Find("Glowing Tip");
var mouth=j.Find("Mouthpiece");
var a=f.GetType().GetField("_smokeAnimation",flags);
var update=f.GetType().GetMethod("UpdateHandAnimation",flags);
float minLead=1;
foreach(bool gold in new[]{false,true})
{
    f.PlaySmokeAnimation(false,gold,1);
    float total=(float)a.GetValue(f);
    float length=1;
    for(int i=0;i<40;i++)
    {
        a.SetValue(f,total*(1-i/40f));
        update.Invoke(f,null);
        if(end.localPosition.y>length+.0001f || end.localPosition.y<.14f)throw new System.Exception("Burn direction");
        length=end.localPosition.y;
        float depth=f.View.InverseTransformPoint(end.position).z-f.View.InverseTransformPoint(mouth.position).z;
        if(i>=10 && i<=30)minLead=UnityEngine.Mathf.Min(minLead,depth);
    }
    if(length>.16f)throw new System.Exception("No burn");
}
a.SetValue(f,0f);
update.Invoke(f,null);
if(minLead<.08f)throw new System.Exception("Backwards "+minLead);
minLead
