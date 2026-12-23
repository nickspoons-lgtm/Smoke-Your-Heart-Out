using UnityEngine;
using static UnityEngine.Mathf;

namespace SmokeYourHeartOut
{
    internal static class AmberFinish
    {
        internal static Material Create(float heat)
        {
            var m=new Material(Resources.Load<Shader>("PressedAmber")){
                name="Pressed amber",mainTexture=Resources.Load<Texture2D>("Textures/Generated/AmberResin")
            };
            m.SetFloat("_Heat",heat);
            return m;
        }

        // Raised meniscus, shallow central well and an uneven spreading edge.
        // Project UVs from above so the texture never pinches at the centre.
        internal static Mesh Pool()
        {
            var surface=new FarmCraft();
            Vector2[] rings={new(0,-.47f),new(.34f,-.46f),new(.454f,-.42f),new(.48f,-.21f),
                new(.482f,.058f),new(.46f,.32f),new(.43f,.443f),new(.38f,.47f),
                new(.33f,.383f),new(.25f,.31f),new(.16f,.35f),new(.07f,.33f),new(0,.32f)};
            surface.Skin(64,rings.Length-1,(u,v)=>{
                var ring=rings[RoundToInt(v*(rings.Length-1))];
                float t=2*PI*u;
                float edge=1+.066f*Sin(3*t)+.039f*Cos(5*t+.25f)+.027f*Sin(9*t-.3f);
                float r=ring.x*edge;
                return new(r*Cos(t),ring.y+r*.115f*Sin(t*4+.7f),r*Sin(t));
            },true);
            Mesh mesh=surface.Bake("Rosin meniscus");
            var points=mesh.vertices;
            var uv=mesh.uv;
            var normals=mesh.normals;
            for(int i=0;i<points.Length;i++)
            {
                uv[i]=new(.5f+.84f*points[i].x,.5f+.84f*points[i].z);
                if(i%65==0)normals[i]=normals[i+64]=(normals[i]+normals[i+64]).normalized;
                if(i<65 || i>=points.Length-65)normals[i]=i<65?Vector3.down:Vector3.up;
            }
            mesh.uv=uv;mesh.normals=normals;mesh.RecalculateTangents();
            return mesh;
        }
    }
}
