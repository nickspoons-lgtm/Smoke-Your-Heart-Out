Shader "Farm/Press copper"
{
    Properties
    {
        _MainTex ("Hammered brass", 2D) = "white" {}
        _Relief ("Surface detail", 2D) = "gray" {}
        _Steel ("Steel", Range(0,1)) = 0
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
            sampler2D _MainTex, _Relief;
            half _FarmNight, _Heat, _Steel;
            float4 _BedShadows[3];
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
                half3 detail=tex2D(_Relief,i.uv).rgb-.5;
                // Localized hammer marks in the brushed reflection.
                float3 axis=abs(n.y)>.95 ? float3(0,0,1):float3(0,1,0);
                float3 along=normalize(cross(axis,n));
                n=normalize(n+.24*(detail.x*along+detail.y*cross(n,along)));
                float3 refl=reflect(-v,n);
                // Rolled sheet, with a narrow reflection of the heater strip and the cooler skylight.
                half3 surface=tex2D(_MainTex,i.uv).rgb;
                half scratch=tex2D(_MainTex,i.uv*float2(.74,7.1)).g;
                half brush=clamp(1.88*surface.g+.74*scratch-.42*detail.b,.38,1.34);
                half rim=pow(1-saturate(dot(n,v)),3);
                half sun=saturate(.52+.48*dot(n,normalize(_WorldSpaceLightPos0.xyz)));
                half3 patina=lerp(half3(.155,.038,.017),half3(.62,.174,.047),saturate(brush-.18));
                half3 color=patina*(.6+.66*sun)*(1-.31*_FarmNight);
                float reflectedY=refl.y+.035*(scratch-.42);
                half sky=smoothstep(.16,.85,reflectedY);
                half bar=1-smoothstep(.012,.145+.15*detail.b,abs(reflectedY+.24+.075*refl.x));
                half window=1-smoothstep(.04,.28,abs(refl.x-.16));
                color+=half3(.43,.54,.65)*(.16*sky+.15*rim);
                color+=half3(1,.692,.357)*(.23*bar+.058*window+.18*rim)*brush*(1-.8*detail.b);
                color+=half3(.99,.24,.032)*_Heat*(.089+.08*bar);
                if(_Steel>.5)
                {
                    half grain=saturate(.36+.46*surface.g+.24*scratch-.49*detail.b);
                    half3 base=lerp(half3(.044,.052,.063),half3(.54,.62,.67),grain*grain);
                    color=base*(.57+.53*sun+.32*sky-.16*_FarmNight);
                    color+=half3(.91,.97,1)*(.34*bar+.39*rim+.18*window);
                    color+=half3(.56,.144,.014)*saturate(-reflectedY);
                }
                if(abs(i.worldPos.y-1.22)<.008 && n.y>.55)
                {
                    half shade=0;
                    [unroll] for(int j=0;j<3;j++)
                    {
                        float4 foot=_BedShadows[j];
                        float2 delta=(i.worldPos.xz-foot.xy)*float2(12,14);
                        float r2=dot(delta,delta)/max(.1,foot.w*foot.w);
                        shade+=foot.z*(.58*exp2(-4.3*r2)+.34*exp2(-1.35*r2));
                    }
                    color*=1-saturate(shade)*half3(.91,.96,.98);
                }
                UNITY_APPLY_FOG(i.fogCoord,color);
                return half4(color,1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
