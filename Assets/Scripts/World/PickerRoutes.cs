using UnityEngine;
using System.Collections.Generic;

namespace SmokeYourHeartOut
{
    // Static yard only. Field targets change on every cut, so keep their direct route cheap.
    internal static class PickerRoutes
    {
        static Bounds Block(float left,float back,float right,float front)
            =>new(new Vector3((left+right)/2,0,(back+front)/2),new Vector3(right-left,6,front-back));

        // Ground footprints include clearance for the lid, claws and tracks.
        static readonly Bounds[] walls={
            Block(-45.5f,-29.6f,-26.5f,-14.4f), // barn
            Block(-70.5f,-29,-54.8f,-15.8f),    // house, porch and workshop
            Block(-56.9f,-27,-46.5f,-19.5f),    // tanks
            Block(-43.8f,-66.5f,-28.2f,-55.3f), // Cheefas Spot
            Block(-25.7f,-18.3f,-15,-11.4f),   // equipment
            Block(-26,-23.4f,-12,-20.6f),
            Block(-71,-34.4f,-47.1f,-31.6f),Block(-26,-34.4f,71,-31.6f),
            Block(-4.95f,-22.9f,4.95f,-11.35f),
            Block(-54.5f,-62,-51.8f,-47),Block(-53,-62,-41,-59.5f),
            Block(-71,-33,-68,-9),Block(68,-33,71,-9),
            Block(-13.8f,-15.5f,-10.6f,-9.6f),Block(10.6f,-15.5f,13.8f,-11.9f)
        };
        static readonly Vector3[] corners;
        static readonly float[,] lengths;
        static readonly float[] approach;
        static PickerRoutes()
        {
            var points=new List<Vector3>();
            foreach(var box in walls)
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                {
                    Vector3 p=box.center+new Vector3(x*(box.extents.x+.24f),0,z*(box.extents.z+.24f));
                    if(!Inside(p))points.Add(p);
                }
            corners=points.ToArray();
            int n=corners.Length;
            lengths=new float[n,n];approach=new float[n];
            for(int i=0;i<n;i++)for(int j=0;j<n;j++)
                lengths[i,j]=Clear(corners[i],corners[j])?Vector3.Distance(corners[i],corners[j]):float.PositiveInfinity;
            for(int k=0;k<n;k++)for(int i=0;i<n;i++)for(int j=0;j<n;j++)
                lengths[i,j]=Mathf.Min(lengths[i,j],lengths[i,k]+lengths[k,j]);
        }
        static bool Inside(Vector3 p)
        {
            foreach(var box in walls)if(box.Contains(p))return true;
            return false;
        }
        internal static bool Clear(Vector3 a,Vector3 b)
        {
            if(Mathf.Min(a.z,b.z)>-9)return true;
            var ray=new Ray(a,b-a);
            float length=(b-a).magnitude;
            foreach(var box in walls)if(box.IntersectRay(ray,out float hit) && hit<=length)return false;
            return true;
        }
        internal static Vector3 Meet(Vector3 p)
        {
            p.y=0;
            if(!Inside(p))return p;
            if(walls[0].Contains(p))return new(-39,0,-13);
            if(walls[1].Contains(p))return new(-59,0,-14);
            if(walls[3].Contains(p))return new(-37.5f,0,-54);
            float best=float.PositiveInfinity;
            Vector3 nearest=default;
            foreach(var c in corners)if((c-p).sqrMagnitude<best){nearest=c;best=(c-p).sqrMagnitude;}
            return nearest;
        }
        internal static Vector3 Next(Vector3 from,Vector3 to)
        {
            if(Clear(from,to))return to;
            float best=float.PositiveInfinity;
            Vector3 next=from;
            for(int i=0;i<corners.Length;i++)
                approach[i]=Clear(from,corners[i])?Vector3.Distance(from,corners[i]):float.PositiveInfinity;
            for(int j=0;j<corners.Length;j++)
            {
                if(!Clear(corners[j],to))continue;
                float end=Vector3.Distance(corners[j],to);
                for(int i=0;i<corners.Length;i++)
                {
                    float cost=approach[i]+lengths[i,j]+end;
                    if(cost>=best || approach[i]<.04f)continue;
                    best=cost;next=corners[i];
                }
            }
            return next;
        }
    }
}