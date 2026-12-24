using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var p=g.Player;if(p.enabled || !g.Paused)throw new System.Exception("Isolated preview only");var c=p.GetComponent<CharacterController>();var old=p.transform.position;var home=Farmhouse.Site;var results=new System.Collections.Generic.List<Vector3>();
try{
p.transform.position=home+new Vector3(3.68f,.82f,2.65f);
c.enabled=true;Physics.SyncTransforms();
void Walk(float x,float z,float y){
 for(int i=0;i<180;i++){
 var here=p.transform.position-home;
 var delta=new Vector3(x-here.x,0,z-here.z);
 if(delta.magnitude<.035f)break;
 c.Move(Vector3.ClampMagnitude(delta,.047f)+Vector3.down*.034f);
 }
 var end=p.transform.position-home;
 results.Add(end);
 if((end-new Vector3(x,y,z)).magnitude>.22f)throw new System.Exception("Path blocked at "+end);
}
Walk(3.68f,-1.65f,2.76f);Walk(.24f,-1.65f,4.04f);Walk(-.6f,-.48f,4.04f);
if(!Farmhouse.NearCards(p.transform.position))throw new System.Exception("Table out of reach");
Walk(.24f,-1.65f,4.04f);Walk(3.68f,-1.65f,2.76f);Walk(3.68f,2.65f,.76f);
}finally{c.enabled=false;p.transform.position=old;}
string.Join(" ",results)
