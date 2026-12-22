if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var tower=UnityEngine.GameObject.Find("Cedar water tower").transform;
var arrow=tower.Find("Copper wind arrow");
var mesh=tower.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
if(!arrow || mesh.bounds.max.y<11 || !tower.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial.GetTexture("_Wood"))throw new System.Exception("Missing tower details");
var controller=g.Player.GetComponent<UnityEngine.CharacterController>();
var old=g.Player.transform.position;
bool active=controller.enabled;
controller.enabled=false;
try
{
    g.Player.transform.position=tower.TransformPoint(new UnityEngine.Vector3(-3,.09f,.4f));
    controller.enabled=true;
    UnityEngine.Physics.SyncTransforms();
    for(int i=0;i<60;i++)controller.Move(tower.right*.1f);
    var end=tower.InverseTransformPoint(g.Player.transform.position);
    if(end.x<2.9f || UnityEngine.Mathf.Abs(end.z-.4f)>.1f)throw new System.Exception("Passage "+end);
    controller.enabled=false;
    g.Player.transform.position=tower.TransformPoint(new UnityEngine.Vector3(-3,.09f,1.6f));
    controller.enabled=true;
    UnityEngine.Physics.SyncTransforms();
    for(int i=0;i<24;i++)controller.Move(tower.right*.1f);
    if(tower.InverseTransformPoint(g.Player.transform.position).x>-1.75f)throw new System.Exception("Passed through support");
}
finally
{
    controller.enabled=false;
    g.Player.transform.position=old;
    controller.enabled=active;
}
new {mesh.vertexCount, arrow.localEulerAngles}
