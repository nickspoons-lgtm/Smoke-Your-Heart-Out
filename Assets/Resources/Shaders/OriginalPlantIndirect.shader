Shader "SmokeYourHeartOut/OriginalPlantIndirect"
{
    Properties
    {
        [HideInInspector] _Bract ("Flower detail",2D)="white"{}
        [HideInInspector] _CloseFlower ("Detailed",Float)=0
        [HideInInspector] _StartRoot ("Root offset",Float)=0
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0,1)) = 0.28
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _OcclusionMap ("Ambient Occlusion", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.18
        _Metallic ("Metallic", Range(0,1)) = 0
        _SwayStrength ("Sway", Range(0,0.1)) = 0.035
        _GoldMode ("Golden Plant", Range(0,1)) = 0
        _PlantPart ("Stem / leaf / flower", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 220
        Cull Off

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert finalcolor:finishRows
        #pragma target 4.5
        #include "Canopy.cginc"
        #pragma multi_compile_instancing
        #pragma instancing_options procedural:setup

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _RoughnessMap;
        sampler2D _OcclusionMap;
        fixed4 _Color;
        half _NormalStrength;
        half _Glossiness;
        half _Metallic;
        float _SwayStrength;
        half _GoldMode, _FarmRain;
        half _PlantPart;
        float _CloseFlower;
        float _StartRoot;
        sampler2D _Bract;
        float4 _PickupFrame, _CutFocus;

        #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
        StructuredBuffer<float4> _VisiblePlantData;
        #endif

        void setup()
        {
            #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
            float4 plant = _VisiblePlantData[unity_InstanceID+(uint)_StartRoot];
            // Standing roots and transient cut stems both use unit scale.
            plant.w = 1;
            unity_ObjectToWorld._11_21_31_41 = float4(plant.w, 0, 0, 0);
            unity_ObjectToWorld._12_22_32_42 = float4(0, plant.w, 0, 0);
            unity_ObjectToWorld._13_23_33_43 = float4(0, 0, plant.w, 0);
            unity_ObjectToWorld._14_24_34_44 = float4(plant.xyz, 1);
            unity_WorldToObject = unity_ObjectToWorld;
            unity_WorldToObject._14_24_34 *= -1;
            unity_WorldToObject._11_22_33 = 1.0 / unity_WorldToObject._11_22_33;
            #endif
        }

        struct Input
        {
            float2 uv_MainTex;
            half plantHeight;
            half targeted;
            half exposure;
            half strain;
            float3 worldPos;
        };

        void vert(inout appdata_full vertex, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input, output);
            float3 worldOrigin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
            float height = saturate(vertex.vertex.y / 1.65);
            output.plantHeight = height;
            output.strain=FarmStrain(worldOrigin.xz);
            float wind=RowWind(worldOrigin.xz);
            float rootLight=RowExposure(worldOrigin.xz);
            output.exposure=rootLight+.14*wind;
            float2 delta=worldOrigin.xz-_CutFocus.xz;
            output.targeted=_CutFocus.w*(1-step(.01,dot(delta,delta)));
            // Keep each crown intact as wind passes down the row.
            float phase = _Time.y * 1.25 + worldOrigin.x * 0.19 + worldOrigin.z * 0.13;
            phase+=(output.exposure-1)*3.2;
            float sway = sin(phase) + sin(phase * 0.47 + 1.8) * 0.35;
            vertex.vertex.x += (sway+wind*1.28) * _SwayStrength * height * height;
            vertex.vertex.z += cos(phase * 0.83) * _SwayStrength * 0.55 * height * height;
            #ifdef UNITY_PROCEDURAL_INSTANCING_ENABLED
            vertex.vertex.y-=height*CrownDrop(rootLight,wind);
            // The pickup parts standing crops without removing their harvest bits.
            float2 offset=worldOrigin.xz-_PickupFrame.xy;
            UNITY_BRANCH if(dot(offset,offset)<23 && dot(_PickupFrame.zw,_PickupFrame.zw)>.5)
            {
                float2 across=float2(-_PickupFrame.w,_PickupFrame.z);
                float side=dot(offset,across);
                float edge=max(abs(side)-1.55,abs(dot(offset,_PickupFrame.zw))-2.94);
                float bend=1-smoothstep(-.14,.93,edge);
                vertex.vertex.xz+=across*sign(side)*height*bend*.88;
                vertex.vertex.y*=1-.89*bend;
            }
            // Gusts travel across the crop. Keep each blade attached at its petiole.
            if (_PlantPart == 1)
            {
                float flex = vertex.texcoord.y * vertex.texcoord.y;
                float flutter = sin(phase*2.9 + dot(vertex.vertex.xyz,float3(8,13,5)));
                vertex.vertex.y += flex * (.019 * flutter * (.7 + .3*sway + wind) - .032*_FarmRain - .014*wind);
                // Push only the free tips away from the walker. The main stem,
                // flowers, cursor target and harvest location never move with it.
                float3 eye=_WorldSpaceCameraPos-worldOrigin;
                UNITY_BRANCH if(dot(eye.xz,eye.xz)<3.24 && eye.y<2.3)
                {
                    float2 gap=vertex.vertex.xz-eye.xz;
                    float press=(1-smoothstep(.016,.30,dot(gap,gap)))*flex*(1-smoothstep(1.72,2.3,eye.y));
                    vertex.vertex.xz+=gap*(press*.47);
                    vertex.vertex.y-=.135*press;
                }
            }
            float state=_VisiblePlantData[unity_InstanceID+(uint)_StartRoot].w;
            output.targeted=max(output.targeted,.39*step(1.5,state));
            float t = -state-1;
            UNITY_BRANCH if (t>=0)
            {
                // Pop free, hinge about the severed stem and fold into the pickup.
                float side = frac(dot(worldOrigin.xz,float2(.73,.39)))>.5 ? 1 : -1;
                float angle = side*(1.18*t*t+.24*sin(t*3.141593));
                float a,b;
                sincos(angle,a,b);
                float2x2 roll = float2x2(b,-a,a,b);
                vertex.vertex.xy = mul(roll,vertex.vertex.xy);
                vertex.normal.xy = mul(roll,vertex.normal.xy);
                vertex.tangent.xy = mul(roll,vertex.tangent.xy);
                vertex.vertex.xyz *= 1-smoothstep(.18,1,t);
                vertex.vertex.y += .21*sin(3.141593*t);
                vertex.vertex.x -= side*.17*t;
            }
            #endif
        }

        void finishRows(Input input, SurfaceOutputStandard o, inout fixed4 color)
        {
            float2 delta=input.worldPos.xz-_WorldSpaceCameraPos.xz;
            half fade=smoothstep(121,729,dot(delta,delta));
            if(fade<=0)return;
            #ifdef UNITY_PASS_FORWARDADD
            color.rgb*=1-fade;
            #else
            // Orthographic atlas views are captured above the farm. Only store
            // the diffuse tissue, with a soft vertical gradient through the crown.
            half crown=smoothstep(.22,.97,input.plantHeight);
            half3 green=lerp(half3(.022,.063,.024),half3(.123,.249,.047),crown);
            half3 tissue=green+o.Albedo*half3(.43,.34,.44);
            if(input.worldPos.y>100)color.rgb=tissue;
            else color.rgb=lerp(color.rgb,RowLight(StrainTint(tissue,input.strain,.43),input.worldPos,_FarmRain,input.exposure),fade);
            #endif
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float2 uv = input.uv_MainTex;
            float2 surfaceUV = uv;
            if (_PlantPart == 1)
            {
                // Follow the diagonal midrib in the SDXL tissue scan. Converge
                // the side veins at the tip instead of stretching the margins.
                float y = .064 + uv.y*.62;
                float x = .083 + y*(.865-.17*y);
                float width = .13 * (.22+.78*sin(uv.y*3.14159));
                surfaceUV = float2(x,y) + float2(1,-.72)*(uv.x-.5)*width;
            }
            half filament=0;
            if(_PlantPart==2)
            {
                filament=step(1.5,uv.x)*(1-step(3.5,uv.x));
                // Sample the resin and green tissue below the orange background.
                float patchId=floor(uv.y*.5+.15);
                uv.y-=2*patchId;
                float2 offset=frac(patchId*float2(.618034,.414214));
                surfaceUV=float2(.04,.025)+float2(.38,.21)*offset+float2(.24,.34)*float2(frac(uv.x),uv.y);
                if(patchId==0) surfaceUV=float2(.04,.02)+float2(.62,.55)*uv;
            }
            fixed4 albedo = tex2D(_MainTex, surfaceUV) * _Color;
            albedo.rgb = pow(saturate(albedo.rgb), 1.42);
            if (_PlantPart == 1)
            {
                float across = abs(uv.x-.5)*2;
                float tissue = saturate(.26+albedo.g*.9);
                float3 blade = lerp(float3(.009,.156,.054),float3(.216,.68,.029),smoothstep(.02,.98,uv.y));
                albedo.rgb = blade*tissue + albedo.rgb*float3(.18,.32,.17);
                // A raised midrib tapers into each tip. Fade small veins below pixel size.
                float footprint = max(.001,fwidth(across));
                float rib = 1-smoothstep(.008,.044+footprint,across);
                float veinPhase = uv.y*9 - across*.83 + .24*across*across + .076*sin(uv.y*32+uv.x*6);
                float spacing = fwidth(veinPhase);
                float lateralVein = (1-smoothstep(.008,.047+spacing,abs(frac(veinPhase)-.5)))
                                   * (1-smoothstep(.08,.42,spacing));
                float detail = 1-smoothstep(.07,.33,footprint);
                float margin = smoothstep(.79,1,across);
                float crease=abs(frac(veinPhase+.5)-.5);
                float pleat=smoothstep(.01,.38,crease)*detail;
                albedo.rgb *= (.67+.17*across+.16*pleat);
                float secondary=abs(frac(veinPhase*3.0+across*1.74)-.5);
                albedo.rgb+=float3(.041,.063,.014)*(1-smoothstep(.0,.082,secondary))*detail*(1-smoothstep(.028,.093,spacing));
                albedo.rgb += float3(.235,.272,.064)*detail*(rib*(1-.58*uv.y)+lateralVein*.35*(1-across));
                albedo.rgb += float3(.101,.133,.009)*margin*detail;
            }
            if (_PlantPart == 2)
            {
                float tip = smoothstep(.12,.95,uv.y);
                float2 blade=uv-float2(4,0);
                float sideLeaf=step(3.5,uv.x);
                float2 micro=uv*float2(37,39);
                micro.x+=micro.y*.46;
                micro.y+=micro.x*.28;
                float2 cell=floor(micro);
                float3 hash=frac(cell.xyx*float3(.1031,.103,.0973));
                hash+=dot(hash,hash.yzx+33.33);
                float2 jitter=frac((hash.xx+hash.yz)*hash.zy);
                float crystal=1-smoothstep(.032,.21,length(frac(micro)-.5+(jitter-.5)*.56));
                float fine=1-smoothstep(.5,2.1,length(fwidth(micro)));
                float ridge=1-smoothstep(.015,.055,abs(blade.x-.5));
                float curl=abs(uv.x-.56+.16*sin(uv.y*7.8+uv.x*2.3));
                float hair=(1-smoothstep(.013,.041,curl))*smoothstep(.24,.52,uv.y)*(1-smoothstep(.76,.96,uv.y));
                float3 green=lerp(float3(.017,.084,.053),float3(.37,.69,.094),tip);
                // Recessed joins and a lit shoulder break up the repeated calyx texture.
                float shoulder = sin(saturate(uv.y)*3.14159);
                float wrap = saturate(1-abs(uv.x-.5)*1.95);
                float3 tissue=albedo.rgb*float3(.64,.93,.78)+green*.35;
                tissue *= lerp(.54,1.14,saturate(.48*shoulder+.59*wrap+.21*tip));
                tissue += float3(.065,.094,.018)*shoulder*wrap;
                tissue*=.83+.28*jitter.x*fine;
                if(_CloseFlower>.5)
                {
                    float2 tile=frac(float2(input.uv_MainTex.y-uv.y, input.uv_MainTex.y-uv.y)*float2(.343,.287));
                    float2 detailUV=float2(.257,.428)+tile*float2(.115,.094)+float2(frac(uv.x),uv.y)*float2(.347,.274);
                    float3 resin=tex2D(_Bract,detailUV).rgb;
                    float relief=saturate(.22+1.48*resin.g-.21*resin.b);
                    tissue=lerp(tissue,tissue*(.5+.8*relief)+resin*float3(.24,.32,.19),.65);
                    tissue*=.57+.49*smoothstep(.01,.47,uv.y);
                    tissue+=float3(.14,.135,.08)*smoothstep(.46,.85,resin.g)*fine;
                    tissue=lerp(tissue,tissue*float3(.66,1.06,.76),.86);
                    float grains=frac(jitter.x+jitter.y);
                    tissue*=lerp(1,.85+.29*grains,fine);
                    tissue+=float3(.25,.236,.194)*smoothstep(.61,.9,grains)*fine*shoulder;
                    hair=0;
                }
                tissue=lerp(tissue,float3(.98,.32,.024),hair*.65);
                tissue+=float3(.63,.62,.49)*crystal*fine*smoothstep(.25,.85,jitter.y);
                float3 smallLeaf=lerp(float3(.012,.081,.037),float3(.112,.45,.068),tip);
                float fold=abs(blade.x-.5)*2;
                float vein=abs(frac(uv.y*5-fold*.57)-.5);
                smallLeaf+=float3(.072,.104,.016)*(1-smoothstep(.03,.10,vein))*(1-fold)*fine*sideLeaf;
                smallLeaf+=float3(.17,.22,.093)*crystal*fine*sideLeaf;
                albedo.rgb=lerp(tissue,smallLeaf+float3(.17,.23,.047)*ridge,sideLeaf);
                albedo.rgb=lerp(albedo.rgb,lerp(float3(1,.15,.016),float3(1,.73,.25),tip),filament);
            }
            float2 range=input.worldPos.xz-_WorldSpaceCameraPos.xz;
            float distance2=dot(range,range);
            float heightShade = lerp(.29, 1.06, smoothstep(.16, .96, input.plantHeight));
            float3 shade = lerp(float3(.48,.79,1.42),float3(1,1,1),heightShade);
            half3 dryPigment=albedo.rgb*shade*heightShade*.6;
            // Beyond the blend only diffuse pigment contributes to finishRows.
            // Avoid the normal, roughness, shadow and micro-lighting samples.
            UNITY_BRANCH if(distance2>=729)
            {
                output.Albedo=dryPigment;
                output.Alpha=1;
                return;
            }
            half strength=_PlantPart>1.5?.86:(_PlantPart>.5?.55*smoothstep(.28,.94,input.plantHeight):0);
            albedo.rgb=StrainTint(albedo.rgb,input.strain,strength);
            half glint = _GoldMode * step(1.5, _PlantPart) *
                (1 - smoothstep(3.0, 9.0, distance(input.worldPos, _WorldSpaceCameraPos)));
            float sparkle = pow(saturate(sin(dot(input.worldPos, float3(17.1, 31.7, 13.3)) * 4.0 + _Time.y * 3.2)), 18.0);
            float3 golden = lerp(float3(.38, .11, .012), float3(1.0, .72, .055), saturate(input.plantHeight * .78 + .18));
            albedo.rgb = lerp(albedo.rgb, golden * (.65 + .48 * albedo.g), glint);
            output.Albedo = albedo.rgb * shade * heightShade * .6;
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, surfaceUV), _NormalStrength);
            output.Metallic = _Metallic;
            output.Smoothness = saturate((1 - tex2D(_RoughnessMap, surfaceUV).r) * .5h + _Glossiness * .5h);
            if(_PlantPart==1)
            {
                float across=abs(uv.x-.5)*2;
                float grooves=sin(6.283185*(uv.y*9-across*.83+.24*across*across+.076*sin(uv.y*32+uv.x*6)));
                float detail=1-smoothstep(.009,.045,fwidth(uv.y));
                output.Normal=normalize(output.Normal+float3((uv.x-.5)*.26,.135*grooves,0)*detail);
                output.Smoothness=lerp(output.Smoothness,.57,_FarmRain);
                output.Albedo*=1-.14*_FarmRain;
            }
            output.Occlusion = tex2D(_OcclusionMap, surfaceUV).r * lerp(.21,.73,heightShade);
            output.Emission = albedo.rgb * (.032h + input.plantHeight * .046h) + glint * (golden * .13 + sparkle * float3(1, .8, .22));
            float3 ray = input.worldPos - _WorldSpaceCameraPos;
            float dist = max(.01,length(ray));
            float sunlight = pow(saturate(dot(ray/dist,float3(.22,.208,.953))),6);
            float canopy = smoothstep(.54,.98,input.plantHeight);
            float haze = smoothstep(2,26,dist);
            float3 skyFill = float3(.006,.023,.035)*(1-canopy);
            output.Emission += skyFill*(.28+heightShade*.36);
            if (_PlantPart == 0)
            {
                float rib = .5+.5*cos(uv.x*31.4159);
                float3 stalk = lerp(float3(.052,.119,.027),float3(.23,.39,.054),heightShade);
                output.Albedo += stalk*(.46+.23*rib);
                output.Emission += stalk*(.095+.05*rib);
            }
            if (_PlantPart == 1)
            {
                // Thin margins transmit more sunlight than the veins along the central rib.
                float edge = smoothstep(.31,.5,abs(uv.x-.5));
                float tissue = smoothstep(.03,.42,albedo.g);
                // Catch the serrations of the selected leaf in warm light.
                output.Emission += input.targeted * edge * (.41+.59*canopy)
                    * float3(.51,.35,.083);
                float backlight = (.13+.87*sunlight) * canopy * (.28+.72*tissue);
                output.Emission += float3(.52,.258,.009)*backlight*(.07+.91*edge);
                // Warm transmitted light along the blade, cool bounce in the lower whorls.
                float through = (.27+.73*canopy)*(.38+.62*tissue);
                float closeLight=1-smoothstep(3,12,dist);
                float transmitted=closeLight*through*(.32+.68*sunlight)*(1-.79*_FarmNight)*(1-.51*_FarmRain);
                output.Emission += float3(.027,.071,.005)*through;
                output.Emission += float3(.096,.036,.009)*transmitted*(.35+.65*uv.y);
                output.Emission += float3(.094,.077,.002)*sunlight*through*uv.y;
                output.Emission += float3(.003,.026,.012)*(1-canopy)*heightShade;
            }
            if (_PlantPart == 2)
            {
                float tip = smoothstep(.48,1,uv.y);
                output.Emission += float3(.082,.065,.013)*tip*canopy*(.36+sunlight);
                output.Emission += float3(.012,.025,.006)*heightShade;
            }
            half shadow = CanopyShade(input.worldPos)*(1-glint);
            output.Albedo *= lerp(half3(1,1,1),half3(.60,.74,.91),shadow);
            output.Emission *= 1-.35*shadow;
            output.Emission += (1-shadow)*canopy*float3(.037,.044,.001)*sunlight;

            output.Albedo *= 1-.29*haze;
            output.Emission += lerp(float3(.054,.042,.102),float3(.25,.102,.072),sunlight)*haze;
            output.Emission+=filament*lerp(float3(.24,.047,.006),float3(.57,.202,.026),uv.y);
            half3 skyLight=FieldLight(input.worldPos,_FarmRain);
            output.Albedo=lerp(output.Albedo*skyLight,dryPigment,smoothstep(121,729,distance2));
            output.Emission*=skyLight;
            // Tint the crown and leaf edges, keeping veins and strain colour visible.
            half crownLight=smoothstep(.16,.95,input.plantHeight);
            half accent=.027+.056*crownLight+.038*step(1.5,_PlantPart);
            if(_PlantPart==2)
            {
                // Low sun picks out the exposed side of each bract.
                half side=smoothstep(.19,.49,abs(frac(input.uv_MainTex.x)-.5));
                half light=side*crownLight*(1-_FarmRain)*(1-_FarmNight);
                output.Emission+=half3(.29,.105,.008)*light*sunlight;
                accent+=.21*side*crownLight;
            }
            // Compensate for the main target's fine leaf edges shrinking to pixels.
            accent+=.185*step(.9,input.targeted)*smoothstep(2.4,5.4,dist)*crownLight;
            output.Emission+=input.targeted*half3(1,.83,.18)*accent;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack Off
}
