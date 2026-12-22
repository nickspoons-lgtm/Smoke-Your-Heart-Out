Shader "SmokeYourHeartOut/Field Glass"
{
    Properties
    {
        _Color ("Glass tint", Color) = (.3,.8,1,.34)
        _Liquid ("Fluid", Float) = 0
        _Slope ("Surface tilt", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        // Share a single scene sample across all the curved glass parts.
        GrabPass { "_GlassBackdrop" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _Liquid;
            sampler2D _GlassBackdrop;
            float4 _Slope;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                half height : TEXCOORD2;
                float4 screen : TEXCOORD3;
            };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                if (_Liquid > .5)
                {
                    float surface = smoothstep(-.015,.124,input.vertex.y);
                    float offset = dot(input.vertex.xz,_Slope.xy);
                    input.vertex.y += surface*offset;
                    input.vertex.xz *= 1-smoothstep(.135,.24,input.vertex.y)*.15;
                    input.normal.xz -= _Slope.xy * max(0,input.normal.y);
                }
                o.height = input.texcoord.y;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.screen = ComputeGrabScreenPos(o.pos);
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.view = WorldSpaceViewDir(input.vertex);
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                half3 v = normalize(i.view);
                half rim = pow(1-saturate(dot(n,v)),2.4);
                half3 reflected = reflect(-v,n);
                half sky = smoothstep(-.22,.48,reflected.y);
                half3 tint = lerp(_Color.rgb * half3(.31,.56,.66), _Color.rgb, sky);
                half3 eyeNormal = mul((half3x3)UNITY_MATRIX_V,n);
                half glint = 1-smoothstep(.025,.078,abs(eyeNormal.x+.52));
                glint *= smoothstep(-.44,.06,eyeNormal.y) * (1-smoothstep(.45,.73,eyeNormal.y));
                half sun = pow(saturate(dot(reflected,normalize(half3(.22,.208,.953)))),36);
                half3 glass = lerp(tint,half3(.7,1,.98),rim);
                half opacity = _Color.a;
                half horizon = 1-smoothstep(.02,.16,abs(reflected.y-.08));
                half streak = 1-smoothstep(.012,.04,abs(eyeNormal.x-.66));
                glass += glint*.52 + sun*half3(1,.77,.44) + streak*.32;
                glass += horizon*half3(.38,.14,.075);
                if (_Liquid > .5)
                {
                    half meniscus = 1-smoothstep(.02,.09,abs(i.height-.625));
                    half thickness = saturate(dot(n,v));
                    half top = smoothstep(.15,.94,n.y);
                    half focus = pow(saturate(.5-.5*eyeNormal.x),5)*smoothstep(.64,.12,i.height);
                    glass = lerp(_Color.rgb*half3(.25,.43,.65),_Color.rgb,i.height);
                    glass += (rim*.25 + meniscus*.46 + glint*.45 + sun*.6 + focus*.51)*half3(.82,1,1);
                    glass = lerp(glass, _Color.rgb*.84+half3(.23,.17,.11),top*.68);
                    opacity *= .56 + thickness*.32 + meniscus*.48;
                }
                if (_Liquid < .5 && _Color.a < .2)
                {
                    float2 screenUV = i.screen.xy/i.screen.w;
                    float2 bend = eyeNormal.xy*(.009+.029*rim);
                    half3 environment = tex2D(_GlassBackdrop,clamp(screenUV-bend,.002,.998)).rgb;
                    half darkLine = 1-smoothstep(.006,.052,abs(abs(eyeNormal.x)-.79));
                    half fresnel = pow(1-saturate(dot(n,v)),4);
                    glass = lerp(environment*_Color.rgb,glass,.17+rim*.67);
                    glass *= 1-.65*darkLine;
                    glass += .48*glint+.48*streak+.34*fresnel+sun*half3(.95,.69,.41);
                    opacity = .61;
                }
                return fixed4(glass,saturate(opacity + rim*.72 + glint*.36 + sun + streak*.36));
            }
            ENDCG
        }
    }
}
