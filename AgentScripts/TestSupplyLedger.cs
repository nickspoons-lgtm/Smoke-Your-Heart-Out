if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var d=g.Data;
var h=g.HUD;
if(!h.ShopOpen || !g.Paused || !g.AtBarn)throw new System.Exception("Open the isolated barn ledger");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var rows=(SmokeYourHeartOut.SupplyRow[])h.GetType().GetField("_entries",flags).GetValue(h);
var buttons=(UnityEngine.UI.Button[])h.GetType().GetField("_upgradeButtons",flags).GetValue(h);
var note=(UnityEngine.UI.Text)h.GetType().GetField("_receipt",flags).GetValue(h);
var price=(UnityEngine.UI.Text)h.GetType().GetField("_costNote",flags).GetValue(h);
var snapshot=UnityEngine.JsonUtility.ToJson(d);
System.Action refresh=()=>h.GetType().GetMethod("RefreshShop",flags).Invoke(h,new object[]{g});
int cases=0;
try
{
    d.smoked=0;
    d.coffeeVisit=(int)SmokeYourHeartOut.GameManager.Visit.Expected;
    d.carrotRow=d.eyeDrops=false;
    d.vibes=125;
    refresh();
    UnityEngine.Canvas.ForceUpdateCanvases();
    for(int i=0;i<rows.Length;i++)
    {
        if(!rows[i])continue;
        var rt=(UnityEngine.RectTransform)rows[i].transform;
        var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        pointer.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,rt.TransformPoint(rt.rect.center));
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
        if(hits.Count==0 || hits[0].gameObject.GetComponentInParent<SmokeYourHeartOut.SupplyRow>()!=rows[i])throw new System.Exception("Row blocked "+i);
        rows[i].OnPointerEnter(pointer);
        if(note.text.Length<12 || price.text.Length<5 || d.vibes!=125)throw new System.Exception("Preview "+i);
        if(i==5 && (buttons[i].interactable || !note.text.Contains("Lab")))throw new System.Exception("Lab directions");
        rows[i].OnPointerExit(pointer);
        cases++;
    }
    if(!buttons[10].interactable)throw new System.Exception("Ticket gated");
    if(cases!=12 || rows[4] || rows[14])throw new System.Exception("Equipment listed");
    var turn=UnityEngine.GameObject.Find("Turn ledger page").GetComponent<UnityEngine.UI.Button>();
    turn.onClick.Invoke();
    if(!UnityEngine.GameObject.Find("Buy tool 8") || rows[0].gameObject.activeSelf)throw new System.Exception("Tools page");
    turn.onClick.Invoke();
    d.lungs=SmokeYourHeartOut.GameManager.MaxLevel(SmokeYourHeartOut.UpgradeType.Lungs);refresh();
    if(rows[0].gameObject.activeSelf)throw new System.Exception("Maxed row");
    h.SetShop(false);h.SetShop(true);
    if(!note.text.Contains("Point") || !price.text.Contains("gold"))throw new System.Exception("Reopen");
}
finally
{
    UnityEngine.JsonUtility.FromJsonOverwrite(snapshot,d);
    h.SetShop(false);h.SetShop(true);
}
new {cases,d.vibes,restored=d.press==0 && d.rig==0}
