if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var orchard=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.FarmWindbreak>();
var meshes=new System.Collections.Generic.HashSet<UnityEngine.Mesh>();
int count=0,fall=0;
UnityEngine.Mesh leaves=null;
foreach(UnityEngine.Transform tree in orchard.transform)
{
    if(tree.name!="Windbreak")continue;
    count++;
    var trunk=tree.GetComponent<UnityEngine.CapsuleCollider>();
    if(!trunk || !trunk.enabled)throw new System.Exception("Missing trunk");
    var shape=tree.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    meshes.Add(shape);
    var r=tree.GetComponent<UnityEngine.MeshRenderer>();
    var shader=r.sharedMaterial.shader;
    if(!shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(shader) || !r.sharedMaterial.GetTexture("_Bark"))throw new System.Exception("Tree material");
    var box=r.bounds;
    if(box.max.z>=SmokeYourHeartOut.FarmWorld.RowStart && box.min.x<SmokeYourHeartOut.FarmWorld.FieldWidth*.5f && box.max.x>-SmokeYourHeartOut.FarmWorld.FieldWidth*.5f)
        throw new System.Exception("Tree intersects farm "+box.center);
    var keys=tree.Find("Maple keys");
    if(!keys)continue;
    var mesh=keys.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    if(!leaves)leaves=mesh;
    shader=keys.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial.shader;
    if(!shader.isSupported || UnityEditor.ShaderUtil.ShaderHasError(shader) || leaves!=mesh || mesh.vertexCount!=264)throw new System.Exception("Leaf mesh or shader");
    fall++;
}
if(count!=188 || meshes.Count!=5 || fall<60)throw new System.Exception("Tree population "+count+" / "+fall);
new {count,fall,variants=meshes.Count}
