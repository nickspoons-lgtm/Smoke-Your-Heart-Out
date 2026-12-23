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
                // Backlit pulp varies in density. Fade the laid lines before they alias.
                float2 fiber=i.uv*float2(71,109);
                float2 grain=floor(fiber);
                float seed=frac(52.982*frac(dot(grain,float2(.06711,.00583))));
                float fleck=1-smoothstep(.06,.46,length(frac(fiber)-.5));
                float fine=1-smoothstep(.33,1.25,length(fwidth(fiber)));
                paper*=1+.095*(seed-.5)*fine*fleck;
                paper*=.982+.018*cos(i.uv.y*226.19)*(1-smoothstep(.003,.016,fwidth(i.uv.y)));
                float density=tex2D(_MainTex,i.uv*float2(.65,1.13)).g;
                paper*=lerp(.83,1.06,smoothstep(.38,.98,density));
                // Recess the open end behind the pleats. No printed filter bands.
                paper*=1-.86*(1-smoothstep(-.517,-.514,y));
                float seam=abs(i.local.x-.014*sin(6*y)-.012);
                paper*=1-.11*(1-smoothstep(.0005,.0025,seam))*smoothstep(.013,.03,-i.local.z);
                float burn=y+.013*sin(120*i.local.x)+.009*sin(123*i.local.z);
                paper=lerp(paper,half3(.35,.137,.036),smoothstep(.349,.449,burn));
                float coal=burn+.006*sin(309*i.local.x+102*i.local.z);
                float ash=smoothstep(.422,.439,coal);
                half3 crust=lerp(half3(.071,.039,.028),half3(.47,.405,.37),smoothstep(.41,.85,seed)*fleck);
                paper=lerp(paper,crust,ash);
                float fissure=1-smoothstep(.002,.008,abs(coal-.457-.012*fleck));
                paper+=half3(.87,.131,.009)*fissure*(.42+.58*seed);
                return half4(paper*lerp(half3(1,.968,.934),half3(.61,.68,.84),_FarmNight),1);
            }
            ENDCG
        }
    }
}
