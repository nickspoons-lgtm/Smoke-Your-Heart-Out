// Run in an isolated Unity solo preview with player movement disabled.
using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;
g.SetPaused(false);var t=g.World.Pickup;
var flags=(System.Reflection.BindingFlags)36;
d.truck=4;
p.transform.position=t.transform.TransformPoint(new Vector3(0,.12f,2));
if(!t.Driving && !t.Toggle(g))throw new System.Exception("Enter");
var speed=t.GetType().GetField("speed",flags);
var origin=new Vector3(130,0,170);
var report=new System.Collections.Generic.List<float>();
float wetness=Shader.GetGlobalFloat("_FarmRain");
try{
 for(int rain=0;rain<2;rain++){
  Shader.SetGlobalFloat("_FarmRain",rain);
  float previous=100;
  for(int tire=0;tire<=4;tire++){
   d.traction=tire;
   t.transform.SetPositionAndRotation(origin,Quaternion.identity);
   speed.SetValue(t,20f);
   for(int i=0;i<160;i++)t.Drive(g,0,0,true,0,.01f);
   float stop=t.transform.position.x-origin.x;
   if(stop<=0 || stop>=previous || t.Kmh!=0)throw new System.Exception("Braking "+stop);
   previous=stop;report.Add(stop);
  }
 }
}finally{Shader.SetGlobalFloat("_FarmRain",wetness);}
report.ToArray()
