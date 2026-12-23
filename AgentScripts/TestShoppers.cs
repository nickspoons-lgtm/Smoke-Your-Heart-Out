using UnityEngine;
using SmokeYourHeartOut;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled || !g.Data.marketOwned)throw new System.Exception("Run TestMarketShelves first");
var shopper=Object.FindObjectsByType<Farmhand>(FindObjectsSortMode.None).FirstOrDefault(actor=>actor.Grip.Find("Parcel"));
if(!shopper || !shopper.transform.Find("Head") || !shopper.Grip.Find("Parcel").gameObject.activeInHierarchy)throw new System.Exception("Paid shopper");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var m=Object.FindFirstObjectByType<BackMarket>();
var tick=m.GetType().GetMethod("Visit",flags);
System.Action<float> visit=dt=>tick.Invoke(m,new object[]{g,dt});
if(shopper.GetComponentsInChildren<Collider>().Length!=0)throw new System.Exception("Unexpected collider");
int count=0;
foreach(var part in shopper.GetComponentsInChildren<MeshFilter>())
{
    if(part.GetComponent<Renderer>().sharedMaterial.shader.name.Contains("Error"))throw new System.Exception("Material");
    count+=part.sharedMesh.vertexCount;
}
visit(27);
if(shopper.gameObject.activeSelf)throw new System.Exception("First exit");
visit(g.Data.customerWait);
visit(14.1f);
var second=Object.FindObjectsByType<Farmhand>(FindObjectsSortMode.None).FirstOrDefault(actor=>actor.Grip.Find("Parcel"));
if(!second || second==shopper || !second.Grip.Find("Parcel").gameObject.activeInHierarchy)throw new System.Exception("Second shopper");
visit(27);
visit(g.Data.customerWait);
visit(14.1f);
if(!shopper.gameObject.activeSelf || second.gameObject.activeSelf)throw new System.Exception("Reuse");
new {count,shoppers=Object.FindObjectsByType<Farmhand>(FindObjectsInactive.Include,FindObjectsSortMode.None).Count(actor=>actor.Grip.Find("Parcel"))}
