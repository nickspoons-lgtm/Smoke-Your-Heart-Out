if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled || g.Data.tractor!=0)throw new System.Exception("Use paused preview without a tractor");
var root=UnityEngine.GameObject.Find("Harvest trail");
var art=root.GetComponent<UnityEngine.CanvasRenderer>();
var labels=root.GetComponentsInChildren<UnityEngine.UI.Text>(true);
System.Func<int> active=()=>System.Array.FindAll(labels,t=>t.gameObject.activeSelf).Length;
var point=p.View.position+p.View.forward*2-UnityEngine.Vector3.up*1.25f;
int original=g.Data.harvested,stock=g.Data.bud;
int peak=0;
try
{
    g.SetPaused(false);
    await System.Threading.Tasks.Task.Delay(760);
    if(active()!=0)throw new System.Exception("Stale pickups");
    g.HUD.ShowHarvest(p.View.position-p.View.forward*30,12,false,true);
    if(active()!=0)throw new System.Exception("Offscreen tractor label");
    g.HUD.ShowHarvest(point,1,false);
    await System.Threading.Tasks.Task.Delay(125);
    UnityEngine.Canvas.ForceUpdateCanvases();
    if(active()!=1 || art.GetMesh().vertexCount==0)throw new System.Exception("Missing flight");
    g.SetPaused(true);
    await System.Threading.Tasks.Task.Delay(650);
    if(active()!=1)throw new System.Exception("Animation advanced during pause");
    g.SetPaused(false);
    for(int i=0;i<24;i++)
    {
        g.HUD.ShowHarvest(point,96,false);
        peak=UnityEngine.Mathf.Max(peak,active());
        await System.Threading.Tasks.Task.Delay(86);
    }
    await System.Threading.Tasks.Task.Delay(820);
    UnityEngine.Canvas.ForceUpdateCanvases();
    if(peak<2 || active()!=0 || art.GetMesh().vertexCount!=0 ||
        labels.Length!=root.GetComponentsInChildren<UnityEngine.UI.Text>(true).Length)
        throw new System.Exception("Pickup pool did not drain");
    if(original!=g.Data.harvested || stock!=g.Data.bud)throw new System.Exception("Feedback changed inventory");
}
finally{g.SetPaused(true);}
new {peak,capacity=labels.Length,remaining=active(),stock}
