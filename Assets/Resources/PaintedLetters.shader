Shader "SmokeYourHeartOut/PaintedLetters"
{
    Properties { _MainTex ("Type atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Glyph {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 tint:COLOR;};
            Glyph vert(appdata_full v)
            {
                Glyph o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.tint=v.color;
                return o;
            }
            fixed4 frag(Glyph i):SV_Target
            {
                return fixed4(i.tint.rgb,i.tint.a*tex2D(_MainTex,i.uv).a);
            }
            ENDCG
        }
    }
}
