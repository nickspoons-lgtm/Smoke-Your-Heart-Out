Shader "SmokeYourHeartOut/OrchardWorkwear"
{
    Properties {
        _MainTex("Woven cotton",2D)="white"{}
        _Color("Dye",Color)=(.18,.35,.5,1)
        _Plaid("Flannel",Float)=0
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        half4 _Color;
        half _Plaid;
        struct Input { float2 uv_MainTex; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 uv=i.uv_MainTex;
            half thread=tex2D(_MainTex,uv*float2(3,1.5)).g;
            float2 cell=uv*float2(16,7);
            float2 blur=max(fwidth(cell),.001);
            float2 lines=abs(frac(cell)-.5);
            float2 bars=1-smoothstep(.13-blur,.13+blur,lines);
            float2 fine=1-smoothstep(.019-blur,.019+blur,abs(lines-.22));
            half3 cotton=_Color.rgb*(.8+.49*thread);
            half3 check=cotton*(1-.21*(bars.x+bars.y));
            check=lerp(check,half3(.91,.68,.38),.38*max(fine.x,fine.y));
            o.Albedo=lerp(cotton,check,_Plaid*saturate(1-max(blur.x,blur.y)));
            o.Smoothness=.13;
        }
        ENDCG
    }
    Fallback "Standard"
}