Shader "Farm/Swallow"
{
    Properties { _MainTex ("Plumage",2D)="white"{} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Stroke;
            float _Visibility;
            struct Output
            {
                float4 pos:SV_POSITION;
                half3 tint:COLOR;
                float2 uv:TEXCOORD0;
                float3 normal:TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };
            float2 turn(float angle,float2 p)
            {
                float s,c;
                sincos(angle,s,c);
                return float2(c*p.x-s*p.y,s*p.x+c*p.y);
            }
            Output vert(appdata_full v)
            {
                Output o;
                if(v.color.a>.75)
                {
                    float side=sign(v.vertex.x);
                    float shoulder=side*(.13+.81*_Stroke.x*_Stroke.z);
                    float wrist=side*(-.11+(.62*_Stroke.y-.51*_Stroke.x)*_Stroke.z);
                    float2 pivot=float2(side*.128,.019);
                    float flex=smoothstep(.38,.57,v.texcoord.x);
                    float2 wing=pivot+turn(wrist*flex,v.vertex.xy-pivot);
                    float2 root=float2(side*.018,.008);
                    v.vertex.xy=root+turn(shoulder,wing-root);
                    v.normal.xy=turn(shoulder+wrist*flex,v.normal.xy);
                }
                else if(v.color.a>.25)v.vertex.y+=v.texcoord.x*(_Stroke.w*.12+.003*_Stroke.x);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.texcoord.xy;
                o.tint=v.color.rgb;
                o.pos=UnityObjectToClipPos(v.vertex);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                // Ordered stipple only at the far edge of the active circuits.
                float threshold=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                clip(_Visibility-threshold);
                half3 n=normalize(i.normal);
                half grain=tex2D(_MainTex,i.uv).r;
                half light=saturate(.41+.57*dot(n,half3(.22,.208,.953)));
                half3 pigment=i.tint*(.87+.26*grain);
                half4 col=half4(pigment*lerp(half3(.46,.52,.74),half3(1.16,.94,.76),light)+half3(.18,.084,.025)*pow(light,6),1);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
}
