if(!SmokeYourHeartOut.SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;var d=g.Data;
if(!g.Paused || g.Player.enabled || !g.HUD.ShopOpen)throw new System.Exception("Isolated shop required");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var m=UnityEngine.Object.FindFirstObjectByType<SmokeYourHeartOut.MillionPlantFieldRenderer>();
var method=m.GetType().GetMethod("AimPlant",flags);
System.Func<UnityEngine.Vector3,UnityEngine.Vector3,float,int> aim=(p,v,r)=>(int)method.Invoke(m,new object[]{p,v.normalized,r});
var eye=new UnityEngine.Vector3(50.6f,1.62f,-4.95f);
var v=new UnityEngine.Vector3(0,-.62f,4.6f);
d.vibes=1000000;d.reach=0;d.harvesting=0;
g.HUD.GetType().GetMethod("RefreshShop",flags).Invoke(g.HUD,new object[]{g});
var b=((UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD))[18];
if(aim(eye+UnityEngine.Vector3.forward*.8f,v,g.HandReach)!=1057)throw new System.Exception("Starter shears at 3.8 m");
if(aim(eye,v,g.HandReach)!=1057 || g.HandReach!=5f || aim(eye-UnityEngine.Vector3.forward*2,v,g.HandReach)!=-1)throw new System.Exception("Base reach");
for(int i=1;i<=5;i++)
{
    int cost=g.UpgradeCost(SmokeYourHeartOut.UpgradeType.Reach);
    int before=d.vibes;
    b.onClick.Invoke();
    if(d.reach!=i || d.vibes!=before-cost)throw new System.Exception("Tier "+i);
}
if(g.HandReach!=7.5f || aim(eye,v,g.HandReach)!=1057)throw new System.Exception("Extended reach "+aim(eye,v,g.HandReach));
if(aim(eye,UnityEngine.Vector3.up,g.HandReach)!=-1)throw new System.Exception("Sky");
g.HUD.SetShop(false);g.SetPaused(true);
var p=g.Player;p.GetComponent<UnityEngine.CharacterController>().enabled=false;
p.transform.position=eye-p.View.localPosition;p.View.forward=v.normalized;
p.GetType().GetMethod("BeginHarvest",flags).Invoke(p,new object[]{g});
p.View.forward=UnityEngine.Vector3.up;
if(!g.World.IsHarvested(1057))throw new System.Exception("First cut");
p.transform.position=new UnityEngine.Vector3(50.6f,1.62f,-.75f)-p.View.localPosition;
p.View.forward=new UnityEngine.Vector3(0,-.44f,1.42f).normalized;
if(!g.HarvestNearest() || !g.World.IsHarvested(3057) || g.World.IsHarvested(1056) || g.World.IsHarvested(1058))throw new System.Exception("Closer side plant selected");
int normal=aim(new UnityEngine.Vector3(.44f,1.67f,.14f),UnityEngine.Vector3.forward,4f);
d.harvesting=8;d.harvestCrate=8;
if(!g.HarvestNearest() || !g.World.IsHarvested(5057))throw new System.Exception("Sweep");
new {normal,d.harvested,d.reach,g.HandReach}
