if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false)) throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled || UnityEngine.Time.timeScale!=0) throw new System.Exception("Lock the camera and pause first");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var hud=g.HUD;
var press=g.World.PressTable;
var elapsed=press.GetType().GetField("elapsed",flags);
var ticks=(SmokeYourHeartOut.FieldIllustration[])hud.GetType().GetField("_cycles",flags).GetValue(hud);
var icons=(SmokeYourHeartOut.FieldIllustration[])hud.GetType().GetField("_icons",flags).GetValue(hud);
var phase=ticks[0].GetType().GetField("_phase",flags);
var late=hud.GetType().GetMethod("LateUpdate",flags);
int checks=0;
int previous=g.Data.lungs;
var old=(g.Data.bong,g.Data.rig,g.Data.portablePress);
var layout=hud.GetType().GetMethod("FitBelt",flags);
try
{
    // Hidden unowned slots do not have a canvas mesh on a new farm.
    g.Data.bong=g.Data.rig=1;
    g.Data.portablePress=true;
    layout.Invoke(hud,new object[]{g.Data});
    UnityEngine.Canvas.ForceUpdateCanvases();
    foreach(int level in new[]{0,6})
    foreach(int tool in new[]{4,0,1,3,2})
    {
        g.Data.lungs=level;
        elapsed.SetValue(press,SmokeYourHeartOut.BarnPress.Duration);
        if(tool==4)p.PlayRollAnimation();
        else if(tool==3)p.PlayDabAnimation();
        else if(tool!=2)p.PlaySmokeAnimation(tool==1,false,5);
        var clock=p.GetType().GetField(tool==4?"_rollAnimation":tool==3?"_dabAnimation":"_smokeAnimation",flags);
        float duration=(float)clock.GetValue(p);
        foreach(float t in new[]{0f,.23f,.5f,.82f,1f})
        {
            if(tool==2)elapsed.SetValue(press,t*SmokeYourHeartOut.BarnPress.Duration);
            else clock.SetValue(p,duration*(1-t));
            for(int repeat=0;repeat<2;repeat++)
            {
                late.Invoke(hud,null);
                UnityEngine.Canvas.ForceUpdateCanvases();
                for(int i=0;i<4;i++)
                {
                    float target=(tool%4==i && t<1)?t:-1f;
                    if(System.Math.Abs((float)phase.GetValue(ticks[i])-target)>.0001 ||
                       System.Math.Abs((float)phase.GetValue(icons[i])-target)>.0001 ||
                       (ticks[i].canvasRenderer.GetMesh().vertexCount>0)!=(target>=0))
                        throw new System.Exception($"Tool {tool}, slot {i}, phase {t}");
                    checks++;
                }
            }
        }
    }
}
finally
{
    g.Data.lungs=previous;
    (g.Data.bong,g.Data.rig,g.Data.portablePress)=old;
    layout.Invoke(hud,new object[]{g.Data});
    elapsed.SetValue(press,SmokeYourHeartOut.BarnPress.Duration);
}
checks
