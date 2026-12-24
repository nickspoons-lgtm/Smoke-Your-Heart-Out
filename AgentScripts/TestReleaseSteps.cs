// Run in an isolated Unity solo preview with player movement disabled.
using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;
var cc=p.GetComponent<CharacterController>();
cc.enabled=false;
p.transform.position=new Vector3(-57.32f,.84f,-20.78f);
cc.enabled=true;Physics.SyncTransforms();
void Walk(Vector3 dir,int steps){
 for(int i=0;i<steps;i++)cc.Move(dir*.035f+Vector3.down*.026f);
}
Walk(Vector3.back,128);
var a=p.transform.position;
Walk(Vector3.left,115);
var b=p.transform.position;
Walk(Vector3.right,115);
Walk(Vector3.forward,128);
var c=p.transform.position;
cc.enabled=false;
if(a.y<2.7f || b.y<4 || c.y>1)throw new System.Exception("Stair traversal");
(a,b,c)
