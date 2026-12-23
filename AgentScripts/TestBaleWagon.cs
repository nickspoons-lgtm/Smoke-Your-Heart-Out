if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
if(SmokeYourHeartOut.GameData.Goal!=42000000)throw new System.Exception("Wrong field size");
var count=0;
foreach(var label in new[]{"Twine bound rolls","Tandem hay wagon"})
{
    var ob=UnityEngine.GameObject.Find(label);
    var mesh=ob.GetComponent<UnityEngine.MeshFilter>().sharedMesh;
    var mat=ob.GetComponent<UnityEngine.MeshRenderer>().sharedMaterial;
    if(!mat.shader.isSupported || !mat.mainTexture || !mat.GetTexture("_Wood"))throw new System.Exception(label);
    if(mesh.vertexCount<10000 || mesh.bounds.min.y<-.06f || mesh.bounds.max.y>2.5f)throw new System.Exception(mesh.bounds.ToString());
    foreach(var box in ob.GetComponentsInChildren<UnityEngine.BoxCollider>())
    {
        if(!box.enabled || box.isTrigger || !mesh.bounds.Contains(ob.transform.InverseTransformPoint(box.bounds.center)))throw new System.Exception(box.name);
        count++;
    }
}
if(count!=9)throw new System.Exception("Missing wagon or straw colliders");
count
