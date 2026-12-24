using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
if(!g.HUD.PlayingRoulette)throw new System.Exception("Open roulette");
var hits=new int[3];
var seen=new System.Collections.Generic.HashSet<int>();
for(int i=0;i<37;i++)
{
    int n=RouletteTable.Number(i);
    int color=RouletteTable.ColorIndex(i);
    if(n<0 || n>36 || !seen.Add(n))throw new System.Exception("Pocket");
    int expected=n==0?2:(n<=10 || n>18 && n<=28?n%2==1:n%2==0)?0:1;
    if(color!=expected)throw new System.Exception("Color "+n);
    hits[color]++;
    for(int c=0;c<3;c++)
        if(RouletteTable.Net(i,c,10)!=(color==c?(c==2?350:10):-10))throw new System.Exception("Payout");
}
if(RouletteTable.PocketCount!=37 || hits[0]!=18 || hits[1]!=18 || hits[2]!=1)throw new System.Exception("European wheel");
for(int c=0;c<3;c++){
 int sum=0;
 for(int pocket=0;pocket<37;pocket++)sum+=RouletteTable.Net(pocket,c,100);
 if(sum!=-100 || hits[c]!=RouletteTable.WinningPockets(c))throw new System.Exception("Edge or display");
}
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var spin=g.HUD.GetType().GetMethod("SpinWheel",f);
var wager=g.HUD.GetType().GetField("stake",f);
var d=g.Data;
d.vibes=1000;
wager.SetValue(g.HUD,65);
foreach(int expected in new[]{500,250,125,62,31,15,7,3,1,1})
{
    GameObject.Find("Stake Half").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    if((int)wager.GetValue(g.HUD)!=expected || d.vibes!=1000)throw new System.Exception("Half stake "+expected);
}
System.Action<string> click=name=>GameObject.Find("Stake "+name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
d.vibes=4000001;
click("Reset");
if((int)wager.GetValue(g.HUD)!=1)throw new System.Exception("Reset");
click("Half");
if((int)wager.GetValue(g.HUD)!=2000000)throw new System.Exception("Reset half");
foreach(int step in new[]{1,10,100,1000,10000,100000,1000000})
{
    click(step.ToString());
    if((int)wager.GetValue(g.HUD)!=2000000+step)throw new System.Exception("Plus "+step);
    click((-step).ToString());
    if((int)wager.GetValue(g.HUD)!=2000000)throw new System.Exception("Minus "+step);
}
click("Max");click("1000000");
if((int)wager.GetValue(g.HUD)!=d.vibes)throw new System.Exception("Limit");
click("Reset");click("-1000000");
if((int)wager.GetValue(g.HUD)!=1 || d.vibes!=4000001)throw new System.Exception("Minimum");
d.vibes=1000;
click("Reset");
var button=GameObject.Find("Spin wheel").GetComponent<UnityEngine.UI.Button>();
System.Action checkBlocked=()=>{
    int balance=d.vibes;
    if(button.interactable)throw new System.Exception("Spin enabled without color");
    button.onClick.Invoke();
    if(d.vibes!=balance || (bool)g.HUD.GetType().GetField("spinning",f).GetValue(g.HUD))throw new System.Exception("Unselected spin");
};
checkBlocked();
GameObject.Find("Red").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
if(!button.interactable)throw new System.Exception("Selected color blocked");
g.HUD.GetType().GetMethod("CloseRoulette",f).Invoke(g.HUD,new object[]{g});
g.HUD.GetType().GetMethod("OpenRoulette",f).Invoke(g.HUD,new object[]{g});
checkBlocked();
GameObject.Find("Black").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
foreach(int invalid in new[]{0,-1,1001})
{
    wager.SetValue(g.HUD,invalid);spin.Invoke(g.HUD,null);
    if(d.vibes!=1000 || (bool)g.HUD.GetType().GetField("spinning",f).GetValue(g.HUD))throw new System.Exception("Invalid stake");
}
wager.SetValue(g.HUD,25);
GameObject.Find("Green").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
spin.Invoke(g.HUD,null);
int slot=(int)g.HUD.GetType().GetField("result",f).GetValue(g.HUD);
int final=1000+RouletteTable.Net(slot,2,25);
spin.Invoke(g.HUD,null);
if(d.vibes!=final)throw new System.Exception("Double settlement");
g.HUD.GetType().GetField("elapsed",f).SetValue(g.HUD,4f);
g.HUD.GetType().GetMethod("UpdateRoulette",f).Invoke(g.HUD,new object[]{g});
checkBlocked();
var table=g.World.Roulette;
var ball=(Transform)table.GetType().GetField("ball",f).GetValue(table);
var wheel=(Transform)table.GetType().GetField("wheel",f).GetValue(table);
for(int n=0;n<74;n++)
{
    int index=n/2;
    var before=ball.position;
    table.BeginSpin(index);
    table.AnimateSpin(0);
    if(Vector3.Distance(before,ball.position)>.002f)throw new System.Exception("Ball jumped");
    table.AnimateSpin(1);
    var local=wheel.InverseTransformPoint(ball.position);
    float angle=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
    if(Mathf.Abs(Mathf.DeltaAngle(index*360f/37,angle))>.02f)throw new System.Exception("Wrong pocket "+index);
    if(Vector3.Distance(before,ball.position)<.20f)throw new System.Exception("Same landing");
}
new {landings=74,red=hits[0],black=hits[1],green=hits[2],slot,final}
