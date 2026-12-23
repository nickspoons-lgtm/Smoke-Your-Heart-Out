if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
var p=g.Player;
if(!g.HUD.ShopOpen || !g.AtBarn || d.tobaccoLevel!=0)throw new System.Exception("Start at a fresh counter");
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var buttons=(UnityEngine.UI.Button[])g.HUD.GetType().GetField("_upgradeButtons",flags).GetValue(g.HUD);
var travel=p.GetType().GetMethod("Travel",flags);
System.Action trip=()=>travel.Invoke(p,new object[]{g});
d.vibes=11;
g.BuyTicket();
if(d.vibes!=11 || d.barnTickets!=0)throw new System.Exception("Insufficient funds");
d.vibes=3000000;
buttons[10].onClick.Invoke();
if(d.barnTickets!=1 || d.vibes!=2999880)throw new System.Exception("Ticket purchase");
g.HUD.SetShop(false);
trip();
if(!g.AtBarn || d.barnTickets!=1)throw new System.Exception("No free return");
var row=new UnityEngine.Vector3(115,.12f,48);
p.transform.position=row;
trip();
if(!g.AtBarn || d.barnTickets!=0 || !p.ReturnReady)throw new System.Exception("Fare");
trip();
if(p.transform.position!=row || p.ReturnReady)throw new System.Exception("Return");
trip();
if(p.transform.position!=row)throw new System.Exception("Reused ticket");
g.BuyTicket();
if(d.barnTickets!=0)throw new System.Exception("Field purchase");
p.transform.position=g.World.Shop.Ledger+new UnityEngine.Vector3(0,-1.08f,1.8f);
p.View.LookAt(g.World.Shop.Ledger);
g.HUD.SetShop(true);
for(int level=0;level<=3;level++)
{
    buttons[9].onClick.Invoke();
    if(!g.UseTobacco() || g.AdrenalineSeconds!=new[]{45,60,90,120}[level] || d.tobacco!=0)throw new System.Exception("Timed boost "+level);
    if(level<3)buttons[11].onClick.Invoke();
    if(d.tobaccoLevel!=System.Math.Min(level+1,3))throw new System.Exception("Baco upgrade");
    var tick=g.GetType().GetMethod("TickTobacco",flags);
    tick.Invoke(g,new object[]{g.AdrenalineSeconds});
    tick.Invoke(g,new object[]{SmokeYourHeartOut.GameManager.BreakDuration});
}
g.BuyTicket();
var saved=UnityEngine.JsonUtility.ToJson(d,true);
var reload=UnityEngine.JsonUtility.FromJson<SmokeYourHeartOut.GameData>(saved);
if(reload.barnTickets!=1 || reload.tobaccoLevel!=3)throw new System.Exception("Save");
var old=UnityEngine.JsonUtility.FromJson<SmokeYourHeartOut.GameData>("{\"tobacco\":3,\"bong\":6}");
if(old.barnTickets!=0 || old.tobaccoLevel!=0 || old.tobacco!=3 || old.bong!=6)throw new System.Exception("Old save");
int before=d.vibes;
g.BuyTobacco();
if(g.Boosted || before-d.vibes!=180 || !buttons[9].gameObject.activeInHierarchy || buttons[11].gameObject.activeInHierarchy)throw new System.Exception("Packet access");
foreach(int expected in new[]{4,6,9})
{
    buttons[23].onClick.Invoke();
    if(g.Tolerance!=expected)throw new System.Exception("Tolerance "+expected);
}
d.tobacco=10;
for(int i=0;i<9;i++)
{
    if(!g.UseTobacco() || g.NicSick)throw new System.Exception("Early sickness");
    g.GetType().GetMethod("TickTobacco",flags).Invoke(g,new object[]{g.AdrenalineSeconds});
}
if(!g.UseTobacco() || !g.NicSick)throw new System.Exception("No penalty");
var result=new {d.barnTickets,d.vibes,d.tobaccoLevel,g.Boosted};
d.tobaccoLevel=0; d.barnTickets=0;
g.HUD.SetShop(false);
g.HUD.SetShop(true);
result
