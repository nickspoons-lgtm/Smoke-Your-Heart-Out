Shader "SmokeYourHeartOut/RagPaper"
{
    Properties { _MainTex ("Fiber", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _FarmNight;
            struct V { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 local:TEXCOORD1; float2 uv:TEXCOORD2; };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.n=UnityObjectToWorldNormal(v.normal);
                o.local=v.vertex.xyz;
                o.uv=v.texcoord.xy;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 normal=normalize(i.n);
                half key=saturate(.54+.46*dot(normal,normalize(half3(.47,.82,.31))));
                half pulp=tex2D(_MainTex,i.uv*float2(1,3)).r;
                half3 paper=lerp(half3(.48,.36,.29),half3(.99,.928,.753),key)*(.71+.4*pulp);
                // The loose rolling sheet spans +/- .05. Only the rolled cone carries these details.
                float y=i.local.y;
                float band=abs(y+.294);
                half ink=1-smoothstep(.012,.018,band);
                paper=lerp(paper,half3(.045,.28,.227),ink);
                paper=lerp(paper,half3(.95,.555,.16),1-smoothstep(.005,.01,abs(band-.028)));
                float seam=abs(i.local.x-.014*sin(6*y)-.012);
                paper*=1-.11*(1-smoothstep(.0005,.0025,seam))*smoothstep(.013,.03,-i.local.z);
                float burn=y+.013*sin(120*i.local.x)+.009*sin(123*i.local.z);
                paper=lerp(paper,half3(.35,.137,.036),smoothstep(.349,.449,burn));
                paper=lerp(paper,half3(.083,.049,.038),smoothstep(.413,.467,burn));
                return half4(paper*lerp(half3(1,.968,.934),half3(.61,.68,.84),_FarmNight),1);
            }
            ENDCG
        }
    }
}
