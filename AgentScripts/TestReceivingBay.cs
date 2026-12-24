using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var m=g.World.GetComponent<BackMarket>();var f=(System.Reflection.BindingFlags)36;var t=typeof(BackMarket);if(!g.Paused || p.enabled)throw new System.Exception("Pause preview first");
void Check(bool success,string name){if(!success)throw new System.Exception(name);}
d.silo=1;d.siloBud=118;d.siloLot=default;d.bud=d.goldenBud=0;d.bagLot=default;
var pickup=g.World.Pickup;
pickup.transform.position=new Vector3(-53,0,-6);
var tank=d.Tank(0);tank.bud=11;tank.lot=new StrainLot{red=4,violet=3};
g.SetPaused(false);
var depot=g.World.GetComponent<HarvestGarage>();
typeof(HarvestGarage).GetMethod("Update",f).Invoke(depot,null);
Check(d.siloBud==120 && tank.bud==9 && d.siloLot.violet==2,"Auto unload");
typeof(HarvestGarage).GetMethod("Take",(System.Reflection.BindingFlags)40).Invoke(null,new object[]{g,0});
Check(d.bud==3 && d.bagLot.violet==1 && d.bagLot.red==2 && tank.bud==6,"Manual collection");
d.vibes=2000000;
p.transform.position=new Vector3(-53,0,-2);
typeof(GameHUD).GetMethod("OpenGarage",f).Invoke(g.HUD,new object[]{g});
GameObject.Find("Upgrade Tractor").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
Check(d.Tank(1).level==1 && d.Tank(2).level==0 && d.vibes==1988000,"Upgrade");
var copy=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d));
Check(copy.Tank(1).level==1 && copy.Tank(0).bud==6 && copy.Tank(0).lot.red==2,"Save");
var legacy=JsonUtility.FromJson<GameData>("{\"bud\":8}");
Check(legacy.Tank(2).Capacity==2100 && legacy.bud==8,"Old save");
"PASS deposits, capacity limit, manual collection, grade order, independent purchase, persistence"
