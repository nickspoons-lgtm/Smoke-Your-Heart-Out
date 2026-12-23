using UnityEngine;
using SmokeYourHeartOut;
using System.Linq;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Paused preview required");
var signs=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t=>t.name=="Cheefas Spot directions").ToArray();
var path=GameObject.Find("Cedar footpath");
var bounds=path.GetComponentsInChildren<MeshRenderer>().Select(r=>r.bounds).ToArray();
if(signs.Length!=2 || signs.Any(t=>t.position.z> -14 || t.position.x> -44) ||
   !bounds.Any() || bounds.Any(b=>b.max.z> -14 || b.min.z> -37))throw new System.Exception("Route placement");
Physics.SyncTransforms();
var obstructions=new System.Collections.Generic.HashSet<string>();
for(int i=0;i<=120;i++)
{
    float depth=14+i*.2f;
    float x=Mathf.SmoothStep(-45.35f,-36,Mathf.InverseLerp(29.4f,37.9f,depth));
    Vector3 p=new(x,0,-depth);
    foreach(var hit in Physics.OverlapCapsule(p+Vector3.up*.52f,p+Vector3.up*1.43f,.34f,~0,QueryTriggerInteraction.Ignore))
        obstructions.Add(hit.name);
}
if(obstructions.Count>0)throw new System.Exception(string.Join(", ",obstructions));
new {signs=signs.Length, nearestZ=bounds.Max(b=>b.max.z),draws=bounds.Length}
