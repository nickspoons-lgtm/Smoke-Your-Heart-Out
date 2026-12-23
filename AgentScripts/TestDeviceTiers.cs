using SmokeYourHeartOut;
using UnityEngine;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Started || !g.Paused || g.Player.enabled || d.smoked!=0)throw new System.Exception("Use a fresh paused farm");
d.vibes=100000000;
System.Action<UpgradeType,float,float> buyAll=(type,x,z)=>{
    g.Player.transform.SetPositionAndRotation(new Vector3(x,.1f,z),Quaternion.Euler(0,180,0));
    g.Player.View.localRotation=Quaternion.identity;
    g.HUD.SetShop(true);
    var button=GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>();
    for(int i=0;i<GameManager.MaxLevel(type);i++){
        int before=d.vibes;
        button.onClick.Invoke();
        if(g.UpgradeLevel(type)!=i+1 || before-d.vibes!=GameManager.PriceAt(type,i))throw new System.Exception(type+" price at "+i);
    }
    if(button.interactable)throw new System.Exception(type+" still available");
    g.HUD.SetShop(false);
    g.SetPaused(true);
};
buyAll(UpgradeType.Jetpack,FlightStand.Site.x,FlightStand.Site.z+1.75f);
buyAll(UpgradeType.Press,-39.18f,-12.22f);
buyAll(UpgradeType.Bong,-18.98f,-12.58f);
buyAll(UpgradeType.Rig,-21,-12.58f);
var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
foreach(var spec in new[]{("RollSeconds",0,10),("JointSeconds",0,10),("BongSeconds",1,10),("RigSeconds",1,8),("HarvestSeconds",0,8)}){
    var seconds=(System.Func<int,float>)typeof(GameManager).GetMethod(spec.Item1,flags).CreateDelegate(typeof(System.Func<int,float>));
    for(int level=spec.Item2+1;level<=spec.Item3;level++)
        if(seconds(level)>=seconds(level-1) || seconds(level)<=0)throw new System.Exception(spec.Item1+" at "+level);
}
d.harvestCrate=d.jointCase=8;
d.lungs=d.rolling=10;
d.bud=48300;d.vibes=0;
g.SelectSmokeTool(SmokeTool.Joint);
if(!g.Roll() || d.joints!=16800 || !g.Smoke() || d.vibes!=16800)throw new System.Exception("Joints");
g.SelectSmokeTool(SmokeTool.Bong);
if(!g.Smoke() || d.bud!=21000 || d.vibes!=27300)throw new System.Exception("Bong");
d.portablePress=true;
if(!g.Press() || d.concentrate!=21000 || !g.Dab() || d.smoked!=48300 || d.vibes!=90300)throw new System.Exception("Rig");
new {d.jetpack,d.rolling,d.lungs,d.bong,d.press,d.rig,d.smoked,d.vibes}
