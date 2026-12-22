if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false)) throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
if(!g.Paused || p.enabled)throw new System.Exception("Pause the isolated preview first");
var root=UnityEngine.GameObject.Find("Orchard crates");
var renderer=root.GetComponent<UnityEngine.MeshRenderer>();
var mesh=root.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
var mat=renderer.sharedMaterial;
var boxes=root.GetComponentsInChildren<UnityEngine.BoxCollider>();
if(boxes.Length!=5 || mesh.subMeshCount!=1 || mesh.vertexCount>=65535 ||
   !mat.shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(mat.shader) ||
   mat.mainTexture.name!="CedarGrain" || mat.mainTexture.width!=1024)
    throw new System.Exception("Invalid crate assembly");
var controller=p.GetComponent<UnityEngine.CharacterController>();
var start=p.transform.position;
bool enabled=controller.enabled;
try
{
    controller.enabled=false;
    p.transform.position=new UnityEngine.Vector3(-29.8f,.08f,-11.55f);
    controller.enabled=true;
    UnityEngine.Physics.SyncTransforms();
    for(int i=0;i<62;i++)controller.Move(new UnityEngine.Vector3(-.1f,-.02f,0));
    for(int i=0;i<30;i++)controller.Move(new UnityEngine.Vector3(0,-.02f,-.1f));
    if(!g.AtBarn || g.BarnDistance>1.5f)throw new System.Exception("Door blocked");
}
finally
{
    controller.enabled=false;
    p.transform.position=start;
    controller.enabled=enabled;
}
new {mesh.vertexCount,mesh.subMeshCount,crates=boxes.Length}
