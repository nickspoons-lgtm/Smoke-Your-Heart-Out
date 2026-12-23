using UnityEngine;
using SmokeYourHeartOut;
using System.Reflection;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Use only in a preview farm");
var g=GameManager.Instance;
if(!g.Paused||g.Player.enabled)throw new System.Exception("Pause and disable the player before running");
var d=g.Data;
var hud=g.HUD;
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
var readouts=hud.GetType().GetMethod("UpdateReadouts",flags);
var remaining=g.GetType().GetField("portableRemaining",flags);
var plates=(FieldIllustration[])hud.GetType().GetField("_selection",flags).GetValue(hud);
var belt=GameObject.Find("Tool belt").GetComponent<RectTransform>();
var keys=GameObject.Find("Movement").GetComponent<RectTransform>();
var a=new Vector3[4];
var b=new Vector3[4];
float clearance=Screen.width;
int tests=0;
for(int mask=0;mask<8;mask++)
{
    d.bong=mask&1;
    d.rig=(mask>>1)&1;
    d.portablePress=(mask&4)!=0;
    for(int step=0;step<(d.portablePress?3:1);step++)
    {
        remaining.SetValue(g,step==1?.16f:0f);
        g.SelectSmokeTool(d.rig>0?SmokeTool.Rig:d.bong>0?SmokeTool.Bong:SmokeTool.Joint);
        readouts.Invoke(hud,new object[]{g});
        Canvas.ForceUpdateCanvases();
        int expected=step==1?2:d.rig>0?3:d.bong>0?1:0;
        for(int i=0;i<4;i++)
        {
            if(plates[i].isActiveAndEnabled!=(i==expected))
                throw new System.Exception($"Selection error in loadout {mask}, phase {step}, slot {i}");
        }
        belt.GetWorldCorners(a);
        keys.GetWorldCorners(b);
        clearance=Mathf.Min(clearance,b[0].x-a[3].x-.074f*(a[1].y-a[0].y));
        tests++;
    }
}
if(clearance<=0)throw new System.Exception("Tool belt overlaps movement keys");
new {tests,clearance,Screen.width,Screen.height}
