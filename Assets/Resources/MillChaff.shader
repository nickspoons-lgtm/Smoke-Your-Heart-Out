Shader "Farm/MillChaff"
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
            half _FarmNight;
            struct Shade { float4 pos:SV_POSITION; half3 rgb:COLOR; };
            Shade vert(appdata_full v)
            {
                Shade o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.rgb=v.color.rgb*(1-.27*_FarmNight);
                #ifndef UNITY_COLORSPACE_GAMMA
                o.rgb=GammaToLinearSpace(o.rgb);
                #endif
                return o;
            }
            half4 frag(Shade i):SV_Target { return half4(i.rgb,1); }
            ENDCG
        }
    }
}
