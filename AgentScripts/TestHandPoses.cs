if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var update=p.GetType().GetMethod("UpdateHandAnimation",flags);
if(!g.Paused || p.enabled)throw new System.Exception("Pause the isolated preview and disable player input first.");
var hands=System.Array.FindAll(p.View.GetComponentsInChildren<UnityEngine.MeshFilter>(true),m=>m.name=="Articulated Rounded Hand");
if(hands.Length!=2)throw new System.Exception("Hand meshes missing");
var positions=new System.Collections.Generic.List<UnityEngine.Vector3>();
int checkedFrames=0;
int previous=g.Data.harvesting;
foreach(string action in new[]{"shears","pitchfork","roll","press","dab","bong","joint"})
{
    string target=action;
    switch(action)
    {
        case "shears": case "pitchfork": g.Data.harvesting=action=="pitchfork"?1:0;p.PlayHarvestAnimation();target="harvest";break;
        case "roll":p.PlayRollAnimation();break;
        case "press":p.PlayPressAnimation();break;
        case "dab":p.PlayDabAnimation();break;
        default:p.PlaySmokeAnimation(action=="bong",false,1);target="smoke";break;
    }
    var field=p.GetType().GetField("_"+target+"Animation",flags);
    float total=(float)field.GetValue(p);
    for(int f=0;f<31;f++)
    {
        field.SetValue(p,total*(1-f/31f));
        update.Invoke(p,null);
        foreach(var h in hands)
        {
            var mesh=h.sharedMesh;
            mesh.GetVertices(positions);
            if(positions.Count<1500 || !h.GetComponent<UnityEngine.Renderer>().sharedMaterial.shader.isSupported) throw new System.Exception(action);
            foreach(var v in positions) if(!mesh.bounds.Contains(v) || float.IsNaN(v.sqrMagnitude)) throw new System.Exception(action+" vertex "+v);
        }
        checkedFrames++;
    }
}
g.Data.harvesting=previous;
new {checkedFrames,vertices=positions.Count}
