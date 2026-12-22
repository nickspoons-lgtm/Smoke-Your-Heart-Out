using UnityEngine;
using SmokeYourHeartOut;

int turns=0, complete=0;
float widest=0;
int max=GameManager.MaxLevel(UpgradeType.Tractor);
for(int trial=1;trial<=max+2;trial++)
{
    var path=new TractorRoute();
    bool reachedFar=false;
    for(int step=0;step<2500;step++)
    {
        int level=trial<=max ? trial : trial==max+1 ? Mathf.Min(max,1+step/35) : 1+(turns%max);
        path.Move(2*TractorRoute.Edge+1,level);
        if(!path.Turning) throw new System.Exception("Missing turn");
        var start=path.Position;
        float heading=path.Heading;
        for(int j=0;path.Turning && j<460;j++)
        {
            var last=path.Position;
            path.Move(.105f,level);
            Vector3 d=path.Position-last;
            float facing=Vector3.Dot(Quaternion.Euler(0,path.Heading,0)*Vector3.back,d.normalized);
            if(d.magnitude>.106f || (d.magnitude>.002f && facing<.997f)) throw new System.Exception("Turn slid or jumped");
            if(path.Position.z<FarmWorld.RowStart-.001f || path.Position.z>TractorRoute.Last+.001f) throw new System.Exception("Left rows");
        }
        float width=Mathf.Abs(path.Position.z-start.z);
        if(path.Turning || width<5 || width>1.98f*(level==6?14:level==5?10:4+level) || Mathf.Abs(Mathf.DeltaAngle(heading,path.Heading))<179.9f)
            throw new System.Exception("Turn width/heading "+width+" at "+start);
        widest=Mathf.Max(widest,width);
        turns++;
        if(path.Position.z==TractorRoute.Last) reachedFar=true;
        if(reachedFar && path.Position.z==FarmWorld.RowStart) {complete++;break;}
    }
}
if(complete!=max+2)throw new System.Exception("Incomplete sweep");
new {max,complete,turns,widest}
