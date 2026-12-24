Shader "Farm/Mill service gravel"
{
    Properties
    {
        _MainTex ("Mineral grains",2D)="white"{}
        _Height ("Relief",2D)="gray"{}
        _HasMill ("Press installed",Float)=0
    }
    SubShader
    {
        Tags {"Queue"="Transparent-8" "RenderType"="Transparent"}
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex,_Height;
            half _FarmNight,_FarmRain,_HasMill;
            struct V { float4 pos:SV_POSITION;float2 p:TEXCOORD0;UNITY_FOG_COORDS(1) };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.p=v.vertex.xz;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            float box(float2 p,float2 halfSize)
            {
                return length(max(abs(p)-halfSize,0));
            }
            half4 frag(V i):SV_Target
            {
                float2 p=i.p;
                float2 uv=p*float2(.59,.69);
                float2 drift=float2(.76*p.x+.65*p.y,.76*p.y-.65*p.x);
                float grain=tex2D(_Height,uv*2.85).r;
                float mineral=tex2D(_Height,.256*drift).r;
                float2 grit=tex2D(_MainTex,uv*1.93).rg;
                float lane=min(box(p+float2(.31,0),float2(5.11,.21)),
                    box(p+float2(5.52,-5.79),float2(.17,5.79)));
                lane=min(lane,box(p-float2(4.96,1.91),float2(.14,1.91)));
                lane=min(lane,box(p-float2(0,.18),float2(1.43,1.24))+2*(1-_HasMill));
                float fade=1-smoothstep(.28,.87,lane+.58*(grain-.45)+.87*(mineral-.46));
                float supports=min(min(abs(p.x+4.52),abs(p.x+3.22)),min(abs(p.x-1.68),abs(p.x-5.18)));
                float foot=box(float2(supports,p.y),float2(.344,.344));
                float along=min(min(abs(p.y-.9),abs(p.y-2.8)),min(abs(p.y-5.8),min(abs(p.y-8.8),abs(p.y-11.6))));
                foot=min(foot,box(float2(p.x+5.52,along),float2(.34,.34)));
                foot=min(foot,box(p,float2(1.427,.98))+2*(1-_HasMill));
                float occlusion=.49*exp2(-14*foot)+.24*exp2(-4*foot);
                half mottled=saturate(.33*mineral+.77*grain+.39*(grit.x+grit.y)-.18);
                half3 stone=lerp(half3(.17,.126,.125),half3(.64,.557,.451),mottled);
                float lamp=exp2(-dot(p-float2(0,1),p-float2(0,1))*.39)*_HasMill;
                lamp+=exp2(-dot(p-float2(4.08,1.56),p-float2(4.08,1.56))*.38);
                half3 tint=lerp(half3(1,.855,.76),half3(.455,.498,.735),_FarmNight);
                tint+=half3(1,.612,.275)*lamp*(.2+.77*_FarmNight);
                half3 ground=stone*tint*(1-occlusion)*(1-.24*_FarmRain);
                UNITY_APPLY_FOG(i.fogCoord,ground);
                return half4(ground,fade);
            }
            ENDCG
        }
    }
}
