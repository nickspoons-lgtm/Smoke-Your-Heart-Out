using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    public sealed class FarmLadder : MonoBehaviour
    {
        static readonly List<FarmLadder> all=new();
        float height;
        void OnEnable()=>all.Add(this);
        void OnDisable()=>all.Remove(this);
        internal static void Fit(Transform parent,Vector3 foot,float top,float yaw=0)
        {
            var frame=new GameObject("Climbable ladder").transform;
            frame.SetParent(parent,false);frame.localPosition=foot;
            frame.localRotation=Quaternion.Euler(0,yaw,0);
            frame.gameObject.AddComponent<FarmLadder>().height=top;
        }
        internal static FarmLadder Near(Vector3 feet)
        {
            foreach(var ladder in all)
            {
                Vector3 p=ladder.transform.InverseTransformPoint(feet);
                if(Mathf.Abs(p.x)<1.08f && p.z>(p.y>ladder.height-.3f?-1.12f:-.45f) && p.z<2.25f && p.y>-.3f && p.y<ladder.height+.41f)
                    return ladder;
            }
            return null;
        }
        internal bool Facing(Transform player)
        {
            Vector3 p=transform.InverseTransformPoint(player.position);
            return p.y<.4f && p.z>0 && p.z<1.1f && Mathf.Abs(p.x)<.54f &&
                Vector3.Dot(player.forward,transform.forward)<-.76f;
        }
        internal bool Step(CharacterController actor,float axis,float dt)
        {
            Vector3 p=transform.InverseTransformPoint(actor.transform.position);
            if(Mathf.Abs(p.x)>1.22f || Mathf.Abs(p.z)>2.4f)return true;
            // Align outside the lip before descending, clear it before stepping in.
            bool exit=p.y>=height+.012f && axis>0;
            float z=exit?-.24f:.64f;
            var target=new Vector3(0,p.y,z);
            if(exit || (p.y>height-.22f && p.z<.59f))target.y=height+.052f;
            else if(Mathf.Abs(p.z-z)<.09f && Mathf.Abs(p.x)<.09f)
                target.y=Mathf.Clamp(p.y+axis*3.1f*dt,-.2f,height+.052f);
            actor.Move(Vector3.ClampMagnitude(transform.TransformVector(target-p),dt*3.5f));
            return exit && p.z<-.16f || axis<0 && p.y<.18f;
        }
    }
}
