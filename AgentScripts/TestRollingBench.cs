if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled)throw new System.Exception("Isolated review only");
var bench=UnityEngine.GameObject.Find("Rolling station");
var c=p.GetComponent<UnityEngine.CharacterController>();
bool enabled=c.enabled;
var original=p.transform.position;
try
{
    var start=g.World.SupplyDoor+UnityEngine.Vector3.forward*5.4f+UnityEngine.Vector3.up*.13f;
    for(int trial=0;trial<2;trial++)
    {
        c.enabled=false;
        p.transform.position=start+UnityEngine.Vector3.right*(trial*3);
        c.enabled=true;
        UnityEngine.Physics.SyncTransforms();
        for(int j=0;j<45;j++)c.Move(UnityEngine.Vector3.back*.1f);
        float depth=p.transform.position.z-g.World.SupplyDoor.z;
        if(trial==0 && (!g.AtBarn || depth>1.1f))throw new System.Exception("Door path blocked "+depth);
        if(trial==1 && (depth<2 || depth>2.5f))throw new System.Exception("Bench collision "+depth);
    }
}
finally
{
    c.enabled=false;
    p.transform.position=original;
    c.enabled=enabled;
}
var mesh=bench.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var mat=bench.GetComponent<UnityEngine.Renderer>().sharedMaterial;
if(!mat.shader.isSupported || !mat.GetTexture("_Wood") || !mat.mainTexture || mesh.vertexCount<1000)throw new System.Exception("Missing geometry or materials");
new {mesh.vertexCount,bench.transform.position}
