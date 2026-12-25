using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var hud=g.HUD;var f=(System.Reflection.BindingFlags)36;var t=typeof(GameHUD);object Get(string key)=>t.GetField(key,f).GetValue(hud);void Set(string key,object value)=>t.GetField(key,f).SetValue(hud,value);void Call(string key,params object[] args)=>t.GetMethod(key,f).Invoke(hud,args);
if(p.enabled || !g.Started)throw new System.Exception("Use isolated preview with movement disabled");
void Check(bool ok,string label){if(!ok)throw new System.Exception(label);}
if(hud.PlayingRoulette)Call("CloseRoulette",g);
p.transform.position=Farmhouse.CardTable-Vector3.up;
Call("OpenRoulette",g);
var mine=(System.Collections.Generic.List<int>)Get("playerCards");
var house=(System.Collections.Generic.List<int>)Get("dealerCards");
void Expect(string title,long amount)
{
    Check(((UnityEngine.UI.Text)Get("resultTitle")).text==title,title);
    Check((long)Get("roundAmount")==amount,"Net payout");
    Check(((CanvasGroup)Get("resultBadge")).gameObject.activeSelf,"Badge hidden");
}
foreach(int points in new[]{17,18,19})
{
    d.vibes=990;Set("stake",10);Set("handLive",true);Set("handsReady",0f);
    mine.Clear();mine.Add(9);mine.Add(points-11);
    house.Clear();house.Add(10);house.Add(7);
    Call("Stand");
    if((float)Get("handsReady")>0)Call("AnnounceHand");
    Expect(points==17?"YOU LOSE":points==18?"PUSH":"YOU WIN",(points-18)*10);
    Check(d.vibes==1000+(points-18)*10,"Blackjack balance");
}
Call("CloseRoulette",g);
p.transform.position=g.World.Roulette.Center-Vector3.up;
Call("OpenRoulette",g);
for(int i=0;i<12;i++)
{
    int before=d.vibes;
    Set("choice",i%2);
    Call("StartWager");
    Check(!((CanvasGroup)Get("resultBadge")).gameObject.activeSelf,"Previous outcome");
    Set("elapsed",4f);Call("UpdateRoulette",g);
    Expect(d.vibes>before?"YOU WIN":"YOU LOSE",d.vibes-before);
}
Call("CloseRoulette",g);
"PASS blackjack win, push, loss and twelve roulette rounds"
