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
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var spin=g.HUD.GetType().GetMethod("SpinWheel",f);
var wager=g.HUD.GetType().GetField("stake",f);
var d=g.Data;
d.vibes=1000;
wager.SetValue(g.HUD,65);
foreach(int expected in new[]{32,16,8,4,2,1,1})
{
    GameObject.Find("Stake 3").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    if((int)wager.GetValue(g.HUD)!=expected || d.vibes!=1000)throw new System.Exception("Half stake "+expected);
}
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
new {red=hits[0],black=hits[1],green=hits[2],slot,final}
