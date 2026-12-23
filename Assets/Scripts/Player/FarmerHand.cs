using System.Collections.Generic;
using UnityEngine;

namespace SmokeYourHeartOut
{
    // A hand is a single deformable surface batch. Local +Z runs from wrist
    // to fingertips and +Y is the back of the hand. Bend around the local X axis.
    internal sealed class FarmerHand
    {
        const int Sides=16;
        static readonly float[] Lengths={.578f,.639f,.591f,.465f};
        static readonly float[] Widths={.113f,.118f,.109f,.095f};
        static readonly float[] Stations={0,.08f,.18f,.33f,.406f,.45f,.48f,.52f,.61f,.68f,.72f,.75f,.79f,.86f,.91f,.949f,.981f,1};
        static readonly float[] Radii={1.13f,1.11f,1.05f,.94f,.98f,1,.97f,.93f,.87f,.86f,.91f,.89f,.84f,.81f,.76f,.65f,.43f,.025f};
        readonly List<Vector3> points=new(2100);
        readonly List<Color> colors=new(2100);
        readonly List<int> faces=new(12000);
        readonly Mesh mesh;
        readonly float mirror;
        bool built;
        float lastSpread,lastFold;
        float lastCurl=-1,lastPinch=-1,lastCradle=-1,lastNeck=-1;
        static readonly Color skin=new(.53f,.307f,.223f,0);
        static readonly Color warm=new(.545f,.268f,.204f,0);
        static readonly Color nail=new(.653f,.384f,.297f,1f);

        public FarmerHand(Transform root, bool left, Material finish)
        {
            mirror=left ? -1 : 1;
            mesh=new Mesh { name=left ? "Supporting hand" : "Working hand" };
            mesh.MarkDynamic();
            root.GetComponent<MeshFilter>().sharedMesh=mesh;
            root.GetComponent<MeshRenderer>().sharedMaterial=finish;
            Pose(0,0);
        }

        void Point(Vector3 point,Color paint)
        {
            points.Add(point);
            if(!built) colors.Add(paint);
        }

        void Stitch(int count,bool wrap=true)
        {
            if(built) return;
            int first=points.Count-count*2;
            for(int i=0;i<(wrap?count:count-1);i++)
            {
                int a=first+i,b=first+(i+1)%count;
                faces.Add(a);faces.Add(b);faces.Add(a+count);
                faces.Add(b);faces.Add(b+count);faces.Add(a+count);
            }
        }

