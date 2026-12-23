Shader "SmokeYourHeartOut/BarnLight"
{
 Properties {
    _Color ("Tint",Color)=(1,1,1,1)
    _MainTex ("Grain",2D)="white"{}
    _BumpMap ("Relief",2D)="bump"{}
    _OcclusionMap ("Occlusion",2D)="white"{}
    _Runner ("Woven runner",Float)=0
    _Stock ("Display finish",Float)=0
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
        float _Metallic,_Stock,_Runner;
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
        float3 weave(float2 p,float grain){
            float3 flax=float3(.78,.59,.32), pine=float3(.064,.202,.175);
            float3 madder=float3(.49,.094,.057), ochre=float3(.77,.34,.08);
            float2 q=abs(p-float2(0,2.35));
            float edge=min(1.725-q.x,2.29-q.y);
            float3 yarn=madder;
            if(edge<0) yarn=flax;
            else if(edge<.075) yarn=pine;
            else if(edge<.10 || abs(edge-.35)<.012) yarn=ochre;
            else if(edge<.31){
                float k=min(abs(edge-.205),.1);
                float along=q.x>q.y-.565?q.y:q.x;
                float tile=abs(frac(along*3.5+.5)-.5)*.19+k;
                yarn=tile<.04?madder:tile<.085?flax:pine;
            }
            else{
                // Three stepped lozenges with smaller weaver's knots along the selvage.
                float2 d=abs(float2(q.x,q.y-1.24*round(q.y/1.24)));
                float lozenge=(floor(d.x*12)+floor(d.y*18))*.085;
                if(lozenge<.86) yarn=lozenge<.14?flax:lozenge<.27?ochre:lozenge<.57?pine:lozenge<.67?flax:lozenge<.78?madder:ochre;
                float knot=abs(q.x-1.07)+abs(frac(q.y/.62+.5)-.5)*.62;
                if(knot<.18) yarn=knot<.063?pine:ochre;
            }
            return yarn*(.53+.98*grain);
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
            // Warm bounce from the two display canopies. Fade before the counter.
            float2 rack=abs(p.xz)-float2(5.268,0);
            float wash=(1-smoothstep(1.45,2.12,abs(rack.x)))*(1-smoothstep(.68,1.55,rack.y));
            light+=float3(.47,.41,.32)*wash*smoothstep(.08,.65,p.y)*(1-smoothstep(2.3,3,p.y))*saturate(.62+.31*n.z+.28*n.y);
            light+=float3(.38,.33,.29)*smoothstep(-1,2,p.z)*saturate(.55+.45*n.y);
            // Soften hot highlights and darken contact points at both shelf heights.
            float shelf=wash*step(p.x,0)*step(-.92,p.z)*step(p.z,-.08);
            float above=min(abs(p.y-.552),abs(p.y-1.462));
            float3 soft=min(light,.83)+.42*max(light-.83,0);
            light=lerp(light,soft,shelf)*(1-.38*shelf*(1-smoothstep(0,.105,above)));
            float edge=min(7.65-abs(p.x),p.z+5.68);
            float ao=lerp(.61,1,smoothstep(0,.78,min(edge,p.y-.04+max(0,n.y))));
            float2 footprint=max(abs(p.xz-float2(0,-.91))-float2(2.75,.74),0);
            ao*=1-.37*(1-smoothstep(0,.7,length(footprint)))*(1-smoothstep(.1,.48,p.y));
            float3 grain=tex2D(_MainTex,i.uv).rgb;
            if(abs(p.y-1.138)<.002 && n.y>.9)
            {
                // Contact shadows from the register, open ledger and humidor.
                float till=length(max(abs(p.xz-float2(-1.75,-.96))-float2(.39,.38),0));
                float ledger=length(max(abs(p.xz-float2(0,-.728))-float2(.5,.33),0));
                float humidor=length(max(abs(p.xz-float2(1.68,-.872))-float2(.398,.245),0));
                ao*=.39+.61*smoothstep(0,.126,min(till,min(ledger,humidor)));
            }
            if(_Runner>.5)grain=weave(p.xz,grain.g);
            float3 sheen=0;
            if(_Stock>.5){
                // Preserve the enamel's fine wear without tinting the painted surfaces twice.
                if(_Stock<1.5)grain=.67+.46*dot(grain,float3(.299,.587,.114));
                float3 key=normalize(float3(.58,.43,.7));
                light*=.65+.42*saturate(dot(n,key));
                float gleam=pow(saturate(dot(n,normalize(key+v))),36);
                sheen=float3(1,.85,.63)*_Metallic*(gleam*.51+.29*pow(1-saturate(dot(v,n)),3));
            }
            return half4((grain*_Color.rgb*light+sheen)*ao*tex2D(_OcclusionMap,i.uv).g,1);
        }
        ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
