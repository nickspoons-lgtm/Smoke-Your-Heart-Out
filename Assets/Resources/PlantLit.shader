Shader "SmokeYourHeartOut/PlantLit"
{
    Properties
    {
        _StrainInk ("Jar tint", Color) = (0,0,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,1)) = 0.28
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _OcclusionMap ("Ambient Occlusion", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.18
        _Metallic ("Metallic", Range(0,1)) = 0
        _SwayStrength ("Sway", Range(0,0.1)) = 0.035
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 220
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _RoughnessMap;
        sampler2D _OcclusionMap;
        fixed4 _Color, _StrainInk;
        half _NormalStrength;
        half _Glossiness;
        half _Metallic;
        float _SwayStrength;

        struct Input { float2 uv_MainTex; };

        void vert(inout appdata_full vertex)
        {
            float3 worldOrigin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            float height = saturate(vertex.vertex.y / 1.65);
            float phase = _Time.y * 1.25 + worldOrigin.x * 0.19 + worldOrigin.z * 0.13;
            float sway = sin(phase) + sin(phase * 0.47 + 1.8) * 0.35;
            vertex.vertex.x += sway * _SwayStrength * height * height;
            vertex.vertex.z += cos(phase * 0.83) * _SwayStrength * 0.55 * height * height;
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            fixed4 albedo = tex2D(_MainTex, input.uv_MainTex) * _Color;
            output.Albedo = lerp(albedo.rgb, _StrainInk.rgb * (.62 + albedo.g), _StrainInk.a);
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, input.uv_MainTex), _NormalStrength);
            output.Metallic = _Metallic;
            output.Smoothness = saturate((1 - tex2D(_RoughnessMap, input.uv_MainTex).r) * .5h + _Glossiness * .5h);
            output.Occlusion = tex2D(_OcclusionMap, input.uv_MainTex).r;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
