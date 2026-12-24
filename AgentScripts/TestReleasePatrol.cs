// Run in an isolated Unity solo preview with player movement disabled.
using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;
g.SetPaused(true);
var patrol=typeof(GameManager).GetField("patrol",(System.Reflection.BindingFlags)36).GetValue(g);
var type=patrol.GetType();type.GetMethod("Begin").Invoke(patrol,new object[]{g,5});
void Tick(float dt)=>type.GetMethod("Advance").Invoke(patrol,new object[]{g,dt});
Tick(12);
var car=GameObject.Find("County Sheriff Patrol").transform;
var hits=new System.Collections.Generic.HashSet<string>();
float dot=1;
for(int i=1;i<=479;i++){
 var old=car.position;
 Tick(1f/60);
 dot=Mathf.Min(dot,Vector3.Dot((car.position-old).normalized,car.right));
 foreach(var hit in Physics.OverlapBox(car.position+Vector3.up*1.17f,new Vector3(2.65f,1,1.19f),car.rotation,~0,QueryTriggerInteraction.Ignore))
 if(!hit.transform.IsChildOf(car))hits.Add(hit.name);
}
var end=car.position;
Tick(.2f);
type.GetMethod("Begin").Invoke(patrol,new object[]{g,6});
var reset=car.right;
type.GetMethod("End").Invoke(patrol,new object[]{g});
if(hits.Count!=0 || dot<.85f || end.x<54 || reset.x>-.99f)throw new System.Exception(dot+" "+end+" "+reset);
(dot,end,string.Join("/",hits),reset)
