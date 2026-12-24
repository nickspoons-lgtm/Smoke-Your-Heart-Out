using UnityEngine;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        enum LineState { Ready, Bud, Dabs, Empty, Full, Closed }
        Transform flag;
        Material flagPaint,signal;
        TextMesh legend;
        LineState showing,requested;
        float turn=1;
        bool flagReady;
        void BuildFlag(Transform housing,Material iron,Material brass)
        {
            var dial=Group(inlinePress,"Feed indicator");
            dial.localPosition=new(0,.897f,.764f);
            RoundedPart(housing,"Indicator bezel",new(0,.897f,.748f),new(.763f,.242f,.048f),brass);
            RoundedPart(housing,"Indicator recess",new(0,.897f,.772f),new(.724f,.212f,.033f),iron);
            for(int side=-1;side<=1;side+=2)
            {
                var pivot=new Vector3(.332f*side,.897f,.798f);
                PrimitivePart(housing,PrimitiveType.Cylinder,"Flag axle",pivot,new(.047f,.021f,.047f),brass).localRotation=Quaternion.Euler(90,0,0);
                RoundedPart(housing,"Screw slot",pivot+Vector3.forward*.022f,new(.032f,.007f,.003f),iron).localRotation=Quaternion.Euler(0,0,side*28);
            }
            flag=Group(dial,"Reversing flag");
            flag.localPosition=new(0,0,.048f);
            flagPaint=Keep(FarmWorld.Mat(new Color(.034f,.125f,.118f),.19f));
            flagPaint.EnableKeyword("_EMISSION");
            RoundedPart(flag,"Baked enamel",default,new(.607f,.169f,.022f),flagPaint);
            legend=Letter(flag,"SILO EMPTY",new(0,0,.014f),.548f,Palette.Cream);
            legend.transform.localRotation=Quaternion.Euler(0,180,0);
            signal=Keep(FarmWorld.Mat(Color.white,.18f));
            signal.EnableKeyword("_EMISSION");
            pilot.GetComponent<MeshRenderer>().sharedMaterial=signal;
        }

        void Inscribe(LineState state)
        {
            showing=state;
            bool bud=state==LineState.Bud,dabs=state==LineState.Dabs;
            legend.text=state switch {
                LineState.Bud=>"BUD",LineState.Dabs=>"DABS",LineState.Empty=>"SILO EMPTY",
                LineState.Full=>"SHOP FULL",LineState.Closed=>"SHOP CLOSED",_=>"READY"
            };
            legend.characterSize=1;
            var bounds=legend.GetComponent<MeshRenderer>().localBounds.size;
            legend.characterSize=Mathf.Min(.551f/Mathf.Max(bounds.x,.01f),.147f/Mathf.Max(bounds.y,.01f));
            Color tone=bud?new(.03f,.436f,.235f):dabs?new(.68f,.208f,.035f):new(.074f,.089f,.116f);
            flagPaint.color=tone;
            flagPaint.SetColor("_EmissionColor",tone*.27f);
            Color light=bud?new(.24f,1,.44f):new(1,.49f,.073f);
            signal.color=light;
            signal.SetColor("_EmissionColor",light*1.42f);
        }

        void ShowFlag(GameData d,float dt)
        {
            var state=!d.marketOwned?LineState.Closed:pressMotion>0?(passingBud?LineState.Bud:LineState.Dabs)
                :FreeShelves(d)==0?LineState.Full:d.siloBud<=0?LineState.Empty:LineState.Ready;
            if(!flagReady){flagReady=true;requested=state;Inscribe(state);}
            if(requested!=state)
            {
                requested=state;
                // A short-lived stop can reverse a flag before it has passed edge-on.
                turn=showing==state?1-Mathf.Min(.5f,turn):Mathf.Min(turn,1-turn);
            }
            if(turn>=1)return;
            turn=Mathf.Min(1,turn+dt/.245f);
            if(turn>=.5f && requested!=showing)Inscribe(requested);
            float pitch=180*(Mathf.SmoothStep(0,1,turn)-(turn>=.5f?1:0));
            flag.localRotation=Quaternion.Euler(pitch,0,0);
        }
    }
}
