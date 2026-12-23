Shader "SmokeYourHeartOut/RainStreak"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #pragma target 3.0
            float4 _Roofs[7];
            float _RoofY[7];
            struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR;float3 world:TEXCOORD1;};
            Output vert(appdata_full v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.tint=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.tint.a*=smoothstep(.6,2.1,o.pos.w)*(1-smoothstep(9,14,o.pos.w));
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                [unroll] for(int k=0;k<7;k++)
                {
                    float4 roof=_Roofs[k];
                    if(i.world.y<_RoofY[k] && all(abs(i.world.xz-roof.xy)<roof.zw))discard;
                }
                half2 q=i.uv*2-1;
                half streak=saturate(1-dot(q,q));
                return half4(i.tint.rgb,i.tint.a*streak);
            }
            ENDCG
        }
    }
}
