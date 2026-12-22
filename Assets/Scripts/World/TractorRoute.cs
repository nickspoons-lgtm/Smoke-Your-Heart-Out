using UnityEngine;

namespace SmokeYourHeartOut
{
    // Distance along the crop rows, with a semicircle connecting adjacent passes.
    // The tractor's visual faces the local -Z axis of the controller.
    public sealed class TractorRoute
    {
        public const float Edge=(FarmWorld.PlantsPerRow-1)*MillionPlantFieldRenderer.SpacingX*.5f-1.1f;
        public const float Last=FarmWorld.RowStart+(FarmWorld.CropRows-1)*MillionPlantFieldRenderer.SpacingZ;
        int direction=1, advance=1;
        float origin, radius, angle, destination;
        public bool Turning => radius>0;
        public float Curvature => Turning ? -direction*advance/radius : 0;
        public float Heading { get; private set; }=-90;
        public Vector3 Position { get; private set; }=new(-23.5f,.02f,FarmWorld.RowStart);

        public void Move(float distance,int level)
        {
            Vector3 p=Position;
            if (!Turning)
            {
                p.x=Mathf.MoveTowards(p.x,direction*Edge,distance);
                if (p.x==direction*Edge)
                {
                    origin=p.z;
                    float boundary=advance>0 ? Last : FarmWorld.RowStart;
                    float remaining=Mathf.Abs(boundary-origin);
                    // Spread any fractional final swath over the remaining passes.
                    float width=Mathf.Clamp(GameManager.TractorRange(level)*1.45f,6,level<=4?11:21);
                    int passes=Mathf.Max(1,Mathf.RoundToInt(remaining/width));
                    // A changed reach must still overlap the previous swath.
                    passes=Mathf.Max(passes,Mathf.CeilToInt(remaining/(1.95f*GameManager.TractorRange(level))));
                    destination=passes==1 ? boundary : origin+advance*(remaining/passes);
                    radius=Mathf.Abs(destination-origin)*.5f;
                    angle=0;
                }
            }
            else
            {
                angle=Mathf.Min(Mathf.PI,angle+distance/radius);
                p.x=direction*(Edge+Mathf.Sin(angle)*radius);
                p.z=origin+advance*radius*(1-Mathf.Cos(angle));
                Heading=-direction*(90+advance*angle*Mathf.Rad2Deg);
                if (angle==Mathf.PI)
                {
                    p.x=direction*Edge;
                    p.z=destination;
                    direction=-direction;
                    Heading=-direction*90;
                    radius=0;
                    if (p.z==Last || p.z==FarmWorld.RowStart) advance=-advance;
                }
            }
            Position=p;
        }
    }
}
