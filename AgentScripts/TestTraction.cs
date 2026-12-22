if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
var t=g.World.Pickup;
if(!g.HUD.ShopOpen || !g.AtBarn || d.truck!=0 || d.traction!=0 || g.Player.enabled)throw new System.Exception("Fresh counter required");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var buttons=(UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD);
var upgrade=SmokeYourHeartOut.UpgradeType.Traction;
d.vibes=150000;
g.BuyUpgrade(upgrade);
if(d.traction!=0 || d.vibes!=150000 || buttons[14].interactable)throw new System.Exception("No pickup");
g.HUD.SetShop(false);g.Player.transform.position=new UnityEngine.Vector3(-27f,.1f,-10.67f);g.Player.transform.rotation=UnityEngine.Quaternion.Euler(0,180,0);g.Player.View.localRotation=UnityEngine.Quaternion.identity;g.HUD.SetShop(true);
UnityEngine.GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();UnityEngine.GameObject.Find("Accessories").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
for(int tier=1;tier<=4;tier++)
{
    if(!UnityEngine.GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>().interactable)throw new System.Exception("Unavailable tires");
    int before=d.vibes;
    UnityEngine.GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    if(d.traction!=tier || before-d.vibes!=new[]{0,180,650,2400,8500}[tier])throw new System.Exception("Price "+tier);
}
if(UnityEngine.GameObject.Find("Buy display item").GetComponent<UnityEngine.UI.Button>().interactable)throw new System.Exception("Over cap");
if(UnityEngine.JsonUtility.FromJson<SmokeYourHeartOut.GameData>(UnityEngine.JsonUtility.ToJson(d)).traction!=4)throw new System.Exception("Save");
g.HUD.SetShop(false);
g.Player.transform.position=t.transform.TransformPoint(new UnityEngine.Vector3(0,.12f,2));
if(!t.Toggle(g))throw new System.Exception("Enter");
var speed=t.GetType().GetField("speed",flags);
var slip=t.GetType().GetField("slip",flags);
var steer=t.GetType().GetField("steer",flags);
var origin=new UnityEngine.Vector3(130,0,170);
d.truck=4;
var report=new System.Collections.Generic.List<string>();
float wetness=UnityEngine.Shader.GetGlobalFloat("_FarmRain");
try
{
    for(int rain=0;rain<2;rain++)
    {
        UnityEngine.Shader.SetGlobalFloat("_FarmRain",rain);
        float previous=100,prevSlip=100;
        for(int tire=0;tire<=4;tire++)
        {
            d.traction=tire;
            t.transform.SetPositionAndRotation(origin,UnityEngine.Quaternion.identity);
            steer.SetValue(t,0f);slip.SetValue(t,0f);speed.SetValue(t,20f);
            for(int i=0;i<160;i++)t.Drive(g,0,0,true,0,.01f);
            float stop=t.transform.position.x-origin.x;
            if(stop<=0 || stop>=previous || t.Kmh!=0)throw new System.Exception("Braking "+stop);
            previous=stop;
            speed.SetValue(t,20f);
            for(int i=0;i<35;i++)t.Drive(g,1,1,false,0,.01f);
            float slide=(float)slip.GetValue(t);
            if(slide>=prevSlip || slide<0)throw new System.Exception("Corner slip "+slide);
            prevSlip=slide;
            report.Add($"rain {rain} tier {tire} stop {stop:F2} m slip {slide:F1} degrees");
        }
    }
}
finally
{
    UnityEngine.Shader.SetGlobalFloat("_FarmRain",wetness);
    speed.SetValue(t,0f);steer.SetValue(t,0f);slip.SetValue(t,0f);
    t.Toggle(g);g.SetPaused(true);
}
report.ToArray()
