using UnityEngine;
using static UnityEngine.Mathf;
using static SmokeYourHeartOut.Coachwork;

namespace SmokeYourHeartOut
{
    internal sealed partial class ChainSaw
    {
        Transform rail,nose;
        float length;
        Mesh chain;
        const int Count=48;
        const float Radius=.06f;
        // A cutter hooks outwards at the leading edge. Alternate the left and right set.
        static readonly Vector2[] Link={new(-.012f,-.004f),new(.012f,-.004f),new(.012f,.005f),
            new(.006f,.005f),new(.009f,.014f),new(-.004f,.011f),new(-.011f,.004f)};
        const int Stride=14;
        readonly Vector3[] links=new Vector3[Count*Stride];
        void BuildGuide()
        {
            rail=new GameObject("Laminated steel bar").transform;
            rail.SetParent(bar,false);
            RoundedPart(rail,"Chain bed",new(0,0,.5f),new(.027f,.121f,1),rubber);
            RoundedPart(rail,"Bar face",new(0,0,.5f),new(.031f,.1f,1),metal);
            for(int s=-1;s<=1;s+=2)
            {
                RoundedPart(rail,"Inlaid racing line",new(.016f*s,-.018f,.5f),new(.003f,.006f,.89f),rubber);
                RoundedPart(rail,"Racing line",new(.016f*s,-.029f,.5f),new(.003f,.006f,.89f),paint);
                for(int j=0;j<3;j++)
                    RoundedPart(rail,"Speed mark",new(.016f*s,.012f,.23f+.055f*j),new(.003f,.026f,.021f),paint)
                        .localRotation=Quaternion.Euler(3,0,0);
            }
            Batch(rail);
            nose=new GameObject("Nose sprocket").transform;
            nose.SetParent(bar,false);
            Disc(nose,default,.06f,.028f,rubber);
            Disc(nose,default,.05f,.032f,metal);
            Disc(nose,default,.023f,.035f,rubber);
            Disc(nose,default,.015f,.037f,brass);
            for(int i=0;i<6;i++)
                Disc(nose,Quaternion.Euler(60*i,0,0)*Y*.035f,.004f,.033f,rubber);
            Batch(nose);
            chain=new Mesh{name="Live cutter links"};
            chain.MarkDynamic();
            owned.Add(chain);
            FarmCraft.Mount(bar,chain,metal,default);
            var uv=new Vector2[links.Length];
            var triangles=new System.Collections.Generic.List<int>();
            for(int j=0;j<Count;j++)
            {
                int start=Stride*j;
                for(int k=0;k<7;k++)
                {
                    int a=start+k,b=start+(k+1)%7;
                    uv[a]=uv[a+7]=Link[k]*30+Vector2.one*.45f;
                    triangles.AddRange(new[]{a,b,a+7,a+7,b,b+7});
                }
                // Triangulate the heel and hook, then reverse winding for the other cheek.
                foreach(int k in new[]{0,1,3,1,2,3,0,3,6,6,3,5,5,3,4})triangles.Add(start+k+7);
                for(int i=triangles.Count-1,end=i-15;i>end;i--)triangles.Add(triangles[i]-7);
            }
            length=.46f;
            AdvanceChain(0);
            chain.SetTriangles(triangles,0);
            chain.RecalculateNormals();
            chain.RecalculateTangents();
        }

        void SizeGuide(int tier)
        {
            length=.46f*(1+.15f*(tier-1));
            rail.localScale=new(1,1,length);
            nose.localPosition=length*Z;
        }

        void AdvanceChain(float phase)
        {
            float arc=PI*Radius;
            for(int i=0;i<Count;i++)
            {
                float t=Repeat(i/(float)Count+phase*.375f,1)*(length*2+arc);
                float angle=Clamp((t-length)/Radius,0,PI);
                float z=t<length?t:t>length+arc?length*2+arc-t:length+Radius*Sin(angle);
                Vector3 normal=new(0,Cos(angle),Sin(angle));
                Vector3 tangent=new(0,-normal.z,normal.y);
                Vector3 center=new(0,Radius*normal.y,z);
                for(int k=0;k<7;k++)
                {
                    Vector3 v=center+normal*Link[k].y+tangent*Link[k].x;
                    float rake=(k==4||k==5)?(i%2==0?.005f:-.005f):0;
                    links[i*Stride+k]=v+X*(.017f+rake);
                    links[i*Stride+k+7]=v+X*(-.017f+rake);
                }
            }
            chain.vertices=links;
            chain.RecalculateBounds();
            if(chain.subMeshCount>0 && chain.GetIndexCount(0)>0)chain.RecalculateNormals();
        }
    }
}
