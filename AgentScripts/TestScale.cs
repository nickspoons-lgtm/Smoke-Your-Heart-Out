using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;var d=g.Data;
var before=UnityEngine.JsonUtility.ToJson(d);
try
{
    d.smoked=0;
    foreach(var type in new[]{UpgradeType.Bong,UpgradeType.AutoRoller,UpgradeType.Jetpack,UpgradeType.Truck,UpgradeType.Silo,UpgradeType.Press,UpgradeType.Tractor})
        if(g.DeviceRequirement(type)!="")throw new System.Exception("Unexpected progress lock "+type);
    int invested=GameManager.PriceAt(UpgradeType.Combine,0);
    for(int i=0;i<GameManager.MaxLevel(UpgradeType.Tractor);i++)invested+=GameManager.PriceAt(UpgradeType.Tractor,i);
    if(invested!=37800000)throw new System.Exception("Tractor credit");
    d.harvestCrate=d.jointCase=d.autoRoller=d.lungs=d.rolling=d.bong=8;
    if(g.HarvestCapacity!=4200000 || g.JointCapacity!=2100000 || g.RollerCapacity!=4200000)throw new System.Exception("Max storage");
    d.bud=4200000;d.joints=d.goldenJoints=d.goldenBud=d.smoked=d.vibes=0;
    for(int i=0;i<500;i++)if(!g.Roll())throw new System.Exception("Roll "+i);
    if(d.bud!=2100000 || d.joints!=2100000 || g.Roll())throw new System.Exception("Case");
    d.goldenJoints=1;d.selectedSmokeTool=0;
    if(!g.Smoke() || d.vibes!=100000 || d.smoked!=1000 || d.goldenJoints!=0)throw new System.Exception("Rare payout");
    if(!g.Smoke() || d.vibes!=102100 || d.smoked!=3100)throw new System.Exception("Regular payout");
    if(GameManager.PriceAt(UpgradeType.Tractor,0)!=31500000)throw new System.Exception("Tractor");
}
finally{UnityEngine.JsonUtility.FromJsonOverwrite(before,d);}
int sum=0;
foreach(UpgradeType type in System.Enum.GetValues(typeof(UpgradeType)))
    for(int tier=0;tier<GameManager.MaxLevel(type);tier++)sum+=GameManager.PriceAt(type,tier);
if(sum<2*GameData.Goal || sum>=3*GameData.Goal)throw new System.Exception("Upgrade budget");
if(GameManager.PriceAt(UpgradeType.Harvesting,0)!=500)throw new System.Exception("Pitchfork");
new {allUpgrades=sum}
