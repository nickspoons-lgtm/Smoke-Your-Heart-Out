Shader "SmokeYourHeartOut/EarthDetails"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 pos:SV_POSITION; half3 color:COLOR0; };
            Varyings vert(appdata_full input)
            {
                Varyings o;
                float3 world = mul(unity_ObjectToWorld,input.vertex).xyz;
                world.y -= .19*smoothstep(11,19,distance(_WorldSpaceCameraPos,world));
                o.pos = UnityWorldToClipPos(world);
                float3 n = UnityObjectToWorldNormal(input.normal);
                half key = saturate(dot(n,float3(.22,.208,.953)));
                o.color = input.color.rgb * (half3(.48,.41,.46) + key*half3(.64,.46,.25));
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target { return fixed4(i.color,1); }
            ENDCG
        }
    }
}
