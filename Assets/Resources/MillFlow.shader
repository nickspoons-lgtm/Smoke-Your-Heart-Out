Shader "Farm/Inline resin"
{
    Properties
    {
        _MainTex ("Resin", 2D) = "white" {}
        _StrainInk ("Strain",Color)=(0,0,0,0)
        _Length ("Ribbon length",Float) = 1.14
        _Travel ("Distance travelled", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex;
            half4 _StrainInk;
            float _Travel,_Length;
            half _FarmNight;
            struct Varyings
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float3 local:TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            // Across the bore the bottom of the liquid follows the inside of the glass.
            // Two smaller surges lag behind a rounded front, joined by a thinning film.
            float3 Surface(float u,float v,float extent)
            {
                float a=u*6.2831853;
                float phase=v*32-_Travel*5.1;
                float q=(v-.857)*7.05;
                float crest=q<0 ? exp2(-1.28*q*q) : sqrt(saturate(1-q*q));
                float wave=exp2(-105*pow(abs(v-.55-.024*sin(_Travel*6)),2));
                float wake=exp2(-135*pow(abs(v-.265-.018*cos(_Travel*7)),2));
                float depth=(.027+.19*crest+.102*wave+.052*wake+.008*sin(phase));
                depth*=smoothstep(0,.18,v)*(1-smoothstep(.976,1,v));
                float width=.137*sqrt(saturate(depth/.197));
                float z=width*sin(a)+.011*sin(v*18-_Travel*3)*sin(v*3.14159);
                float floorY=-sqrt(max(.001,.178*.178-z*z));
                float y=floorY+depth*(.5+.5*cos(a))*(1+.047*sin(phase+sin(a)*2.7));
                return float3(extent*(v-1),y,z);
            }
            Varyings vert(appdata_base v)
            {
                Varyings o;
                float u=v.texcoord.x,t=v.texcoord.y;
                float3 pos=Surface(u,t,_Length);
                float h=clamp(t,.006,.994);
                float3 du=Surface(u+.002,h,_Length)-Surface(u-.002,h,_Length);
                float3 dv=Surface(u,h+.003,_Length)-Surface(u,h-.003,_Length);
                o.normal=UnityObjectToWorldNormal(normalize(cross(du,dv)));
                o.world=mul(unity_ObjectToWorld,float4(pos,1)).xyz;
                o.local=pos;
                o.pos=UnityObjectToClipPos(float4(pos,1));
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.normal);
                float3 r=reflect(-eye,n);
                float edge=pow(1-saturate(dot(n,eye)),2.4);
                float2 uv=float2(i.local.x,i.local.y+.32*i.local.z);
                float2 drift=float2(_Travel*.115,-_Travel*.052);
                half3 dye=tex2D(_MainTex,uv*float2(1.2,2.3)+drift+.025*r.xy).rgb;
                half vein=tex2D(_MainTex,uv*float2(.62,5)+drift*.44).g;
                half depth=saturate(.25+3.15*(i.local.y+.16)+.27*dye.g+.16*vein);
                half3 c=lerp(half3(.33,.04,.002),half3(1,.46,.013),depth);
                c*=.71+.45*dye.r+.23*vein-.22*_FarmNight;
                // Suspended air catches light below the moving surface.
                float2 cell=(uv-drift*.56+.018*eye.xy)*float2(19,23);
                float2 id=floor(cell);
                float seed=frac(sin(dot(id,float2(17.17,49.31)))*172.56);
                float2 p=frac(cell)-.5+.19*sin(id*3.7);
                float size=.045+.102*seed;
                float aa=max(.014,fwidth(cell.x)+fwidth(cell.y));
                float bubble=(1-smoothstep(0,aa,abs(length(p)-size)))*smoothstep(.62,.85,seed);
                float window=1-smoothstep(.013,.093,abs(r.y-.44+.16*r.x));
                float glint=pow(saturate(dot(r,normalize(float3(.37,.73,.44)))),42);
                c=lerp(c,_StrainInk.rgb*(.28+.89*c.r)+c.g*.25,_StrainInk.a*.89);
                c+=half3(1,.72,.22)*(.35*edge+.38*bubble*saturate(1-2*aa));
                c+=half3(1,.935,.71)*(.55*window+.84*glint);
                UNITY_APPLY_FOG(i.fogCoord,c);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
