Shader "SmokeYourHeartOut/PreserveGlass"
{
    SubShader
    {
        Tags {"Queue"="Transparent-5" "RenderType"="Transparent"}
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _FarmNight;
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 view=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.normal);
                float edge=pow(1-saturate(dot(n,view)),2.7);
                float3 r=reflect(-view,n);
                float2 panes=abs(float2(r.x*.83+r.z*.55,r.y-.17));
                float window=(1-smoothstep(.026,.078,panes.x))*(1-smoothstep(.27,.45,panes.y));
                float light=pow(saturate(dot(r,normalize(float3(.41,.52,-.72)))),50);
                float3 tint=lerp(float3(.15,.46,.45),float3(.64,.94,.86),edge);
                tint+=float3(1,.88,.59)*(window*.66+light);
                return half4(tint*(1-.28*_FarmNight),saturate(.091+.60*edge+.32*window+.49*light));
            }
            ENDCG
        }
    }
}
