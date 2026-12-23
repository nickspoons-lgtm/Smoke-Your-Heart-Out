using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;var d=g.Data;
var before=UnityEngine.JsonUtility.ToJson(d);
try
{
    d.silo=1;d.press=1;d.tractor=6;
    var milestones=new (UpgradeType type,int required)[]{
        (UpgradeType.Bong,1000),(UpgradeType.AutoRoller,4200),(UpgradeType.Rig,21000),
        (UpgradeType.Jetpack,84000),(UpgradeType.Fleet,210000),(UpgradeType.PortablePress,420000),
        (UpgradeType.Truck,840000),(UpgradeType.Combine,37800000),
        (UpgradeType.Silo,42000),(UpgradeType.Press,10500),(UpgradeType.Tractor,31500000)
    };
    foreach(var entry in milestones)
    {
        if(entry.type==UpgradeType.Silo)d.silo=0;
        if(entry.type==UpgradeType.Press)d.press=0;
        if(entry.type==UpgradeType.Tractor)d.tractor=0;
        d.smoked=entry.required-1;
        if(g.DeviceRequirement(entry.type)=="")throw new System.Exception("Early unlock "+entry.type);
        d.smoked++;
        if(g.DeviceRequirement(entry.type)!="")throw new System.Exception("Late unlock "+entry.type);
    }
    d.harvestCrate=d.jointCase=d.autoRoller=d.lungs=d.rolling=d.bong=8;
    if(g.HarvestCapacity!=4200000 || g.JointCapacity!=2100000 || g.RollerCapacity!=4200000)throw new System.Exception("Max storage");
    d.bud=4200000;d.joints=d.goldenJoints=d.goldenBud=d.smoked=d.vibes=0;
    for(int i=0;i<500;i++)if(!g.Roll())throw new System.Exception("Roll "+i);
    if(d.bud!=2100000 || d.joints!=2100000 || g.Roll())throw new System.Exception("Case");
    d.goldenJoints=1;d.selectedSmokeTool=0;
    if(!g.Smoke() || d.vibes!=100000 || d.smoked!=1000 || d.goldenJoints!=0)throw new System.Exception("Rare payout");
    if(!g.Smoke() || d.vibes!=104200 || d.smoked!=3100)throw new System.Exception("Regular payout");
    if(GameManager.PriceAt(UpgradeType.Tractor,0)!=31500000)throw new System.Exception("Tractor");
}
finally{UnityEngine.JsonUtility.FromJsonOverwrite(before,d);}
int sum=0;
foreach(UpgradeType type in System.Enum.GetValues(typeof(UpgradeType)))
    for(int tier=0;tier<GameManager.MaxLevel(type);tier++)sum+=GameManager.PriceAt(type,tier);
if(sum<2*GameData.Goal || sum>=3*GameData.Goal)throw new System.Exception("Upgrade budget");
if(GameManager.PriceAt(UpgradeType.Harvesting,0)!=500*2)throw new System.Exception("Pitchfork");
new {allUpgrades=sum}
