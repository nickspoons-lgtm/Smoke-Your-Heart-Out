// Run in a paused preview with the delivery glass built.
using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception();
var g=GameManager.Instance;
var d=g.Data;
var p=g.Player;
var m=g.World.GetComponent<BackMarket>();
var f=(System.Reflection.BindingFlags)36;
var t=typeof(BackMarket);

if(Time.timeScale!=0 || d.pipeline!=2)throw new System.Exception("Test preview required");
var glass=(Material)t.GetField("deliveryGlass",f).GetValue(m);
var resin=(Transform)t.GetField("ribbon",f).GetValue(m);
var old=(d.siloBud,d.marketStock,d.marketDabs,d.bud);
void Step(float dt)=>t.GetMethod("TickSight",f).Invoke(m,new object[]{dt});
void Dispatch(bool bud)=>t.GetMethod("SendThroughSight",f).Invoke(m,new object[]{bud});
void Check(bool ok,string reason){if(!ok)throw new System.Exception(reason);}
Check(glass.shader.isSupported && !UnityEditor.ShaderUtil.ShaderHasError(glass.shader),"Window shader");
Step(8);
foreach(int rate in new[]{15,30,60,144}){
 Dispatch(false);
 int visible=0,film=0;
 for(int frame=0;frame<3*rate;frame++){
  Step(1f/rate);
  float front=glass.GetFloat("_Front");
  if(resin.gameObject.activeSelf){
   Check(Mathf.Abs(front-resin.localPosition.x)<.0001f,"Front and resin disagree");
   visible++;
  }else if(front>0)film++;
 }
 Check(visible>rate*2 && film>rate*.45f,"Residue duration");
 Check(glass.GetFloat("_Front")==-1,"Wet film did not clear");
 Dispatch(true);
 Step(.8f);
 Check(glass.GetFloat("_Front")==-1 && !resin.gameObject.activeSelf,"Bud switched on resin");
 Step(5);
}
Check(old==(d.siloBud,d.marketStock,d.marketDabs,d.bud),"Inventory changed");
"Glass passed 15/30/60/144 Hz"
