using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var p=g.Player;if(p.enabled)throw new System.Exception();var c=p.GetComponent<CharacterController>();var old=p.transform.position;var f=(System.Reflection.BindingFlags)36;var log="";var t=typeof(FarmLadder);
try{
foreach(var ladder in Object.FindObjectsByType<FarmLadder>(FindObjectsSortMode.None)){
var baseT=ladder.transform;
float height=(float)t.GetField("height",f).GetValue(ladder);
c.enabled=false;p.transform.position=baseT.TransformPoint(.92f,.08f,2.07f);c.enabled=true;Physics.SyncTransforms();
log+=baseT.position+" "+baseT.parent.name+" ";
foreach(float dir in new[]{1f,-1f}){
bool ready=ladder==(FarmLadder)t.GetMethod("Near",(System.Reflection.BindingFlags)40).Invoke(null,new object[]{p.transform.position});
int j=0;for(;j<300;j++)if((bool)t.GetMethod("Step",f).Invoke(ladder,new object[]{c,dir,.02f}))break;
var pos=baseT.InverseTransformPoint(p.transform.position);
if(!ready || j>=300 || (dir>0?pos.y<height:pos.y>.19f))throw new System.Exception(log+pos);log+=ready+" "+j+" "+pos+" ";
}
}
}finally{c.enabled=false;p.transform.position=old;}
log
