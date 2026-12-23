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
            float4 _ShopShelter;
            struct Output {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR;};
            Output vert(appdata_full v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.tint=v.color;
                float2 delta=abs(mul(unity_ObjectToWorld,v.vertex).xz-_ShopShelter.xy);
                float2 store=abs(mul(unity_ObjectToWorld,v.vertex).xz-float2(-36,-60.4));
                if(all(delta<_ShopShelter.zw) || all(store<float2(6.3,4.8)))o.tint.a=0;
                o.tint.a*=smoothstep(.6,2.1,o.pos.w)*(1-smoothstep(9,14,o.pos.w));
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half2 q=i.uv*2-1;
                half streak=saturate(1-dot(q,q));
                return half4(i.tint.rgb,i.tint.a*streak);
            }
            ENDCG
        }
    }
}
