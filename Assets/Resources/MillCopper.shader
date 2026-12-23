Shader "Farm/Press copper"
{
    Properties
    {
        _MainTex ("Hammered brass", 2D) = "white" {}
        _Heat ("Pressure", Range(0,1)) = 0
    }
    SubShader
    {
        Tags {"RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            half _FarmNight, _Heat;
            struct Vertex {
                float4 pos:SV_POSITION;
                float3 worldPos:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            Vertex vert(appdata_base v)
            {
                Vertex o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.worldPos=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.texcoord;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Vertex i):SV_Target
            {
                float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos-i.worldPos);
                float3 refl=reflect(-v,n);
                // Rolled sheet, with a narrow reflection of the heater strip and the cooler skylight.
                half3 surface=tex2D(_MainTex,i.uv).rgb;
                half scratch=tex2D(_MainTex,i.uv*float2(.74,7.1)).g;
                half brush=clamp(1.8*surface.g+.62*scratch,.53,1.25);
                half rim=pow(1-saturate(dot(n,v)),3);
                half sun=saturate(.52+.48*dot(n,normalize(_WorldSpaceLightPos0.xyz)));
                half3 patina=lerp(half3(.155,.038,.017),half3(.62,.174,.047),saturate(brush-.18));
                half3 color=patina*(.6+.66*sun)*(1-.31*_FarmNight);
                float reflectedY=refl.y+.035*(scratch-.42);
                half sky=smoothstep(.16,.85,reflectedY);
                half bar=1-smoothstep(.012,.113,abs(reflectedY+.24+.075*refl.x));
                half window=1-smoothstep(.04,.28,abs(refl.x-.16));
                color+=half3(.43,.54,.65)*(.16*sky+.15*rim);
                color+=half3(1,.692,.357)*(.14*bar+.045*window+.11*rim)*brush;
                color+=half3(.99,.24,.032)*_Heat*(.089+.08*bar);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return half4(color,1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
