if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false)) throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled)throw new System.Exception("Pause the isolated preview first");
var controller=p.GetComponent<UnityEngine.CharacterController>();
var table=g.World.PressTable;
var stack=UnityEngine.GameObject.Find("Bound wheat straw");
var mesh=stack.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
if(mesh.subMeshCount!=3 || stack.GetComponents<UnityEngine.BoxCollider>().Length!=5)
    throw new System.Exception("Missing bales");
var start=p.transform.position;
bool enabled=controller.enabled;
try
{
    controller.enabled=false;
    p.transform.position=table.transform.position+new UnityEngine.Vector3(0,.09f,5);
    controller.enabled=true;
    UnityEngine.Physics.SyncTransforms();
    for(int i=0;i<35;i++)controller.Move(new UnityEngine.Vector3(0,-.02f,-.1f));
    if(!g.AtPress)throw new System.Exception("Press approach blocked");
    g.Data.press=1;g.Data.bud=8;
    int previous=g.Data.concentrate;
    if(!g.Press() || !table.Busy || g.Data.concentrate-previous!=8 || g.Data.bud!=0)
        throw new System.Exception("Press failed");
}
finally
{
    controller.enabled=false;
    p.transform.position=start;
    controller.enabled=enabled;
}
new {mesh.vertexCount,mesh.subMeshCount,table.Busy}
