Shader "Farm/PressedAmber"
{
    Properties
    {
        _StrainInk ("Strain",Color)=(0,0,0,0)
        [HideInInspector] _Packing ("Jar fill",Vector)=(0,0,0,0)
        _MainTex ("Resin", 2D) = "white" {}
        [HideInInspector] _Molten ("Liquid surface",Float) = 0
        _Heat ("Warmth", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            half4 _StrainInk;
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "JarPacking.cginc"
            sampler2D _MainTex;
            half _Heat, _FarmNight, _Molten;
            struct V {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };
            V vert(appdata_full v)
            {
                SettleStock(v.vertex,v.texcoord1.xy);
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=v.texcoord.xy;
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 r=reflect(-eye,n);
                half rim=pow(1-saturate(dot(n,eye)),3);
                // Slight parallax between the outer skin and suspended bubbles.
                half3 skin=tex2D(_MainTex,i.uv).rgb;
                half3 core=tex2D(_MainTex,.82*i.uv+.09+.037*r.xy).rgb;
                half density=saturate(.46*skin.r+.27*core.g+.16*skin.g);
                half3 body=lerp(half3(.28,.033,.004),half3(1,.55,.048),density);
                half3 sun=normalize(_WorldSpaceLightPos0.xyz);
                half wrap=saturate(.58+.42*dot(n,sun));
                half3 color=body*(.55+.47*wrap+.61*_Heat-.21*_FarmNight);
                color+=half3(.86,.33,.027)*(.32*rim+.15*core.r+.18*_Heat);
                half glint=pow(saturate(dot(r,sun)),64);
                half strip=1-smoothstep(.02,.105,abs(r.y-.46+.14*r.x));
                color+=half3(1,.89,.61)*(glint*.68+strip*(.18+.34*rim)+.26*skin.b);
                if(_Molten>.5)
                {
                    // The two long reflections are the heated edge and the window.
                    half key=1-smoothstep(.017,.078,abs(r.y+.23*r.x-.19));
                    half window=1-smoothstep(.025,.132,abs(r.x-.29*r.y+.48));
                    half depth=saturate(.86-abs(i.uv.x-.5)*1.37);
                    color*=lerp(half3(1,1.18,.88),half3(.77,.53,.32),depth);
                    color+=half3(1,.86,.41)*(key*.77+window*.42+rim*.31);
                }
                color=lerp(color,_StrainInk.rgb*(.28+.89*color.r)+color.g*.25,_StrainInk.a*.89);
                UNITY_APPLY_FOG(i.fogCoord,color);
                return half4(color,1);
            }
            ENDCG
        }
    }
}
