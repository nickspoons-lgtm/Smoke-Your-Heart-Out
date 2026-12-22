Shader "SmokeYourHeartOut/Forged Steel"
{
    Properties { _MainTex ("Handle grain", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 view:TEXCOORD2;
                half4 paint:COLOR;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=WorldSpaceViewDir(v.vertex);
                o.uv=v.texcoord.xy;
                o.paint=v.color;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half3 n=normalize(i.normal),eye=normalize(i.view);
                half3 r=reflect(-eye,n);
                half3 grain=tex2D(_MainTex,i.uv).rgb;
                half metal=step(.8,i.paint.a);
                half3 base=i.paint.rgb*lerp(grain,half3(1,1,1),step(.2,i.paint.a));
                half key=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.65+.35);
                half3 lit=base*(half3(.61,.68,.81)+key*_LightColor0.rgb*.55);
                // Soft horizon and streaks of sky travel over the forged bevels.
                half sky=smoothstep(-.25,.42,r.y);
                half streak=1-smoothstep(.024,.19,abs(r.y-.27));
                half glint=pow(saturate(dot(r,_WorldSpaceLightPos0.xyz)),28);
                half edge=pow(1-saturate(dot(eye,n)),3);
                lit+=metal*(base*(.41*sky+.68*streak+.12*(grain.r-.5))+
                    half3(1,.76,.45)*(.62*glint+.15*edge));
                return half4(lit,1);
            }
            ENDCG
        }
    }
}
