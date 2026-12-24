Shader "SmokeYourHeartOut/LiveCoal"
{
    Properties
    {
        _StrainInk ("Strain",Color)=(0,0,0,0)
        [HDR] _EmissionColor ("Temperature", Color) = (1,.2,.02,1)
        _MainTex ("Fractures",2D)="white"{}
        _Band ("Wrap edge", Float)=0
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
            half4 _EmissionColor;
            half _Band;
            sampler2D _MainTex;
            struct Varyings { float4 pos:SV_POSITION; float3 local:TEXCOORD0; half3 normal:TEXCOORD1; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                v.vertex.y+=_Band*(.21*sin(v.vertex.x*14)+.18*cos(v.vertex.z*22));
                o.pos=UnityObjectToClipPos(v.vertex);
                o.local=v.vertex.xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 p=i.local;
                float2 uv=lerp(.5+.64*p.xz*(1.18-.59*p.y),float2(p.x+.5*p.z,.27*p.y+.5),_Band);
                half sheet=tex2D(_MainTex,uv).r;
                half grain=tex2D(_MainTex,uv*1.87+.19).r;
                half split=1-smoothstep(.057,.354,sheet);
                half pulse=.87+.13*sin(_Time.y*13+dot(p,float3(11,9,8)));
                half draw=saturate((_EmissionColor.r-.74)*.9);
                half3 shell=lerp(half3(.078,.049,.048),half3(.74,.69,.625),saturate(sheet*1.15+grain*.28));
                shell*=.77+.23*normalize(i.normal).y;
                half bed=1-smoothstep(-.21,.33,p.y+.18*grain);
                half heat=saturate(split+.48*bed+.15*(1-grain))*pulse;
                half charred=_Band*(1-smoothstep(-1,.79,p.y+grain*.43));
                shell=lerp(shell,half3(.138,.075,.047),charred);
                heat*=1-charred;
                half3 coal=_EmissionColor.rgb*half3(1,1.24,.84)*heat;
                coal+=half3(.22,.36,.063)*draw*split*split*(1-charred);
                shell=lerp(shell,_StrainInk.rgb,_StrainInk.a*.9);
                coal=lerp(coal,_StrainInk.rgb*heat*1.8,_StrainInk.a*.69);
                return half4(shell*(1-.87*heat)+coal,1);
            }
            ENDCG
        }
    }
}
