Shader "SmokeYourHeartOut/BarnLight"
{
 Properties {
    _Color ("Tint",Color)=(1,1,1,1)
    _MainTex ("Grain",2D)="white"{}
    _BumpMap ("Relief",2D)="bump"{}
    _OcclusionMap ("Occlusion",2D)="white"{}
    _Metallic ("Polish",Range(0,1))=0
 }
 SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        sampler2D _MainTex,_BumpMap,_OcclusionMap;
        float4 _MainTex_ST,_Color;
        float _Metallic;
        struct data { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; float3 view:TEXCOORD3; };
        data vert(appdata_base v) {
            data o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.n=v.normal;
            o.p=v.vertex.xyz;
            o.view=ObjSpaceViewDir(v.vertex);
            o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
            return o;
        }
        float3 lamp(float3 d,float3 n,float3 v) {
            float r=dot(d,d);
            float3 l=d*rsqrt(r+.001);
            float diffuse=saturate(.32+.68*dot(l,n));
            float shine=pow(saturate(dot(normalize(l+v),n)),24)*_Metallic;
            return float3(1,.84,.67)*(diffuse+shine)*3.8/(2+r);
        }
        half4 frag(data i):SV_Target {
            float3 p=i.p,v=normalize(i.view);
            float2 bump=UnpackNormal(tex2D(_BumpMap,i.uv)).xy;
            float3 n=normalize(i.n+.36*float3(bump.x,bump.y,bump.y));
            float3 light=float3(.47,.46,.49)*(.86+.19*n.y);
            light+=lamp(float3(0,2.96,-.16)-p,n,v);
            for(int s=-1;s<=1;s+=2){
                light+=lamp(float3(s*3.42,2.77,-1.12)-p,n,v);
                light+=lamp(float3(s*3.8,3.25,3.13)-p,n,v);
            }
            light+=float3(.44,.33,.25)*smoothstep(1,6,p.z)*saturate(1-abs(p.x)*.17);
            float edge=min(7.65-abs(p.x),p.z+5.68);
            float ao=lerp(.61,1,smoothstep(0,.78,min(edge,p.y-.04+max(0,n.y))));
            float2 footprint=max(abs(p.xz-float2(0,-.91))-float2(2.75,.74),0);
            ao*=1-.37*(1-smoothstep(0,.7,length(footprint)))*(1-smoothstep(.1,.48,p.y));
            return half4(tex2D(_MainTex,i.uv).rgb*_Color.rgb*light*ao*tex2D(_OcclusionMap,i.uv).g,1);
        }
        ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
