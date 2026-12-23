using UnityEngine;
using SmokeYourHeartOut;
if(!SaveSystem.PreviewOnly)throw new System.Exception("Preview only");
var g=GameManager.Instance;
var d=g.Data;
if(!g.Paused || g.Player.enabled)throw new System.Exception("Paused preview only");
int savedTool=d.harvesting,savedReach=d.reach;
float[] bases={5,5.25f,6,6.75f,7.5f,8.25f,9,12,17};
float[] bonuses={0,1.5f,3.5f,6,9,13};
int tested=0;
try
{
    for(int i=0;i<bases.Length;i++)
    for(int j=0;j<bonuses.Length;j++)
    {
        d.harvesting=i;d.reach=j;
        if(g.HandReach!=bases[i]+bonuses[j])throw new System.Exception("Incorrect reach at "+i+" / "+j);
        tested++;
    }
}
finally {d.harvesting=savedTool;d.reach=savedReach;}
tested
