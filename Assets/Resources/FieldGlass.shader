Shader "SmokeYourHeartOut/Field Glass"
{
    Properties
    {
        _StrainInk ("Strain",Color)=(0,0,0,0)
        _Color ("Glass tint", Color) = (.3,.8,1,.34)
        _Liquid ("Fluid", Float) = 0
        _Style ("Hand blown trim", Float) = 0
        _Draw ("Inhale", Float) = 0
        _Outlet ("Air outlet", Vector) = (0,0,0,0)
        _Slope ("Surface tilt", Vector) = (0,0,0,0)
        _Caustics ("Focused light",2D)="black"{}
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
            half4 _StrainInk;
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _Liquid;
            float _Style, _Draw, _FarmNight;
            sampler2D _GlassBackdrop, _Caustics;
            float4 _Slope, _Outlet;
            float2 RippleCenter()
            {
                return _Outlet.xz-.085*_Slope.xy-float2(.044*step(.04,_Outlet.y),0);
            }
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 view : TEXCOORD1;
                half height : TEXCOORD2;
                float4 screen : TEXCOORD3;
                float3 local : TEXCOORD4;
                float2 tube : TEXCOORD5;
            };
            Varyings vert(appdata_full input)
            {
                Varyings o;
                // The five pearls in the front return follow a spline on the CPU.
                if (_Liquid > 1.5 && _Liquid < 2.5)
                {
                    float k=input.texcoord1.x, seed=input.texcoord1.y;
                    float t=frac(_Slope.z*(2.41+seed*1.53)+k*.4142);
                    float strength=smoothstep(.13,.31,_Slope.z)*(1-smoothstep(.59,.77,_Slope.z));
                    float a=k*2.4+t*(1.4+seed);
                    float2 spread=float2(cos(a),sin(a));
                    float2 drift=spread*(.009+t*(.021+.027*seed))-_Slope.xy*t*.085;
                    // The rig vents sideways around its flared diffuser, clear of the feed pipe.
                    float rigVent=step(.04,_Outlet.y);
                    drift.x-=rigVent*(.029+.025*t);
                    drift.y+=rigVent*.017*cos(k);
                    float2 center=_Outlet.xz+drift;
                    center*=min(1,lerp(.098,.124,rigVent)/max(.0001,length(center)));
                    float waterline=.124+dot(center,_Slope.xy);
                    float rise=t*(.64+.36*t);
                    float radius=(.004+.011*seed*seed)*strength*smoothstep(0,.12,t)*(1-smoothstep(.91,1,t));
                    float3 pos=float3(center.x,lerp(_Outlet.y,waterline-radius,rise),center.y);
                    input.vertex.xyz=pos+radius*input.vertex.xyz*float3(1,.88+.14*sin(19*t+k),1);
                    input.normal=normalize(input.vertex.xyz-pos+float3(0,.000001,0));
                }
                else if (_Liquid > .5 && _Liquid < 1.5)
                {
                    float2 d=input.vertex.xz-RippleCenter();
                    float dist=length(d);
                    float motion=smoothstep(.14,.32,_Slope.z)*(1-smoothstep(.59,.79,_Slope.z));
                    float wave=motion*smoothstep(.73,.99,input.normal.y)*(1-smoothstep(.015,.115,dist));
                    float phase=dist*146-_Slope.z*61;
                    float surface = smoothstep(-.015,.124,input.vertex.y);
                    float offset = dot(input.vertex.xz,_Slope.xy);
                    input.vertex.y += surface*offset+.0034*wave*sin(phase);
                    input.vertex.xz *= 1-smoothstep(.135,.24,input.vertex.y)*.15;
                    input.normal.xz -= _Slope.xy * max(0,input.normal.y);
                    input.normal.xz -= .49*wave*cos(phase)*d/max(dist,.0001);
                }
                o.tube=input.texcoord.xy;
                o.local = input.vertex.xyz;
                o.height = saturate((input.vertex.y-dot(input.vertex.xz,_Slope.xy)+.062)*5.2);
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
                if (_Liquid > 1.5)
                {
                    half pin=pow(saturate(dot(eyeNormal,normalize(half3(-.43,.51,.72)))),32);
                    half crescent=smoothstep(.16,.57,rim)*(1-smoothstep(.6,.99,rim));
                    half3 pearl=lerp(half3(.05,.19,.28),half3(.87,.97,1),saturate(pin+1.36*crescent+.43*eyeNormal.y));
                    pearl+=.24*pow(saturate(dot(eyeNormal,normalize(half3(.57,-.63,.48)))),16);
                    return half4(pearl+pin*.42,saturate(.32+pin+crescent*.9+.34*rim));
                }
                if (_Liquid > .5)
                {
                    float levelY=i.local.y-dot(i.local.xz,_Slope.xy);
                    half meniscus = 1-smoothstep(.001,.009,abs(levelY-.132));
                    half thickness = saturate(dot(n,v));
                    half top = smoothstep(.15,.94,n.y);
                    half focus = pow(saturate(.5-.5*eyeNormal.x),5)*(1-smoothstep(.12,.64,i.height));
                    glass = lerp(_Color.rgb*half3(.16,.37,.61),_Color.rgb,smoothstep(-.055,.144,levelY));
                    glass += (rim*.25 + meniscus*.46 + glint*.45 + sun*.6 + focus*.51)*half3(.82,1,1);
                    glass = lerp(glass, _Color.rgb*.84+half3(.23,.17,.11),top*.68);
                    float active=smoothstep(.14,.32,_Slope.z)*(1-smoothstep(.59,.79,_Slope.z));
                    float2 delta=i.local.xz-RippleCenter();
                    float radial=length(delta);
                    float crossWave=length(delta+float2(.026,-.018));
                    float ripple=sin(176*radial-_Slope.z*71+sin(i.local.x*73));
                    float echo=sin(142*crossWave-_Slope.z*61+sin(i.local.z*92));
                    float band=pow(saturate(.61*ripple+.39*echo),3)*active*(1-smoothstep(.018,.144,radial));
                    float lip=1-smoothstep(.0005,.0025,abs(levelY-.129));
                    glass+=half3(.58,.82,.95)*(band*top*.43+lip*.46);
                    float2 causticUV=.5+i.local.xy*1.84+i.local.z*float2(.34,.61);
                    float clock=_Time.y*.7+_Slope.z*2.5;
                    float2 flow=float2(sin(clock+levelY*31),cos(clock*.79+i.local.x*18));
                    float2 agitation=(.009+.018*active)*flow+_Slope.xy*.11;
                    half lightA=tex2D(_Caustics,causticUV+agitation).r;
                    half lightB=tex2D(_Caustics,causticUV.yx-agitation*.71).r;
                    half web=smoothstep(.26,.91,lightA*.63+lightB*.53);
                    glass+=half3(.36,.79,.89)*web*(.61-.42*top);
                    glass*=1-.31*_FarmNight;
                    opacity *= .78 + thickness*.18 + meniscus*.38+lip*.13;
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
                    if (_Style>2.5)
                    {
                        // Continuous path from the quartz cup through the sleeve to the diffuser.
                        float travel=i.tube.x;
                        float across=i.tube.y;
                        float roll=sin(35*travel-32*_Draw+across*4);
                        float front=_Draw*3.64-.83;
                        float fog=smoothstep(-.14,.08,front-travel)*(1-smoothstep(.97,1.71,front-travel));
                        float smoke=saturate(.66+roll*.14+.14*sin(11*across+travel*34-_Draw*57));
                        float quartzLine=1-smoothstep(.018,.105,abs(across-.57-.082*sin(travel*19)));
                        float tint=smoothstep(.28,.93,abs(across));
                        float3 violet=lerp(float3(.13,.042,.21),float3(.67,.53,.89),.53+.39*eyeNormal.y);
                        glass=lerp(glass,violet,.36+.32*tint);
                        glass=lerp(glass,float3(.95,.863,.998),fog*smoke);
                        glass+=float3(.64,.81,1)*(.63*quartzLine+.39*fresnel+.18*streak);
                        float weld=min(abs(travel-.062),abs(travel-.696));
                        glass=lerp(glass,float3(1,.562,.122),1-smoothstep(.003,.007,weld));
                        opacity=.73+.22*tint+.05*fog;
                    }
                    else if (_Style>.5)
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
                        float eddy=sin(6*angle+23*y-_Draw*30+sin(13*y+angle*3-_Draw*21));
                        float veil=.52+.24*eddy+.11*wave;
                        half3 plume=lerp(skyTint*.93,.21+_StrainInk.rgb*.86,_StrainInk.a*.86);
                        glass=lerp(glass,plume,cloud*min(.96,veil+.14));
                        glaze=lerp(glaze,_StrainInk.rgb,_StrainInk.a*.66*smoothstep(.07,.28,_Draw)*(1-smoothstep(.73,.98,_Draw)));
                        glass=lerp(glass,glaze*(.38+.75*sky)+.12*skyTint*edge,enamel);
                        glass=lerp(glass,float3(.96,.53,.132),thread);
                        glass+=(.55*glint+.19*streak+.19*fresnel)*skyTint+sun*float3(.97,.66,.41);
                        glass*=1-.22*_FarmNight;
                        opacity=lerp(.36+.27*cloud,.97,saturate(enamel+thread+border));
                        // The backdrop was captured before filling the vessel. Below the
                        // tilted waterline let the actual liquid show through the wall.
                        float height=y-dot(i.local.xz,_Slope.xy);
                        float submerged=(1-smoothstep(.118,.135,height))*smoothstep(-.071,-.035,y);
                        opacity*=1-.82*submerged*(1-enamel)*(1-border);
                    }
                }
                if(_Liquid<.5 && _Color.a<.2){
                    // Curved glass catches cool sky light even against the dark ridge.
                    half frostLine=smoothstep(.18,.61,rim)*(1-smoothstep(.73,.98,rim));
                    half shoulder=smoothstep(-.52,.77,reflected.y);
                    half catchLight=_FarmNight*(.49*frostLine*(.29+.71*shoulder)+.34*glint+.18*streak);
                    glass+=catchLight*half3(.57,.83,1);
                    opacity+=catchLight*.43;
                }
                return fixed4(glass,saturate(opacity + rim*.72 + glint*.36 + sun + streak*.36));
            }
            ENDCG
        }
    }
}
