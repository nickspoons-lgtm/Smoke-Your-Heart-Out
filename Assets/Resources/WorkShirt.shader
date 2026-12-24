Shader "SmokeYourHeartOut/Work Shirt"
{
    Properties { _MainTex ("Denim", 2D) = "white" {} }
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
            #include "Lighting.cginc"
            float4 _CoalBounce;
            half _FarmNight;
            half4 _ClothColor;
            half _ShirtStyle;
            sampler2D _MainTex;
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 view:TEXCOORD2;
                half shade:COLOR;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=WorldSpaceViewDir(v.vertex);
                o.uv=v.texcoord.xy;
                o.shade=v.color.r;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float2 p=i.uv;
                float u=p.x;
                float z=(p.y-1)*.558;
                half3 weave=tex2D(_MainTex,p*float2(2,1.53)).rgb;
                half3 cloth=lerp(weave*half3(.47,.76,.87),weave.g*_ClothColor.rgb*1.9,_ClothColor.a);
                if(_ShirtStyle==4 || _ShirtStyle==5){
                    float stripe=_ShirtStyle==4?p.y*8:p.x*12+p.y*5;
                    cloth=lerp(cloth,half3(.92,.83,.64),.68*step(.69,frac(stripe))*saturate(1-fwidth(stripe)));
                }
                float seam=abs(frac(u*2+.215)-.5)*.5;
                float aa=max(.0006,fwidth(u)*.5);
                cloth*=.7+.30*smoothstep(0,.006+aa,seam);
                float stitch=1-smoothstep(.001,.002+aa,abs(seam-.009));
                stitch*=1-smoothstep(.25,.45,abs(frac(z*91)-.5));
                cloth=lerp(cloth,half3(.94,.65,.27),stitch*.86);
                float hem=1-smoothstep(.001,.003,abs(z+.013));
                cloth=lerp(cloth,half3(.84,.59,.32),hem*step(.33,frac(u*66)));
                // Knit cuff and two woven ochre stripes.
                float rib=cos(u*6.283185*88)*(1-smoothstep(.004,.012,aa));
                float d=abs(z-.033);
                float gold=1-smoothstep(.004,.005,d);
                gold+=1-smoothstep(.001,.002,abs(z-.044));
                half3 knit=lerp(half3(.105,.215,.258),half3(.98,.55,.125),gold);
                knit*=.89+.115*rib+.31*(weave.g-.32);
                knit*=.7+.3*smoothstep(.001,.006,abs(z-.07));
                cloth=lerp(cloth,knit,smoothstep(-.002,0,z));
                half3 n=normalize(i.normal);
                half sun=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.65+.35);
                half rim=pow(saturate(1-dot(n,normalize(i.view))),3);
                half3 fill=half3(.8,.88,.995)*(.88+.24*n.y)+sun*_LightColor0.rgb*.51;
                float3 toCoal=i.view+_CoalBounce.xyz;
                half spill=_CoalBounce.w/(1+41*dot(toCoal,toCoal));
                return half4(cloth*fill*i.shade+rim*half3(.12,.086,.055)+spill*half3(.37,.132,.045),1);
            }
            ENDCG
        }
    }
}
