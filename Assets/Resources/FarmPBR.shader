Shader "SmokeYourHeartOut/FarmPBR"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Base Color", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,2)) = 1
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _OcclusionMap ("Ambient Occlusion", 2D) = "white" {}
        _HeightMap ("Height", 2D) = "gray" {}
        _HeightStrength ("Height Strength", Range(0,0.08)) = 0.018
        _Metallic ("Metallic", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _RoughnessMap, _OcclusionMap, _HeightMap;
        fixed4 _Color;
        half _NormalStrength, _HeightStrength, _Metallic;
        struct Input { float2 uv_MainTex; float3 viewDir; };
        void surf(Input input, inout SurfaceOutputStandard output)
        {
            half height = tex2D(_HeightMap, input.uv_MainTex).r;
            float2 uv = input.uv_MainTex + ParallaxOffset(height, _HeightStrength, normalize(input.viewDir));
            fixed4 baseColor = tex2D(_MainTex, uv) * _Color;
            output.Albedo = baseColor.rgb;
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, uv), _NormalStrength);
            output.Metallic = _Metallic;
            output.Smoothness = saturate(1 - tex2D(_RoughnessMap, uv).r);
            output.Occlusion = tex2D(_OcclusionMap, uv).r;
            output.Alpha = baseColor.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
