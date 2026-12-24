Shader "SmokeYourHeartOut/Field Hands"
{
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
            half4 _SkinColor;
            half _FarmNight;
            struct v2f {float4 pos:SV_POSITION; half3 normal:TEXCOORD0; half3 view:TEXCOORD1; half4 paint:COLOR; float3 rest:TEXCOORD2;};
            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.view=WorldSpaceViewDir(v.vertex);
                o.paint=v.color;
                o.rest=v.texcoord.xyz;
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                half3 n=normalize(i.normal),eye=normalize(i.view);
                half3 sun=normalize(_WorldSpaceLightPos0.xyz);
                half warm=saturate(dot(n,sun)*.58+.42);
                half sky=saturate(n.y*.48+.52);
                half edge=pow(saturate(1-dot(n,eye)),3);
                half shine=pow(saturate(dot(n,normalize(eye+sun))),25);
                // Cool skylight across the back of the hand and warm light
                // transmitted through the thin edges of fingers in silhouette.
                half3 fill=lerp(half3(.59,.50,.52),half3(1.09,1.21,1.38),sky);
                half bounce=saturate(dot(n,normalize(eye+half3(-.54,.87,.18))));
                fill+=bounce*bounce*half3(.15,.17,.20);
                half3 col=i.paint.rgb*(fill+warm*_LightColor0.rgb*.54);
                half grazing=pow(saturate(1-dot(n,eye)),1.7);
                half through=saturate(dot(-eye,sun));
                col+=grazing*half3(.24,.068,.024)*(.25+warm+through*.43);
                col+=edge*half3(.34,.18,.044)*warm;
                col+=shine*lerp(.045,.27,i.paint.a)*half3(1,.82,.62);
                // Fine work-worn shading, registered in undeformed hand space.
                float2 uv=i.rest.xy;
                float dorsal=smoothstep(.04,.18,i.rest.z)*(1-i.paint.a);
                float x=frac(uv.x/.226)-.5;
                float joint=uv.y+.069*uv.x-.106*x*x;
                float knuckle=(1-smoothstep(0,.125,abs(joint-.276)))*(1-smoothstep(.12,.46,abs(x)));
                float valley=smoothstep(.32,.5,abs(x))*smoothstep(-.14,.26,uv.y);
                float furrow=abs(joint-.246+.02*x*x);
                float detail=1-smoothstep(.002,.009,furrow);
                col*=1+dorsal*(knuckle*.14-valley*.15-detail*.046);
                col+=dorsal*knuckle*half3(.091,.009,.004);
                float2 cell=floor(uv*24);
                float random=frac(52.982*frac(dot(cell,float2(.06711,.00583))));
                float speck=1-smoothstep(.067,.18,length(frac(uv*24)-.5));
                col*=1-.23*dorsal*step(.946,random)*speck;
                col+=i.paint.a*half3(.086,.071,.058)*bounce;
                float3 toCoal=i.view+_CoalBounce.xyz;
                float d2=max(.001,dot(toCoal,toCoal));
                half facing=saturate(.45+.55*dot(n,toCoal*rsqrt(d2)));
                half spill=_CoalBounce.w*(.73+.37*_FarmNight)/(1+34*d2);
                col+=spill*(.21+.79*facing)*half3(.88,.29,.07);
                return half4(col*lerp(1,_SkinColor.rgb/half3(.78,.462,.261),_SkinColor.a),1);
            }
            ENDCG
        }
    }
}
