// Run in an isolated Unity solo preview with player movement disabled.
using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;
if(FarmCoop.Enabled)throw new System.Exception();
var f=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var t=typeof(FarmCoop);
var obj=new GameObject("Offline disconnect test");
obj.SetActive(false);
var link=obj.AddComponent<FarmCoop>();
void Set(string field,object value)=>t.GetField(field,f).SetValue(link,value);
Set("g",g);
Set("connected",true);
Set("peer",1UL);
Set("partnerId","QA");
Set("partner",new GameData {bud=3, goldenBud=1,vibes=42});
Set("pendingBud",7);Set("pendingGold",2);Set("pendingBonus",25);
d.partners=new System.Collections.Generic.List<GameData.Partner>();
t.GetMethod("Disconnected",f).Invoke(link,new object[]{1UL});
t.GetMethod("Disconnected",f).Invoke(link,new object[]{1UL});
var saved=JsonUtility.FromJson<GameData>(d.partners[0].profile);
if(saved.bud!=10 || saved.goldenBud!=3 || saved.vibes!=67 || d.partners.Count!=1 || link.ConnectedToPartner)throw new System.Exception("disconnect");
Object.Destroy(obj);
(saved.bud,saved.goldenBud,saved.vibes,d.partners.Count)
