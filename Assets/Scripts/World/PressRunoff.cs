using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    public sealed partial class BackMarket
    {
        // One closed surface follows the sloped die, the rounded lip and the
        // free fall. Distances along this path are metres, independent of FPS.
        const int Stations=72, Sides=20, Row=Sides+1;
        Mesh pourSkin;
        Transform runoff,catchPool;
        Vector3[] surfacePoints,surfaceNormals;
        Vector2[] coordinates,section;

        void BuildPour(Material amber)
        {
            var craft=new FarmCraft();
            craft.Skin(Sides,Stations,(u,v)=>new(v,Cos(u*2*PI),Sin(u*2*PI)));
            pourSkin=Remember(craft.Bake("Molten ribbon"));
            pourSkin.MarkDynamic();
            pourSkin.bounds=new Bounds(new(.05f,1.18f,.53f),new(.67f,.21f,.24f));
            surfacePoints=pourSkin.vertices;
            surfaceNormals=pourSkin.normals;
            coordinates=pourSkin.uv;
            section=new Vector2[Row];
            for(int i=0;i<Row;i++)
            {
                float a=2*PI*i/Sides;
                section[i]=new(Cos(a),Sin(a));
            }
            var syrup=millSyrup=Keep(AmberFinish.Create(.72f));
            syrup.SetFloat("_Molten",1);
            runoff=FarmCraft.Mount(inlinePress,pourSkin,syrup,default);
            catchPool=FarmCraft.Mount(inlinePress,Remember(AmberFinish.Pool()),amber,new(.305f,1.116f,.526f));
        }

        float Pour(float t)
        {
            float Rise(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float level=Rise(.746f,.785f)-Rise(.879f,.967f)+.29f*(Rise(.94f,.953f)-Rise(.953f,.996f));
            catchPool.gameObject.SetActive(level>0);
            catchPool.localScale=new Vector3(.13f,.015f,.13f)*Sqrt(Max(0,level));
            catchPool.localRotation=Quaternion.Euler(0,t*495,0);

            const float start=-.218f,lip=.508f,bend=.026f,finish=.635f;
            const float vertical=lip+PI*.5f*bend;
            float front=lip*Rise(.548f,.704f)+(finish-lip)*Rise(.693f,.758f);
            float tail=lip*Rise(.756f,.889f)+(finish-lip)*Rise(.891f,.938f);
            bool flowing=front-tail>.0005f;
            runoff.gameObject.SetActive(flowing);
            if(!flowing)return start+tail;

            for(int j=0;j<=Stations;j++)
            {
                // Cluster cross sections at both ends so each moving edge rounds off.
                float u=.5f-.5f*Cos(PI*j/Stations);
                float s=Lerp(tail,front,u);
                float a=Clamp((s-lip)/bend,0,PI*.5f);
                float turn=Sin(a),up=Cos(a);
                float descent=Max(0,s-vertical);
                float slope=SmoothStep(0,1,InverseLerp(.406f,lip,s));
                float x=start+Min(lip,s)+bend*turn;
                float y=1.229f-.010f*slope-bend*(1-up)-descent;
                float z=.526f+.023f*(1-slope)+.01f*slope*(1-turn);
                float phase=52*s-56*t;
                float neck=SmoothStep(0,1,InverseLerp(.443f,vertical,s));
                float thin=Rise(.808f,.91f);
                float ribbon=Sin(phase)+.45f*Sin(1.91f*phase+1);
                float wave=1+.112f*ribbon;
                float fall=Clamp01(descent/.082f);
                float jet=(.024f-.012f*thin)*(.72f+.28f*Exp(-43*descent)+.63f*Pow(fall,6))*wave;
                float width=Lerp(.063f*wave,.023f,slope);
                float depth=Lerp(.013f,.016f,slope)*(1+.18f*Sin(phase+.93f));
                float edge=Sqrt(Clamp01(1-Pow(1-Clamp01(Min(s-tail,front-s)/.039f),2)));
                width=Lerp(width,jet,neck)*edge;
                depth=Lerp(depth,jet,neck)*edge;
                z+=.0062f*Sin(phase*.71f)*(1-neck);
                x+=(.0034f*Sin(phase*.62f)-.011f)*fall;
                for(int i=0;i<Row;i++)
                {
                    int k=j*Row+i;
                    float h=section[i].x*depth;
                    surfacePoints[k]=new(x+h*turn,y+h*up,z+width*section[i].y);
                    coordinates[k]=new(.5f+.46f*section[i].y,2.9f*s-3.09f*t);
                }
            }
            // Weld the seam normals and use the neighbouring ring at each pole.
            for(int j=0;j<=Stations;j++)
            for(int i=0;i<Row;i++)
            {
                int k=j*Row+i;
                int r=Clamp(j,1,Stations-1)*Row;
                var around=surfacePoints[r+(i+1)%Sides]-surfacePoints[r+(i+Sides-1)%Sides];
                var along=surfacePoints[Min(Stations,j+1)*Row+i]-surfacePoints[Max(0,j-1)*Row+i];
                surfaceNormals[k]=Vector3.Cross(around,along).normalized;
            }
            pourSkin.SetVertices(surfacePoints);
            pourSkin.SetNormals(surfaceNormals);
            pourSkin.SetUVs(0,coordinates);
            return start+tail;
        }
    }
}
