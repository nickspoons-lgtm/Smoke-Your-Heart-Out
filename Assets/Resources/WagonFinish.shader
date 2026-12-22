Shader "SmokeYourHeartOut/Wagon Finish"
{
 Properties { _MainTex ("Straw",2D)="white"{} _Wood ("Cedar",2D)="white"{} }
 SubShader {
 Tags { "RenderType"="Opaque" }
 CGPROGRAM
 #pragma surface surf Standard addshadow
 #pragma target 3.0
 sampler2D _MainTex, _Wood;
 struct Input { float2 uv_MainTex; float4 color:COLOR; };
 void surf(Input i, inout SurfaceOutputStandard o)
 {
    half a=i.color.a;
    half3 grain=tex2D(_MainTex,i.uv_MainTex).rgb;
    half3 wood=tex2D(_Wood,i.uv_MainTex).rgb;
    o.Albedo=i.color.rgb*(a<.25 ? grain : a<.55 ? wood : half3(1,1,1));
    o.Smoothness=a>.85 ? .42 : .09;
    o.Metallic=a>.85 ? .32 : 0;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
