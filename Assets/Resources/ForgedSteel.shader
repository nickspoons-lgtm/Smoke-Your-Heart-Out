Shader "SmokeYourHeartOut/Forged Steel"
{
    Properties
    {
        _MainTex ("Handle grain", 2D) = "white" {}
        _ScaleMap ("Hammer scale", 2D) = "gray" {}
        _Density ("Forging pattern scale", Float) = 2.55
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
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            sampler2D _MainTex,_ScaleMap;
            float _Density,_FarmNight,_FarmRain;
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 view:TEXCOORD2;
                half4 paint:COLOR;
                float3 local:TEXCOORD3;
                half3 axis:TEXCOORD4;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=WorldSpaceViewDir(v.vertex);
                o.uv=v.texcoord.xy;
                o.paint=v.color;
                o.local=v.vertex.xyz*_Density;
                o.axis=v.normal;
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                half3 n=normalize(i.normal),eye=normalize(i.view);
                half3 grain=tex2D(_MainTex,i.uv).rgb;
                half metal=step(.8,i.paint.a);
                // Sample in the casting's own space. A tine and its socket share
                // the same pattern even where their UV seams face the camera.
                half3 weights=abs(i.axis);
                weights*=weights;
                weights*=weights;
                weights/=max(.001,weights.x+weights.y+weights.z);
                half3 scale=tex2D(_ScaleMap,i.local.zy+.5).rgb*weights.x+
                    tex2D(_ScaleMap,i.local.xz+.5).rgb*weights.y+
                    tex2D(_ScaleMap,i.local.xy+.5).rgb*weights.z;
                half clean=smoothstep(.50,.87,i.paint.b);
                float2 detailUV=float2(i.local.x+i.local.z*.74,i.local.y-i.local.z*.33);
                half3 flecks=tex2D(_ScaleMap,detailUV*float2(3.81,4.27)+.17).rgb;
                half oxide=saturate((scale.r-scale.b)*1.85+.04)*(1-clean);
                oxide*=smoothstep(.26,.68,flecks.g)*.85;
                oxide+=saturate(flecks.r-flecks.b)*.38*(1-clean);
                half wear=saturate((scale.g*.64+flecks.g*.36-.23)*2.1);
                half3 r=reflect(-eye,n);
                half3 base=i.paint.rgb*lerp(grain,half3(1,1,1),step(.2,i.paint.a));
                base*=lerp(1,.69+.63*wear,metal*(1-.73*clean));
                base=lerp(base,half3(.38,.16,.055),metal*.64*oxide);
                half key=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.65+.35);
                half3 lit=base*(half3(.61,.68,.81)+key*_LightColor0.rgb*.55);
                // Soft horizon and streaks of sky travel over the forged bevels.
                half sky=smoothstep(-.25,.42,r.y);
                half streak=1-smoothstep(.024,.19,abs(r.y-.27));
                half glint=pow(saturate(dot(r,_WorldSpaceLightPos0.xyz)),28);
                half edge=pow(1-saturate(dot(eye,n)),3);
                half shine=(.51+.36*wear+.26*clean)*(1-.65*oxide);
                half3 horizon=lerp(half3(1,.64,.33),half3(.40,.60,1),_FarmNight);
                half3 skyLight=lerp(half3(.46,.64,.91),half3(.24,.37,.65),_FarmNight);
                half3 reflected=skyLight*sky*.34+horizon*(.36*streak+.69*glint+.19*edge);
                lit+=metal*shine*reflected*(1+.28*_FarmRain);
                lit*=1-.22*_FarmNight;
                return half4(lit,1);
            }
            ENDCG
        }
    }
}
