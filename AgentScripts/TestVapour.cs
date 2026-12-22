if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Requires isolated preview");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled) throw new System.Exception("Pause game and disable player before sampling animation");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var update=p.GetType().GetMethod("UpdateHandAnimation",flags);
var systems=System.Array.FindAll(SmokeYourHeartOut.JuiceSystem.Instance.GetComponentsInChildren<UnityEngine.ParticleSystem>(),s=>s.name.Contains("Smoke"));
if(systems.Length!=2)throw new System.Exception("Missing smoke systems");
System.Func<int> total=()=>systems[0].particleCount+systems[1].particleCount;
int peak=0,checks=0;
foreach (var ps in systems) {
    ps.Clear();
    if (!ps.GetComponent<UnityEngine.ParticleSystemRenderer>().sharedMaterial.shader.isSupported) throw new System.Exception(ps.name);
}
foreach(int level in new[]{0,6})
foreach(string tool in new[]{"joint","gold","bong","dab"})
{
    bool dab=tool=="dab";
    g.Data.lungs=level;
    for(int i=0;i<12;i++)
    {
        int before=total();
        if(dab)p.PlayDabAnimation();else p.PlaySmokeAnimation(tool=="bong",tool=="gold",16);
        var field=p.GetType().GetField(dab?"_dabAnimation":"_smokeAnimation",flags);
        float length=(float)field.GetValue(p);
        System.Action<float> sample=t=>{ field.SetValue(p,length*(1-t));update.Invoke(p,null); };
        sample(.55f);
        if(total()!=before)throw new System.Exception("Early puff");
        sample(.6f);
        int after=total();
        if(after<=before)throw new System.Exception("Missing puff");
        sample(.9f);
        if(total()!=after)throw new System.Exception("Duplicate");
        peak=System.Math.Max(after,peak);
        foreach(var ps in systems) ps.Simulate(length/1.5f,false,false,true);
        checks++;
    }
}
foreach(var ps in systems)ps.Simulate(3f,false,false,true);
if(total()!=0)throw new System.Exception("Lingering particles");
new {checks,peak,remaining=total()}
