Shader "SmokeYourHeartOut/RagPaper"
{
    Properties
    {
        _StrainInk ("Strain",Color)=(0,0,0,0)
        _MainTex ("Fiber", 2D) = "white" {}
        _Crust ("Char", 2D) = "white" {}
        _Heat ("Draw",Range(0,1))=.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            half4 _StrainInk;
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_Crust;
            half _Heat;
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
                float edgeInk=smoothstep(-.34,-.29,y)*(1-smoothstep(.26,.39,y));
                paper=lerp(paper,paper*(.28+_StrainInk.rgb),_StrainInk.a*edgeInk*.79);
                float seam=abs(i.local.x-.014*sin(6*y)-.012);
                paper*=1-.11*(1-smoothstep(.0005,.0025,seam))*smoothstep(.013,.03,-i.local.z);
                float burn=y+.013*sin(120*i.local.x)+.009*sin(123*i.local.z);
                paper=lerp(paper,half3(.35,.137,.036),smoothstep(.349,.449,burn));
                float coal=burn+.006*sin(309*i.local.x+102*i.local.z);
                float ash=smoothstep(.422,.439,coal);
                float2 map=float2(i.local.x+i.local.z*.41,y+.21*i.local.z);
                half carbon=tex2D(_Crust,map*4.18+.32).r;
                half3 crust=lerp(half3(.064,.039,.028),half3(.65,.598,.53),carbon*1.2);
                paper=lerp(paper,crust,ash);
                float fissure=1-smoothstep(.002,.008,abs(coal-.457-.012*fleck));
                half cracks=(1-smoothstep(.05,.32,carbon))*ash;
                half bleed=exp2(-abs(coal-.446)*55);
                paper+=half3(1,.245,.023)*(.2+.98*_Heat)*(.49*fissure+.83*cracks+.48*bleed);
                return half4(paper*lerp(half3(1,.968,.934),half3(.61,.68,.84),_FarmNight),1);
            }
            ENDCG
        }
    }
}
