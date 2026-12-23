Shader "SmokeYourHeartOut/Field Glass"
{
    Properties
    {
        _Color ("Glass tint", Color) = (.3,.8,1,.34)
        _Liquid ("Fluid", Float) = 0
        _Style ("Hand blown trim", Float) = 0
        _Draw ("Inhale", Float) = 0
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
            float _Style, _Draw, _FarmNight;
            sampler2D _GlassBackdrop;
            float4 _Slope;
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                half height : TEXCOORD2;
                float4 screen : TEXCOORD3;
                float3 local : TEXCOORD4;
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
                o.local = input.vertex.xyz;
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
                    half focus = pow(saturate(.5-.5*eyeNormal.x),5)*(1-smoothstep(.12,.64,i.height));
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
                    // Ground reflection across the inner wall keeps thin tubing legible in backlight.
                    half wall = smoothstep(.055,.49,rim)*(1-smoothstep(.64,.98,rim));
                    half3 ground = lerp(half3(.043,.103,.14),half3(.15,.084,.19),saturate((_Color.r-.74)*14));
                    glass = lerp(glass,ground,wall*.78);
                    opacity = .44+.31*wall;
                    if (_Style>.5)
                    {
                        float y=i.local.y;
                        float angle=atan2(i.local.z,i.local.x);
                        float rig=step(1.5,_Style);
                        float wave=sin(angle*7+y*33);
                        float band=lerp(abs(y-.871)-.022,abs(y-.584)-.024,rig);
                        float baseBand=lerp(abs(y+.053)-.026,abs(y-.204)-.017,rig);
                        float braid=lerp(abs(y-.299-.018*wave),abs(y-.36-.013*wave),rig);
                        float enamel=1-smoothstep(-.001,.003,min(min(band,baseBand),braid-.006));
                        float thread=1-smoothstep(.001,.004,abs(braid-.013));
                        float3 glaze=lerp(float3(.011,.335,.303),float3(.281,.068,.379),rig);
                        float3 skyTint=lerp(float3(.67,.95,.886),float3(.862,.74,.981),rig);
                        float3 reflection=lerp(glaze*.32,skyTint,sky)*(.46+.26*rim);
                        float edge=smoothstep(.025,.71,rim);
                        float border=smoothstep(.03,.29,rim)*(1-smoothstep(.48,.98,rim));
                        glass=lerp(environment*skyTint,reflection,.18+.57*edge);
                        glass=lerp(glass,glaze*.31,saturate(.67*border+.34*darkLine));
                        // Vapor follows the rising draw, then clears toward the mouth.
                        float turbulence=sin(11*angle+22*y-_Draw*29)*.022+sin(26*y-_Draw*41)*.03;
                        float flow=y+turbulence;
                        float fill=smoothstep(.18,.54,_Draw)*(1-smoothstep(.56,.78,_Draw));
                        float cloud=fill*smoothstep(.07,.18,flow)*(1-smoothstep(_Draw*1.53-.15,_Draw*1.53+.12,flow));
                        glass=lerp(glass,skyTint*.82,cloud*(.62+.15*wave));
                        glass=lerp(glass,glaze*(.38+.75*sky)+.12*skyTint*edge,enamel);
                        glass=lerp(glass,float3(.96,.53,.132),thread);
                        glass+=(.55*glint+.19*streak+.19*fresnel)*skyTint+sun*float3(.97,.66,.41);
                        glass*=1-.22*_FarmNight;
                        opacity=lerp(.36+.27*cloud,.97,saturate(enamel+thread+border));
                    }
                }
                return fixed4(glass,saturate(opacity + rim*.72 + glint*.36 + sun + streak*.36));
            }
            ENDCG
        }
    }
}
