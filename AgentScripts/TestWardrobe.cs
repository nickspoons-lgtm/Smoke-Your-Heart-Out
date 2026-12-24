using UnityEngine;using SmokeYourHeartOut;using System.Collections.Generic;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var hud=g.HUD;var f=(System.Reflection.BindingFlags)36;var t=typeof(GameHUD);object Get(string key)=>t.GetField(key,f).GetValue(hud);void Set(string key,object value)=>t.GetField(key,f).SetValue(hud,value);void Call(string key,params object[] args)=>t.GetMethod(key,f).Invoke(hud,args);var table=(Farmhouse)Get("casinoTable");object Field(string key)=>typeof(Farmhouse).GetField(key,f).GetValue(table);void Check(bool ok,string why){if(!ok)throw new System.Exception(why);}
var root=(GameObject)Get("wardrobe");Check(root.activeSelf && !g.Started && g.Paused,"New farm start");
var rows=(UnityEngine.UI.Text[])Get("values");
foreach(bool female in new[]{false,true})
{
Call("SelectFarmer",female);
Check((((int)Get("draft")&(1<<30))!=0)==female,"farmer selection");
for(int row=0;row<10;row++){
int old=(int)Get("draft");
var names=new HashSet<string>();
for(int i=0;i<8;i++){Call("CycleLook",row,1);names.Add(rows[row].text);}
Check(names.Count==8 && old==(int)Get("draft"),"cycle "+row);
}
}
Call("CycleLook",4,1);Call("CycleLook",4,1);
Check(((UnityEngine.UI.Text)Get("hatCaption")).text=="For the milk bag","caption");
"PASS both farmers, 80 choices each and propeller caption"
