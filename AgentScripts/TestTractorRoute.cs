using UnityEngine;
using SmokeYourHeartOut;
int turns=0;
for(int level=1;level<=10;level++)
{
    int span=Mathf.FloorToInt((level<=6?3+.75f*level:8+(level-7))*1.45f/1.02f);
    var active=new System.Collections.Generic.HashSet<int>();
    foreach(int row in new[]{0,span-1,span,span*4+1,2099})
        foreach(int col in new[]{978,999,1010})active.Add(row*2000+col);
    var path=new TractorRoute(id=>!active.Contains(id));
    path.Plan(level);
    int previous=1,changes=0;
    for(int j=0;j<16000 && !path.Done;j++)
    {
        path.Plan(level);
        var old=path.Position;
        path.Move(.25f);
        if(Vector3.Distance(old,path.Position)>.251f || Mathf.Abs(path.Position.x)>27)throw new System.Exception("Jump or empty margin "+path.Position);
        if(!path.Turning)
        {
            int direction=path.Heading<0?1:-1;
            if(direction!=previous){turns++;changes++;previous=direction;}
        }
        float reach=level<=6?3+.75f*level:8+(level-7);
        active.RemoveWhere(id=>Vector3.Distance(path.Position,new Vector3((id%2000-999.5f)*.88f,.11f,-.35f+id/2000*1.02f))<reach);
    }
    if(!path.Done || active.Count>0 || changes<2)throw new System.Exception("Missed crops tier "+level+" left "+active.Count+" at "+path.Position);
}
"All 10 tiers cleared fragmented crops including the last row, turns "+turns
