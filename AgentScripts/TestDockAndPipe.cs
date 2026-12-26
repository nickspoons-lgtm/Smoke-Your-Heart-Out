using UnityEngine;using SmokeYourHeartOut;if(!SaveSystem.PreviewOnly)throw new System.Exception();var g=GameManager.Instance;var d=g.Data;var p=g.Player;var hud=g.HUD;var f=(System.Reflection.BindingFlags)36;var t=typeof(GameHUD);object Get(string key)=>t.GetField(key,f).GetValue(hud);void Call(string key,params object[] args)=>t.GetMethod(key,f).Invoke(hud,args);
if(p.enabled || !g.Paused)throw new System.Exception("Paused preview only");
void Check(bool success,string name){if(!success)throw new System.Exception(name);}
d.silo=6;d.truck=2;
var truck=g.World.Pickup;
var garage=g.World.GetComponent<HarvestGarage>();
var unload=typeof(HarvestGarage).GetMethod("Unload",f);
for(int id=0;id<3;id++)
{
    var tank=d.Tank(id);tank.level=id;tank.bud=tank.Capacity;tank.lot=default;
    d.siloBud=0;d.siloLot=default;
    for(int i=1;i<=60;i++)
    {
        unload.Invoke(garage,new object[]{g,id,.1f});
        Check(tank.bud+d.siloBud==tank.Capacity,"Cargo loss");
        if(i==30)Check(Mathf.Abs(tank.bud-tank.Capacity/2)<=1,"Halfway");
    }
    Check(tank.bud==0,"Complete");
}
p.transform.position=new(-13.42f,0,-13.1f);
Check(g.DisplaySide!=5,"Stale tractor trigger");
p.transform.position=new(48.5f,0,-16.5f);
Check(g.DisplaySide==5,"Tractor catalog");
var m=g.World.GetComponent<BackMarket>();var mt=typeof(BackMarket);
void Step(string method,float delta)=>mt.GetMethod(method,f).Invoke(m,new object[]{d,delta});
Material Mat(string field)=>(Material)mt.GetField(field,f).GetValue(m);
d.marketOwned=true;d.pipeline=2;
Step("UpdatePipe",0);
foreach(int grade in new[]{3,2,1,0})
{
    d.marketStock=d.marketDabs=0;d.shopBud=d.shopDabs=default;
    d.siloBud=42;
    d.siloLot=new StrainLot{violet=grade==3?42:0,red=grade==2?42:0,orange=grade==1?42:0};
    Step("TickSupply",1);
    Check(d.shopBud.Best==grade && d.shopDabs.Best==grade && d.siloBud==0,"Delivery");
    var ink=StrainLot.Color(grade);
    Check(Mat("millFlowers").GetColor("_StrainInk")==ink,"Bud");
    for(int i=0;i<80;i++)Step("UpdatePipe",.1f);
    foreach(string item in new[]{"millResin","millSyrup","flowingAmber","deliveryGlass"})
        Check(Mat(item).GetColor("_StrainInk")==ink,item);
}
"PASS three gradual transfers, station relocation and all four pipeline colors"
