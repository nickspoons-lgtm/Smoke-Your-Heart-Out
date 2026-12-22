if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
if(!g.Paused || !g.HUD.PauseOpen)throw new System.Exception("Open pause first");
var audio=SmokeYourHeartOut.JuiceSystem.Instance;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var radio=UnityEngine.GameObject.Find("Porch radio");
var system=UnityEngine.EventSystems.EventSystem.current;
System.Action<string> click=name=>{
    UnityEngine.Canvas.ForceUpdateCanvases();
    var target=UnityEngine.GameObject.Find(name);
    var pointer=new UnityEngine.EventSystems.PointerEventData(system);
    pointer.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,target.transform.position);
    var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
    system.RaycastAll(pointer,hits);
    if(hits.Count==0 || hits[0].gameObject!=target)throw new System.Exception("Not clickable "+name+" "+string.Join(",",hits.ConvertAll(h=>h.gameObject.name)));
    UnityEngine.EventSystems.ExecuteEvents.Execute(target,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
};
int checks=0;
foreach(var slider in radio.GetComponentsInChildren<UnityEngine.UI.Slider>())
{
    float saved=slider.value;
    foreach(float target in new[]{0f,.25f,.5f,1f,saved})
    {
        slider.value=target;
        string field=slider.name=="Music Volume"?"_musicVolume":slider.name=="SFX Volume"?"_sfxSource":"_ambientSource";
        var result=audio.GetType().GetField(field,flags).GetValue(audio);
        float actual=result is float f ? f : ((UnityEngine.AudioSource)result).volume;
        if(UnityEngine.Mathf.Abs(target-actual)>.001f)throw new System.Exception(slider.name);
        checks++;
    }
}
if(checks!=15)throw new System.Exception("Slider count");
int balance=g.Data.vibes;
click("Restart");
if(!UnityEngine.GameObject.Find("New farm warning") || !g.Paused)throw new System.Exception("No warning");
await System.Threading.Tasks.Task.Delay(130);click("Keep farm");await System.Threading.Tasks.Task.Delay(130);
click("Restart");
g.HUD.TogglePause();
if(!g.HUD.PauseOpen || !g.Paused || g.Data.vibes!=balance || UnityEngine.GameObject.Find("New farm warning"))throw new System.Exception("Cancel");
await System.Threading.Tasks.Task.Delay(130);click("Resume");
if(g.HUD.PauseOpen || g.Paused || !UnityEngine.GameObject.Find("Gameplay HUD"))throw new System.Exception("Resume");
new {checks,balance,g.Paused}


