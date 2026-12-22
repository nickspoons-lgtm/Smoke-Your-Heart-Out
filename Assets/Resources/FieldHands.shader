Shader "SmokeYourHeartOut/Field Hands"
{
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
            struct v2f {float4 pos:SV_POSITION; half3 normal:TEXCOORD0; half3 view:TEXCOORD1; half4 paint:COLOR;};
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=WorldSpaceViewDir(v.vertex);
                o.paint=v.color;
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                half3 n=normalize(i.normal),eye=normalize(i.view);
                half3 sun=normalize(_WorldSpaceLightPos0.xyz);
                half warm=saturate(dot(n,sun)*.58+.42);
                half sky=saturate(n.y*.48+.52);
                half edge=pow(saturate(1-dot(n,eye)),3);
                half shine=pow(saturate(dot(n,normalize(eye+sun))),25);
                half3 fill=lerp(half3(.61,.57,.66),half3(.96,1.01,1.04),sky);
                half3 col=i.paint.rgb*(fill+warm*_LightColor0.rgb*.54);
                col+=edge*half3(.14,.047,.016)*(.28+warm);
                col+=shine*lerp(.045,.27,i.paint.a)*half3(1,.82,.62);
                return half4(col,1);
            }
            ENDCG
        }
    }
}
