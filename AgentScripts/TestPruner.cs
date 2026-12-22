if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled || g.Data.harvesting!=0)throw new System.Exception("Needs isolated starter preview");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var update=p.GetType().GetMethod("UpdateHandAnimation",flags);
var phase=p.GetType().GetField("_harvestAnimation",flags);
p.PlayHarvestAnimation();
update.Invoke(p,null);
var root=UnityEngine.GameObject.Find("Animated Harvest Shears").transform;
var coil=root.Find("Pruner return spring").GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var left=root.Find("Honed blade joint");
var right=root.Find("Catching hook joint");
var blade=left.GetComponentInChildren<UnityEngine.MeshFilter>().sharedMesh.vertices;
var hook=right.GetComponentInChildren<UnityEngine.MeshFilter>().sharedMesh.vertices;
System.Func<UnityEngine.Transform,UnityEngine.Vector3[],float,float> edge=(jaw,points,y)=>{
    var a=jaw.localRotation*points[5];
    for(int k=13;k<points.Length;k+=8)
    {
        var b=jaw.localRotation*points[k];
        if(b.y>=y)return UnityEngine.Mathf.Lerp(a.x,b.x,UnityEngine.Mathf.InverseLerp(a.y,b.y,y));
        a=b;
    }
    throw new System.Exception("Missing blade edge");
};
float span=0,closed=0,open=0,overlap=float.MaxValue;
for(int i=0;i<100;i++)
{
    phase.SetValue(p,1-i*.01f);
    update.Invoke(p,null);
    var mesh=coil.vertices;
    float width=UnityEngine.Vector3.Distance(mesh[0],mesh[mesh.Length-8]);
    if(i==0)open=width;
    if(i==36)
    {
        closed=width;
        for(int j=8;j<=38;j++)
            overlap=UnityEngine.Mathf.Min(overlap,edge(left,blade,j*.01f)-edge(right,hook,j*.01f));
    }
    if(i>0 && (i<=36 && width>span+.0001f || i>36 && width<span-.0001f))throw new System.Exception("Spring phase "+i);
    if(width<.05f || !coil.bounds.Contains(mesh[0]) || !coil.bounds.Contains(mesh[mesh.Length-8]))throw new System.Exception("Spring clearance");
    span=width;
}
if(open-closed<.045f || UnityEngine.Mathf.Abs(span-open)>.0001f || overlap<0)throw new System.Exception("Contact "+overlap+" spring "+open+" / "+closed);
new {open,closed,overlap}
