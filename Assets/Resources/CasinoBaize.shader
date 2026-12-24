Shader "Farm/Casino baize"
{
    Properties { _MainTex ("Weave", 2D) = "white" {} }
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
            sampler2D _MainTex;
            float4 _AnteShade, _PayShade;
            half contact(float2 p,float4 stack)
            {
                float2 d=abs(p-stack.xy-float2(.005,.008));
                d.x=max(d.x-stack.z,0);
                return 1-.65*stack.w*(1-smoothstep(.021,.069,length(d)));
            }
            struct V { float4 pos:SV_POSITION; float2 table:TEXCOORD0; };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.table=v.vertex.xz;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 p=i.table;
                float radius=length(p+float2(0,.54));
                float edge=smoothstep(1.23,1.49,radius);
                float bank=length(max(abs(p+float2(0,.35))-float2(.43,.108),0));
                float cards=length(max(abs(float2(abs(p.x)-.78,p.y+.26))-float2(.09,.12),0));
                float shadow=smoothstep(.0,.092,min(min(bank,cards),p.y+.471));
                half nap=tex2D(_MainTex,p*.92).g;
                half lint=tex2D(_MainTex,p*4.3).b;
                half light=(.69+.65*nap+.28*lint)*(1-.52*edge)*(.48+.52*shadow);
                half3 cloth=lerp(half3(.013,.114,.077),half3(.037,.281,.177),
                    saturate(1-.32*dot(p,p)));
                return half4(cloth*light*contact(p,_AnteShade)*contact(p,_PayShade),1);
            }
            ENDCG
        }
    }
}
