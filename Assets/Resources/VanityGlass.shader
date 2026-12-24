Shader "SmokeYourHeartOut/VanityGlass"
{
    Properties { _MainTex ("Outfit view", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct View { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            View vert(appdata_base v)
            {
                View o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                return o;
            }
            fixed4 frag(View i):SV_Target { return fixed4(tex2D(_MainTex,i.uv).rgb,1); }
            ENDCG
        }
    }
}
