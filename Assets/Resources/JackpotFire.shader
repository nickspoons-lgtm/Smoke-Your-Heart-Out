Shader "SmokeYourHeartOut/JackpotFire"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Beat;
            struct Output { float4 pos:SV_POSITION;float2 uv:TEXCOORD0; };
            Output vert(appdata_base v)
            {
                Output o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
            }
            half4 frag(Output i):SV_Target
            {
                float y=i.uv.y,t=_Beat*5.5;
                float x=2*i.uv.x-1+.13*y*sin(t-7*y)+.08*sin(2*t-14*y);
                float heat=.98-abs(x)*.95-y*1.31+.12*sin(x*12+2*t-y*6)+.095*sin(x*22-t-9*y)+.04*sin(37*x+4*t);
                float a=smoothstep(.01,.19,heat)*smoothstep(0,.08,y)*(1-smoothstep(.8,1,y));
                return half4(1.8,.11+1.1*saturate(heat),.018+.3*smoothstep(.54,.88,heat),a*.64);
            }
            ENDCG
        }
    }
}
