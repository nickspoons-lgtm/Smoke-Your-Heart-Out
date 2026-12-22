if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
var p=g.Player;
var title=UnityEngine.GameObject.Find("Title Screen").GetComponent<UnityEngine.RectTransform>();
if(g.Started || !g.Paused || g.Data.smoked!=0 || g.Data.playSeconds>0)throw new System.Exception("Opening advanced gameplay");
var elements=title.GetComponentsInChildren<UnityEngine.UI.Text>();
var size=title.sizeDelta;
var formats=new[]{4f/3,16f/10,16f/9,21f/9,32f/9};
var original=title.rect.size;
try
{
    foreach(float aspect in formats)
    {
        float h=UnityEngine.Mathf.Sqrt(1920*1080/aspect);
        title.sizeDelta=new UnityEngine.Vector2(aspect*h,h)-original;
        UnityEngine.Canvas.ForceUpdateCanvases();
        foreach(var label in elements)
        {
            int lines=label.name=="Opening Caption"?2:1;
            if(label.cachedTextGenerator.lineCount!=lines || label.canvasRenderer.GetMesh().vertexCount==0)
                throw new System.Exception($"Layout {aspect}, {label.name}, {label.cachedTextGenerator.lineCount} lines");
        }
    }
}
finally
{
    title.sizeDelta=size;
    UnityEngine.Canvas.ForceUpdateCanvases();
}
var caption=UnityEngine.GameObject.Find("Opening Caption").GetComponent<UnityEngine.UI.Text>().text;
if(caption.Replace("\n"," ")!="The cops are investigating your farm, smoke the evidence before they can get to you.")throw new System.Exception("Caption changed");
var system=UnityEngine.EventSystems.EventSystem.current;
foreach(var button in title.GetComponentsInChildren<UnityEngine.UI.Button>())
{
    var pointer=new UnityEngine.EventSystems.PointerEventData(system);
    pointer.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
    var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
    system.RaycastAll(pointer,hits);
    if(!button.IsInteractable() || hits.Count==0 || hits[0].gameObject!=button.gameObject)
        throw new System.Exception("Unreachable "+button.name);
}
var start=UnityEngine.GameObject.Find("Start Button");
g.Data.tractor=0;
UnityEngine.EventSystems.ExecuteEvents.Execute(start,new UnityEngine.EventSystems.PointerEventData(system),UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
if(!g.Started || g.Paused || title.gameObject.activeSelf || !UnityEngine.GameObject.Find("Gameplay HUD") ||
   UnityEngine.Vector3.Distance(p.View.localPosition,new UnityEngine.Vector3(0,1.62f,0))>.001f ||
   p.View.GetComponent<UnityEngine.Camera>().fieldOfView!=72 ||
   UnityEngine.Quaternion.Angle(p.View.localRotation,UnityEngine.Quaternion.identity)>.01f)
    throw new System.Exception("Gameplay camera did not reset");
new {g.Started,formats=formats.Length,texts=elements.Length}
