Shader "SmokeYourHeartOut/LoftWindow"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct Varyings {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 normal : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(input.vertex);
                o.world=mul(unity_ObjectToWorld,input.vertex).xyz;
                o.uv=input.texcoord.xy-.5;
                o.normal=UnityObjectToWorldNormal(input.normal);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                // Each facade has its own tangent frame and a recessed light.
                float2 uv=i.uv;
                float3 n=normalize(i.normal);
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float2 view=float2(dot(cross(float3(0,1,0),n),eye),eye.y);
                float2 room=uv-view*.16;
                float lamp=exp(-length((room-float2(.13,.07))*float2(6,4)));
                float edge=smoothstep(.31,.53,max(abs(uv.x),abs(uv.y)));
                float streak=frac(5*uv.x-uv.y*1.35+view.x*.67);
                float glint=1-smoothstep(.01,.09,abs(streak-.5));
                half3 glow=lerp(half3(.37,.08,.035),half3(1,.55,.143),saturate(.84+uv.y*.54-edge*.59));
                glow+=lamp*half3(1.1,.91,.48)+glint*.047;
                glow+=pow(1-saturate(dot(n,eye)),3)*half3(.27,.26,.48);
                half4 color=half4(glow,1);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return color;
            }
            ENDCG
        }
    }
}
