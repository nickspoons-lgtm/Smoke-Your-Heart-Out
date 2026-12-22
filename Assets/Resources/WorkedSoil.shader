Shader "SmokeYourHeartOut/WorkedSoil"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Base Color", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,2)) = 1
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _OcclusionMap ("Ambient Occlusion", 2D) = "white" {}
        _HeightMap ("Height", 2D) = "gray" {}
        _HeightStrength ("Height Strength", Range(0,0.08)) = 0.018
        _YardShade ("Contact mask", 2D) = "black" {}
        _Earth ("Soil, ridge or lane", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        #pragma target 3.0
        #include "Shaders/Canopy.cginc"
        sampler2D _YardShade, _MainTex, _BumpMap, _RoughnessMap, _OcclusionMap, _HeightMap;
        fixed4 _Color;
        half _NormalStrength, _HeightStrength;
        half _Earth;
        half _FarmRain, _ReflectionStrength;
        sampler2D _RainMirror;
        float4x4 _WaterVP;

        float3 Splash(float2 samplePos,float clock)
        {
            float2 cell=floor(samplePos);
            float3 h=frac(float3(cell.xyx)*float3(.1031,.11369,.13787));
            h+=dot(h,h.yzx+19.19);
            float3 random=frac((h.xxy+h.yzz)*h.zyx);
            float2 offset=frac(samplePos)-.5-(random.xy-.5)*.23;
            float r=length(offset);
            float t=frac(clock+random.z);
            float band=r-t*.275;
            float ripple=(1-smoothstep(.002,.022,abs(band)))*(1-t)*smoothstep(0,.08,t);
            ripple*=smoothstep(.22,.74,random.x);
            return float3(offset/max(.001,r)*ripple,ripple);
        }
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; };
        void surf(Input input, inout SurfaceOutputStandardSpecular output)
        {
            float2 ground = input.worldPos.xz;
            float2 coord = ground*.72;
            half height = tex2D(_HeightMap, coord).r;
            float2 uv = coord + ParallaxOffset(height, _HeightStrength, normalize(input.viewDir));
            fixed4 baseColor = tex2D(_MainTex, uv) * _Color;
            output.Albedo = baseColor.rgb;
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, uv), _NormalStrength);
            output.Specular = half3(.068,.061,.059) + _FarmRain*.036;
            output.Smoothness = saturate(1 - tex2D(_RoughnessMap, uv).r);
            output.Occlusion = tex2D(_OcclusionMap, uv).r;
            {
                // The larger stains cross UV boundaries between furrows and the lane.
                float2 broadUV = mul(float2x2(.096,-.062,.062,.096),ground);
                half stain = tex2D(_HeightMap,broadUV).r;
                half grain = tex2D(_HeightMap,uv.yx*2.61).r;
                half2 grit = UnpackNormal(tex2D(_BumpMap,uv.yx*3.17)).yx;
                output.Normal = normalize(half3(output.Normal.xy*1.42+grit*.77,output.Normal.z));
                half crest = _Earth == 2 ? smoothstep(.016,.16,input.worldPos.y) : .6;
                half damp = saturate((.58-stain)*2.8 + (.49-height)*1.3 + (.5-crest)*.84 + _FarmRain*.31);
                half3 earth = lerp(half3(.46,.45,.52),half3(.89,1.02,.98),1-damp);
                earth *= lerp(.78,1.12,crest) * clamp(.52+height*.69+grain*.36,.4,1.5);
                if (_Earth == 2)
                {
                    // Center a dark planting pocket on each actual root position.
                    float2 cell = frac((ground+float2(0,.35))/float2(.88,1.02)+float2(0,.5))-.5;
                    float rootRadius = length(cell*float2(.83,1)) + (grain-.5)*.10;
                    half pocket = 1-smoothstep(.041,.144,rootRadius);
                    earth *= 1-.63*pocket;
                    earth *= 1+.16*(1-smoothstep(.01,.056,abs(rootRadius-.148)));
                }
                half contact=0;
                if (_Earth != 2 && ground.y<1 && ground.y>-39 && abs(ground.x)<80)
                {
                    // Feather compacted earth into the grass verge and field.
                    float edgeNoise=(stain-.5)*2.6+(height-.5)*.89+(grain-.5)*.28;
                    float road=max(abs(ground.y+7)-3.71,abs(ground.x)-68);
                    float yard=max(abs(ground.y+19)-8.82,abs(ground.x+36)-30);
                    half worn=1-smoothstep(-.86,.96,min(road,yard)+edgeNoise);
                    half grass=smoothstep(-.89,1.33,max(abs(ground.x)-66,-ground.y-28)+edgeNoise*2.2);
                    grass*=(1-smoothstep(72,80,abs(ground.x)))*(1-smoothstep(-4,-1,ground.y));
                    half3 tint=lerp(half3(.58,.48,.42),half3(1,.89,.73),worn);
                    output.Albedo=baseColor.rgb/max(_Color.rgb,.001)*lerp(tint,half3(.39,.56,.16),grass*(1-worn));
                    half2 garden=tex2D(_YardShade,(ground+float2(80,39))/float2(160,40)).rg;
                    contact=.74*garden.r;
                    half turf=smoothstep(.08,.82,garden.g+(grain-.5)*.51+(height-.5)*.43)*saturate(garden.g*5);
                    half3 moss=lerp(half3(.13,.26,.054),half3(.48,.64,.145),saturate(stain+grain-.5));
                    output.Albedo=lerp(output.Albedo,moss,turf*.92);
                }
                if (_Earth == 3 && ground.y < -3)
                {
                    float2 lane = float2(ground.x,ground.y+7);
                    float track = abs(abs(lane.y+.1*sin(lane.x*.42))-.94);
                    float tread = abs(frac(lane.x*3.4+track*2.8)-.5);
                    half wheel = (1-smoothstep(.165,.23,track)) * (1-smoothstep(12,26,distance(input.worldPos,_WorldSpaceCameraPos)));
                    earth *= 1-wheel*(.26+.41*(1-smoothstep(.08,.19,tread)));
                }
                output.Albedo *= earth*lerp(.58,1.14,smoothstep(.27,.7,grain));
                output.Albedo *= 1-.56*contact;
                output.Smoothness = .025 + .068*damp + _FarmRain*.35*damp;
                output.Occlusion *= (.62+.38*crest)*(1-.69*contact);
                output.Emission = output.Albedo * half3(.17,.24,.26)
                    + half3(.098,.066,.069)*(.78+grain*.54)*(1-_FarmRain*.38)*(1-.71*contact);
            }
            UNITY_BRANCH if (_Earth==3 && _ReflectionStrength>.001 && input.worldPos.y>-.002)
            {
                float2 p=input.worldPos.xz;
                float2 warp=float2(sin(p.y*1.28+p.x*.53),sin(p.x*.79-p.y*1.43));
                float hollows=sin(p.x*1.96+p.y*.88+warp.x)+cos(p.y*2.95+warp.y*1.36);
                half detail=tex2D(_HeightMap,p*.32).r;
                float lane=abs(abs(p.y+7+.1*sin(p.x*.42))-.94);
                float depth=hollows*.24+(.45-detail)*1.09+.29*(1-smoothstep(.12,.42,lane));
                float water=smoothstep(.23,.43,depth-(1-_FarmRain)*.77)*_ReflectionStrength;
                float3 ring=Splash(p*2.7,_Time.y*1.15)+Splash(p.yx*2.17+12.73,_Time.y*.87).yxz;
                float4 projected=mul(_WaterVP,float4(p.x,0,p.y,1));
                float2 coordMirror=projected.xy/max(.001,projected.w)*.5+.5;
                float border=max(abs(coordMirror.x-.5),abs(coordMirror.y-.5));
                water*=(1-smoothstep(.445,.496,border))*(1-smoothstep(14,33,distance(input.worldPos,_WorldSpaceCameraPos)));
                ring*=1-smoothstep(3,10,distance(input.worldPos,_WorldSpaceCameraPos));
                float2 wobble=output.Normal.xy*.007+ring.xy*.018+warp*.0017;
                half3 reflection=tex2D(_RainMirror,coordMirror+wobble).rgb;
                float facing=normalize(_WorldSpaceCameraPos-input.worldPos).y;
                half glint=.26+.42*(1-saturate(facing));
                output.Normal=normalize(lerp(output.Normal,half3(ring.xy*.1,1),water*.97));
                output.Albedo*=1-water*.8;
                output.Smoothness=lerp(output.Smoothness,.72,water);
                output.Emission=lerp(output.Emission,reflection*glint+ring.z*half3(.23,.23,.21),water);
            }
            half shade = CanopyShade(input.worldPos)*(1-.45*_FarmRain);
            half3 shadeTint = lerp(half3(1,1,1),half3(.62,.72,.86),shade);
            output.Albedo *= shadeTint;
            output.Emission *= shadeTint;
            output.Specular *= 1-.7*shade;
            output.Alpha = baseColor.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
