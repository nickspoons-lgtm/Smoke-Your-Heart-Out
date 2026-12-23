using SmokeYourHeartOut;
using UnityEngine;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var p=g.Player;
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var jump=p.GetType().GetMethod("Vertical",flags);
System.Action<int,bool,bool,bool> tick=(level,floor,tap,held)=>jump.Invoke(p,new object[]{level,floor,tap,held,.1f});
System.Func<float> speed=()=>(float)p.GetType().GetField("_verticalVelocity",flags).GetValue(p);
for(int j=0;j<11;j++)tick(1,true,false,false);
tick(1,true,true,true);
tick(1,false,true,true);
float second=speed();
tick(1,false,true,true);
if(second<7 || speed()>=second)throw new System.Exception("Double jump count");
for(int level=2;level<=5;level++)
{
    for(int step=0;step<9;step++)tick(level,true,false,false);
    float fuel()=>(float)p.GetType().GetProperty("Fuel",flags).GetValue(p);
    if(fuel()!=0)throw new System.Exception("Early recharge");
    tick(level,true,false,false);
    float capacity=level==2?2:level==3?5:level==4?12:0;
    if(fuel()!=capacity)throw new System.Exception("Recharge "+level);
    tick(level,true,true,true);
    for(int i=0;i<180;i++)tick(level,false,false,true);
    if((speed()>0)!=(level==5))throw new System.Exception("Flight time "+level);
}
float peak=speed();
for(int i=0;i<20;i++)tick(5,false,false,false);
if(speed()>=0)throw new System.Exception("No descent");
for(int j=0;j<11;j++)tick(0,true,false,false);
new {second,peak}
