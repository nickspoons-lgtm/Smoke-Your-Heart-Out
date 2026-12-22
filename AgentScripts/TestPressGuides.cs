if(!UnityEditor.SessionState.GetBool("SYHO.PreviewOnly",false))throw new System.Exception("Preview only");
var g=SmokeYourHeartOut.GameManager.Instance;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Pause the isolated preview first");
var bench=g.World.PressTable;
var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
var timer=bench.GetType().GetField("elapsed",flags);
var machine=bench.GetType().GetField("machine",flags).GetValue(bench);
var animate=machine.GetType().GetMethod("Animate",flags|System.Reflection.BindingFlags.Public);
var root=bench.transform.Find("Animated Farm Press");
var head=root.Find("Sliding head");
var coil=root.Find("Tension coil").GetComponent<UnityEngine.MeshFilter>().sharedMesh;
int peak=0;
for(int i=0;i<=100;i++)
{
    animate.Invoke(machine,new object[]{i*.01f,i<100});
    var vertices=coil.vertices;
    float start=vertices[0].y;
    float end=vertices[vertices.Length-8].y;
    if(UnityEngine.Mathf.Abs(start-head.localPosition.y-.042f)>.0001f ||
        UnityEngine.Mathf.Abs(end-.433f)>.0001f || end-start<8*.0102f)
        throw new System.Exception("Spring clearance at "+i);
    int on=0;
    foreach(UnityEngine.Transform child in root)
        if(child.name=="Load lamp" && child.gameObject.activeSelf)on++;
    if((i==0 || i==100) && on!=0)throw new System.Exception("Load lights stuck");
    peak=System.Math.Max(on,peak);
}
if(peak!=5)throw new System.Exception("Never hit full pressure");
timer.SetValue(bench,SmokeYourHeartOut.BarnPress.Duration);
new {peak,coil.vertexCount}
