using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var m=g.World.GetComponent<BackMarket>();var f=(System.Reflection.BindingFlags)36;var t=typeof(BackMarket);
if(Time.timeScale!=0 || !d.marketOwned || d.pipeline!=2)throw new System.Exception("Pause a preview with inline press installed");
var faces=(Transform[])t.GetField("flowers",f).GetValue(m);
var plate=(Transform)t.GetField("platen",f).GetValue(m);
var bits=(Mesh)t.GetField("chaff",f).GetValue(m);
var shake=t.GetMethod("AnimatePress",f);
var material=(Material)t.GetField("millFlowers",f).GetValue(m);
int visible=0;
var before=(d.siloBud,d.marketStock,d.marketDabs,d.bud);
foreach(bool straight in new[]{false,true}){
 if(straight)shake.Invoke(m,new object[]{.45f});
 t.GetField("passingBud",f).SetValue(m,straight);
 for(int i=0;i<=120;i++){
  shake.Invoke(m,new object[]{i/120f});
  if(straight && i==0){
   var copper=(Material)t.GetField("copper",f).GetValue(m);
   foreach(var v in copper.GetVectorArray("_BedShadows"))if(v.z!=0)throw new System.Exception("Stale shadow");
   if(((Transform)t.GetField("chaffRoot",f).GetValue(m)).gameObject.activeSelf)throw new System.Exception("Stale debris");
  }
  if(straight && material.GetFloat("_Crush")!=0)throw new System.Exception("Whole flowers compacted");
  if(!straight && i==54)foreach(var face in faces){
   if(!face.gameObject.activeSelf || Mathf.Abs(face.localPosition.y-1.22f-.0625f*face.localScale.y)>.002f)throw new System.Exception("Contact");
  }
  if(!straight && i==73 && material.GetFloat("_Crush")<.7f)throw new System.Exception("Pressure");
  if(i==120)foreach(var face in faces)if(face.gameObject.activeSelf)throw new System.Exception("Stale material");
  if(!straight && i==52){
   var v=bits.vertices;
   for(int j=0;j<v.Length;j+=4)if((v[j]-v[j+2]).sqrMagnitude>.000001f)visible++;
  }
 }
}
if(visible!=21 || before!=(d.siloBud,d.marketStock,d.marketDabs,d.bud))throw new System.Exception("Debris or inventory "+visible);
(visible,plate.localPosition,before)
