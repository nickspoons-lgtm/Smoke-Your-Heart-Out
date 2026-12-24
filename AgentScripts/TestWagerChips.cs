// Run in a solo preview after TestReleaseCards. Drive the normal wager and reveal paths.
using UnityEngine;
using SmokeYourHeartOut;
using System.Collections.Generic;
if(!SaveSystem.PreviewOnly)throw new System.Exception();
var g=GameManager.Instance;
var d=g.Data;
var p=g.Player;
var hud=g.HUD;
var f=(System.Reflection.BindingFlags)36;
var t=typeof(GameHUD);
object Get(string key)=>t.GetField(key,f).GetValue(hud);
void Set(string key,object value)=>t.GetField(key,f).SetValue(hud,value);
void Call(string key,params object[] args)=>t.GetMethod(key,f).Invoke(hud,args);
var table=(Farmhouse)Get("casinoTable");
object Field(string key)=>typeof(Farmhouse).GetField(key,f).GetValue(table);

if(!g.Paused || !(bool)Get("blackjack") || (bool)Get("handLive"))throw new System.Exception("Idle blackjack preview required");
void Require(bool ok,string check){if(!ok)throw new System.Exception(check);}
var rng=UnityEngine.Random.state;
var old=d.vibes;
void Hand(int verdict,int a,int b,int expected)
{
 d.vibes=100000;
 Set("stake",489);
 UnityEngine.Random.InitState(25);
 Call("StartWager");
 Require((bool)Get("handLive") && (int)Field("used")==12 && d.vibes==99511,"Stake");
 Call("AnnounceHand");
 var player=(List<int>)Get("playerCards");
 var dealer=(List<int>)Get("dealerCards");
 player.Clear();player.AddRange(new int[]{a,a+13});
 dealer.Clear();dealer.AddRange(new int[]{b,b+13});
 Call("Stand");
 Require((int)Field("verdictPending")==verdict && d.vibes==expected,"Settlement");
 Call("AnnounceHand");
 Require((int)Field("used")== (verdict==1?24:12),"Payout");
 Call("AnnounceHand");
 Require((int)Field("used")== (verdict==1?24:12) && d.vibes==expected,"Duplicate settlement");
}
try{
 Hand(1,9,8,100489);
 Hand(0,8,8,100000);
 Hand(-1,8,9,99511);
 d.vibes=1000000000;
 Set("stake",749999999);
 UnityEngine.Random.InitState(25);
 Call("StartWager");
 Require((bool)Get("handLive") && d.vibes==250000001,"Large wager");
 Call("AnnounceHand");
 Call("EndHand",2,"Blackjack");
 Call("AnnounceHand");
 Require(d.vibes==2124999998 && (int)Field("used")>24,"Large blackjack payout");
 Call("CloseRoulette",g);
 Require((int)Field("used")==0,"Chips on exit");
 foreach(var chip in (List<MeshRenderer>)Field("clay"))Require(!chip.gameObject.activeSelf,"Pool");
}finally{d.vibes=old;UnityEngine.Random.state=rng;}
"Win, push, loss, large payout, exit passed"
