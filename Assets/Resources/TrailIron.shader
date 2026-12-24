Shader "SmokeYourHeartOut/Trail Iron"
{
    Properties { _MainTex ("Mill scale",2D)="white"{} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float3 worldPos; };
        float pit(float2 p)
        {
            float3 a=frac(p.xyx*float3(.1081,.11369,.13787));
            a+=dot(a,a.yzx+19.19);
            return frac((a.x+a.y)*a.z);
        }
        float scaleNoise(float2 p)
        {
            float2 q=floor(p),t=smoothstep(0,1,frac(p));
            return lerp(lerp(pit(q),pit(q+float2(1,0)),t.x),
                lerp(pit(q+float2(0,1)),pit(q+1),t.x),t.y);
        }
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 p=i.worldPos.zy+float2(.4,.27)*i.worldPos.x;
            float3 plate=tex2D(_MainTex,p*.79).rgb;
            float grain=tex2D(_MainTex,p.yx*5.7).g;
            float scale=.53*scaleNoise(p*13)+.29*scaleNoise(p*45)+.18*scaleNoise(p*113);
            float oxide=smoothstep(.32,.68,scale+(plate.g-.66)*1.45);
            float edge=smoothstep(.61,.76,scale+grain-.66);
            half3 iron=lerp(half3(.16,.087,.042),half3(.95,.49,.163),oxide);
            o.Albedo=lerp(iron,half3(.99,.71,.39),edge);
            o.Metallic=.23-.19*oxide;
            o.Smoothness=.25-.14*oxide;
        }
        ENDCG
    }
    Fallback "Standard"
}
