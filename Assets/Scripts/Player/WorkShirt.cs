using UnityEngine;

namespace SmokeYourHeartOut
{
    // One continuous fabric surface per arm, from the elbow through the inside hem.
    internal static class WorkShirt
    {
        const int Sides=80, Rows=88, Stride=Sides+1;
        static readonly Vector2[] Cuff={
            new(.106f,.438f),new(.109f,.444f),new(.108f,.455f),new(.104f,.461f),
            new(.099f,.467f),new(.098f,.475f),new(.094f,.482f),new(.089f,.488f),
            new(.088f,.503f),new(.09f,.508f),new(.086f,.516f),new(.083f,.524f),
            new(.081f,.529f),new(.075f,.532f),new(.064f,.529f),new(.057f,.521f),new(.056f,.48f)
        };

        static float Crease(float distance,float width)
        {
            float p=distance/width;
            return Mathf.Exp(-p*p);
        }

        public static Mesh Tailor(bool left)
        {
            int rows=Rows+Cuff.Length;
            var v=new Vector3[Stride*rows];
            var uv=new Vector2[v.Length];
            var tint=new Color32[v.Length];
            var faces=new int[6*Sides*(rows-1)];
            int f=0;
            for(int j=0;j<rows;j++)
            for(int i=0;i<=Sides;i++)
            {
                int k=j*Stride+i;
                float u=i/(float)Sides;
                float a=(i%Sides)*2*Mathf.PI/Sides;
                float b=left?Mathf.PI-a:a;
                float z,r,shade;
                if(j<Rows)
                {
                    float t=j/(float)Rows;
                    z=Mathf.Lerp(-.12f,.438f,t);
                    float slack=Mathf.SmoothStep(0,1,t)*Mathf.Clamp01((1-t)*14);
                    float roll=z+.031f*Mathf.Sin(b*2+z*5)+.008f*Mathf.Sin(5*b+z*11);
                    float fold=Crease(roll-.323f,.014f)+.7f*Crease(roll-.222f,.021f)
                        +.84f*Crease(z-.402f+.016f*Mathf.Sin(3*b),.01f);
                    float bunch=.008f*Mathf.Sin(6*b+z*8)+.004f*Mathf.Sin(11*b-z*14);
                    r=.139f-.038f*t*t+slack*(bunch-.016f*fold+.011f*Crease(roll-.357f,.029f));
                    shade=1-slack*fold*.33f-.21f*Crease(z-.434f,.012f);
                }
                else
                {
                    var p=Cuff[j-Rows];
                    z=p.y;
                    r=p.x;
                    shade=j>=rows-3?.51f:1;
                }
                v[k]=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
                uv[k]=new Vector2(left?.5f-u:u,(z+.12f)/.558f);
                tint[k]=new Color(shade,shade,shade,1);
                if(i==Sides || j==rows-1)continue;
                faces[f++]=k;faces[f++]=k+1;faces[f++]=k+Stride;
                faces[f++]=k+1;faces[f++]=k+Stride+1;faces[f++]=k+Stride;
            }
            var mesh=new Mesh {name="Gathered work shirt",vertices=v,uv=uv,colors32=tint,triangles=faces};
            mesh.RecalculateNormals();
            var normals=mesh.normals;
            for(int k=0;k<v.Length;k+=Stride)
                normals[k]=normals[k+Sides]=(normals[k]+normals[k+Sides]).normalized;
            mesh.normals=normals;
            return mesh;
        }
    }
}
