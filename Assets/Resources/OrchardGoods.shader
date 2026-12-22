Shader "SmokeYourHeartOut/OrchardGoods"
{
    Properties { _MainTex ("Cedar grain", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { fixed4 color : COLOR; float2 uv_MainTex; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            // Alpha selects the finish on the combined mesh.
            half wood=step(.9,i.color.a);
            half metal=step(.6,i.color.a)-wood;
            half wax=step(.24,i.color.a)-metal-wood;
            half3 grain=tex2D(_MainTex,i.uv_MainTex).rgb;
            grain=saturate((grain-half3(.65,.47,.32))*1.45+half3(.65,.47,.32));
            half3 pigment=i.color.rgb*lerp(half3(1,1,1),grain,wood);
            o.Albedo=pigment;
            o.Smoothness=.13+.27*wax+.36*metal;
            o.Metallic=metal*.62;
            o.Emission=pigment*(.034+.042*wax);
            o.Alpha=1;
        }
        ENDCG
    }
}