        void Palm(float z,float width,float depth,float rise,float shade)
        {
            bool join=points.Count>0;
            for(int i=0;i<Sides;i++)
            {
                float a=i*Mathf.PI*2/Sides;
                float x=Mathf.Cos(a), y=Mathf.Sin(a);
                float ridge=Mathf.Max(0,y)*Mathf.SmoothStep(0,1,(z+.25f)*2);
                float bone=Mathf.Cos(4*Mathf.PI*(x+.24f));
                float tendon=.017f*ridge*bone;
                float knuckle=Mathf.Clamp01(1-Mathf.Abs(z-.29f)*9f)*ridge;
                tendon+=.024f*knuckle;
                // Full thenar pad at the thumb side and a taper toward the little finger.
                float outside=x*mirror;
                float pad=Mathf.Clamp01(1-Mathf.Abs(z-.04f)*3.8f)*Mathf.Max(0,-outside);
                float flare=width+.051f*pad-.032f*Mathf.Max(0,outside);
                float depthBias=.036f*pad-.024f*ridge*Mathf.Max(0,outside);
                float flat=Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),.68f);
                Point(new Vector3(x*flare,flat*(depth+depthBias)+rise+tendon,z-.049f*outside),
                    Color.Lerp(warm,skin,.66f+.28f*y-.64f*knuckle)*(shade*(1-.18f*x*x+.073f*ridge*bone)));
            }
            if(join) Stitch(Sides);
        }

        void Digit(int index,float curl,float pinch)
        {
            bool thumb=index==4;
            // The narrow neck seats diagonally across the fingers. The long index
            // finger hooks around it while the little finger stays extended.
            if(!thumb)curl+=lastNeck*(index==0?.16f:index==1?.026f:index==3?-.05f:0);
            float x=(index-1.5f)*.226f;
            float width=thumb?.145f:Widths[index];
            float length=thumb?.55f:Lengths[index];
            float hook=Mathf.Clamp01(curl*(.98f+.05f*index)+pinch*(index<1?.04f:index==1?.13f:.58f));
            Vector3 center=thumb ? new Vector3(-.257f*mirror,.024f,.054f) :
                new Vector3(x*mirror,.015f-.067f*x*x,.272f-.069f*x);
            float angle=thumb ? Mathf.Lerp(-28,8,curl)+pinch*9 : 5+hook*53;
            float yaw=thumb ? Mathf.Lerp(-33,-23,curl)+pinch*37 : x*(11-28*lastCradle)*(1-hook);
            // Keep the wider leaf wrap clear of the middle finger.
            if(index==0) yaw-=lastSpread*7;
            if(index==1) yaw+=lastSpread*4;
            if(thumb)
            {
                angle=Mathf.Lerp(angle,54,lastCradle);
                yaw=Mathf.Lerp(yaw,8,lastCradle);
                yaw=Mathf.Lerp(yaw,-16+14*pinch,lastFold);
                angle=Mathf.Lerp(angle,-31+10*pinch,lastFold);
                length+=.091f*lastFold;
            }
            Quaternion spread=Quaternion.Euler(0,yaw*mirror,thumb?mirror*35*(1-lastCradle):0);
            float previous=0;
            int root=points.Count;
            for(int j=0;j<Stations.Length;j++)
            {
                float t=Stations[j];
                float middle=Mathf.SmoothStep(0,1,(t-.31f)/.26f);
                float distal=Mathf.SmoothStep(0,1,(t-.63f)/.22f);
                float flex=thumb ? (18+32*curl+13*pinch)*middle+12*distal :
                    (8+hook*62)*middle+(6+hook*33)*distal;
                Quaternion rot=spread*Quaternion.Euler(angle+flex,0,0);
                center+=rot*Vector3.forward*((t-previous)*length);
                previous=t;

                float radius=width*Radii[j];
                for(int k=0;k<Sides;k++)
                {
                    float a=k*2*Mathf.PI/Sides, y=Mathf.Sin(a);
                    float crease=(j==5 || j==11) ? .11f*Mathf.Abs(y) : 0;
                    float shade=Mathf.Lerp(.71f,1,Mathf.Clamp01(t*3))*(.96f+.067f*y-crease);
                    var tint=Color.Lerp(skin,warm,Mathf.Clamp01(t*.73f+crease*2));
                    Point(center+rot*new Vector3(radius*Mathf.Cos(a),radius*y*1.05f,0),tint*shade);
                }
                if(j>0) Stitch(Sides);
            }
            // Follow the surface rings exactly to keep the nail on the moving fingertip.
            for(int j=0;j<6;j++)
            {
                int dorsal=root+(j+11)*Sides+Sides/4;
                Vector3 outward=(points[dorsal]-points[dorsal+8]).normalized;
                for(int k=-2;k<=2;k++)
                {
                    float end=j==0?.18f:j==5?.28f:.77f;
                    int side=k<0 ? -1 : 1;
                    int start=dorsal+side;
                    float fraction=Mathf.Abs(k)==2 ? end : 0;
                    var p=k==0 ? points[dorsal] : Vector3.Lerp(points[start],points[start+side],fraction);
                    float bed=1-.25f*k*k;
                    float bevel=(j==0||j==5)?.003f:.006f;
                    var tone=Color.Lerp(nail,new Color(.735f,.498f,.416f,1),j==5?.83f:j*.032f);
                    Point(p+outward*(.005f+bevel*bed),Color.Lerp(new Color(.52f,.27f,.205f,1),tone,.43f+.57f*bed));
                }
                if(j>0) Stitch(5,false);
            }
        }

        public void Pose(float curl,float pinch,float cradle=0,float neck=0,float spread=0,float folding=0)
        {
            if(Mathf.Abs(lastSpread-spread)<.002f && Mathf.Abs(lastFold-folding)<.002f && Mathf.Abs(lastNeck-neck)<.002f && Mathf.Abs(lastCurl-curl)<.002f && Mathf.Abs(lastPinch-pinch)<.002f && Mathf.Abs(lastCradle-cradle)<.002f) return;
            lastSpread=spread;lastFold=folding;lastCurl=curl;lastPinch=pinch;lastCradle=cradle;lastNeck=neck;
            points.Clear();
            Palm(-.56f,.375f,.32f,0,.54f);
            Palm(-.34f,.372f,.31f,0,.75f);
            Palm(-.215f,.406f,.31f,.003f,.95f);
            Palm(-.059f,.463f,.296f,.008f,1);
            Palm(.092f,.489f,.268f,.014f,1);
            Palm(.229f,.48f,.225f,.023f,.98f);
            Palm(.303f,.458f,.181f,.015f,.94f);
            Palm(.356f,.42f,.113f,0,.89f);
            Palm(.375f,.34f,.012f,-.01f,.82f);
            for(int i=0;i<5;i++) Digit(i,curl,pinch);
            mesh.SetVertices(points);
            if(!built)
            {
                // Bind texture coordinates to the relaxed hand once. The skin
                // grain and creases then move with the flexing vertices.
                var map=new List<Vector3>(points.Count);
                for(int i=0;i<points.Count;i++)
                {
                    Vector3 p=points[i];
                    map.Add(new Vector3(p.x*mirror,p.z,p.y));
                }
                mesh.SetUVs(0,map);
                mesh.SetColors(colors);
                mesh.SetTriangles(faces,0);
                mesh.bounds=new Bounds(Vector3.zero,Vector3.one*2.5f);
                built=true;
            }
            mesh.RecalculateNormals();
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
