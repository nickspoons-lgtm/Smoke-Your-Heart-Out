// Run in an isolated Unity solo preview with player movement disabled.
using System.Collections.Generic;using System.Reflection;using UnityEngine.UI;using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;
var hud=g.HUD;
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
var t=typeof(GameHUD);
object Get(string key)=>t.GetField(key,flags).GetValue(hud);
void Set(string key,object value)=>t.GetField(key,flags).SetValue(hud,value);
void Call(string name,params object[] args)=>t.GetMethod(name,flags).Invoke(hud,args);
void Check(bool ok,string why){if(!ok)throw new System.Exception(why);}
string Score()=>((Text)Get("instruction")).text;

var total=(System.Func<List<int>,int>)System.Delegate.CreateDelegate(typeof(System.Func<List<int>,int>),t.GetMethod("Total",BindingFlags.NonPublic|BindingFlags.Static,null,new System.Type[]{typeof(List<int>)},null));
int checkedHands=0;
void Verify(List<int> hand){
 int best=0,low=100;
 for(int mask=0;mask<(1<<hand.Count);mask++){
   int sum=0;
   for(int i=0;i<hand.Count;i++){
     int r=hand[i]%13;sum+=r==0?((mask&(1<<i))!=0?11:1):r>=9?10:r+1;
   }
   if(sum<=21 && sum>best)best=sum;
   low=Mathf.Min(low,sum);
 }
 Check(total(hand)==(best>0?best:low),"scoring");
 checkedHands++;
}
for(int i=0;i<52;i++)for(int j=i+1;j<52;j++){
 Verify(new List<int>{i,j});
 for(int k=j+1;k<52;k++)Verify(new List<int>{i,j,k});
}
d.vibes=500;
p.transform.position=new Vector3(-61.89f,4.08f,-24.08f);
Call("OpenRoulette",g);
Check(!Score().Contains("17") && ((List<int>)Get("playerCards")).Count==0,"empty");
Set("stake",10);
Call("RefreshRoulette");
ScreenCapture.CaptureScreenshot("Builds/Review/bj95empty.png");
(checkedHands,Score(),g.HUD.PlayingRoulette)
