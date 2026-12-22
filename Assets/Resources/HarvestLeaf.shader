Shader "SmokeYourHeartOut/HarvestLeaf"
{
    Properties { _MainTex ("Leaf tissue", 2D) = "white" {} }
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
            sampler2D _MainTex;
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; half3 tint:COLOR; float2 uv:TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                float light=abs(dot(UnityObjectToWorldNormal(v.normal),float3(.45,.81,.37)));
                o.tint=v.color.rgb*(.62+.55*light);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float y=.064+i.uv.y*.62;
                float x=.083+y*(.865-.17*y);
                float width=.13*(.22+.78*sin(i.uv.y*UNITY_PI));
                half tissue=tex2D(_MainTex,float2(x,y)+float2(1,-.72)*(i.uv.x-.5)*width).g;
                half rib=1-smoothstep(.01,.074,abs(i.uv.x-.5));
                return half4(i.tint*(.56+.57*tissue+.32*rib+.22*i.uv.y),1);
            }
            ENDCG
        }
    }
}
