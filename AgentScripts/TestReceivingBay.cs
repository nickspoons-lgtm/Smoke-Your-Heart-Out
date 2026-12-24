using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var m=g.World.GetComponent<BackMarket>();var f=(System.Reflection.BindingFlags)36;var t=typeof(BackMarket);if(!g.Paused || p.enabled)throw new System.Exception("Pause preview first");
void Check(bool success,string name){if(!success)throw new System.Exception(name);}
d.truck=2;d.silo=1;d.siloBud=118;d.siloLot=default;d.bud=d.goldenBud=0;d.bagLot=default;
var pickup=g.World.Pickup;
var blocked=pickup.GetType().GetMethod("Blocked",f);
Physics.SyncTransforms();
for(float z=-4;z>=-26;z-=.5f)
    Check(!(bool)blocked.Invoke(pickup,new object[]{new Vector3(0,0,z),Quaternion.Euler(0,90,0)}),"Lane blocked at "+z);
pickup.transform.position=new Vector3(0,0,-17.2f);
var tank=d.Tank(0);tank.bud=11;tank.lot=new StrainLot{red=4,violet=3};
g.SetPaused(false);
var depot=g.World.GetComponent<HarvestGarage>();
typeof(HarvestGarage).GetMethod("Update",f).Invoke(depot,null);
Check(d.siloBud==120 && tank.bud==9 && d.siloLot.violet==2,"Auto unload");
typeof(HarvestGarage).GetMethod("Take",(System.Reflection.BindingFlags)40).Invoke(null,new object[]{g,0});
Check(d.bud==3 && d.bagLot.violet==1 && d.bagLot.red==2 && tank.bud==6,"Manual collection");
d.vibes=2000000;
void Click(string name)
{
    var button=GameObject.Find(name).GetComponent<UnityEngine.UI.Button>();
    Check(button.interactable,"Button disabled "+name);
    button.onClick.Invoke();
}
for(int i=0;i<3;i++)
{
    var local=i==0?new Vector3(5.56f,0,11.8f):new Vector3(22.58f,0,8.6f);
    p.transform.position=g.World.Shop.transform.TransformPoint(local);
    Check(g.DisplaySide==(i==0?4:5),"Desk "+g.DisplaySide);
    g.HUD.SetShop(true);
    Click(i==2?"Delivery":"Pipeline");
    Click("Buy display item");
    Check(d.Tank(i).level==1 && d.vibes==2000000-12000*(i+1),"Independent upgrade "+i);
    g.HUD.SetShop(false);
}
g.SetPaused(true);
var copy=JsonUtility.FromJson<GameData>(JsonUtility.ToJson(d));
Check(copy.Tank(1).level==1 && copy.Tank(0).bud==6 && copy.Tank(0).lot.red==2,"Save");
var legacy=JsonUtility.FromJson<GameData>("{\"bud\":8}");
Check(legacy.Tank(2).Capacity==2100 && legacy.bud==8,"Old save");
"PASS lane, unload, overflow, manual collection, strain priority, truck, tractor and combine catalogs, persistence"
