Shader "SmokeYourHeartOut/FarmSky"
{
    Properties
    {
        _Billows ("Cloud lighting", 2D) = "black" {}
        _Valley ("Valley panorama", 2D) = "black" {}
        _TopColor ("Top", Color) = (0.2,0.5,0.7,1)
        _MidColor ("Mid", Color) = (0.65,0.25,0.75,1)
        _HorizonColor ("Horizon", Color) = (0.7,0.8,0.65,1)
        _GroundColor ("Ground", Color) = (0.2,0.35,0.3,1)
        _CloudColor ("Clouds", Color) = (0.9,0.85,0.72,1)
        _SunColor ("Sun", Color) = (1,0.75,0.3,1)
        _Exposure ("Exposure", Range(0,2)) = 1
        _Overcast ("Overcast", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            sampler2D _Billows;
            sampler2D _Valley;
            half _Overcast;
            float4 _DistantFlash;
            #include "UnityCG.cginc"

            fixed4 _TopColor;
            fixed4 _MidColor;
            fixed4 _HorizonColor;
            fixed4 _GroundColor;
            fixed4 _CloudColor;
            fixed4 _SunColor;
            half _Exposure;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }

            float skyHash(float2 samplePosition)
            {
                return frac(sin(dot(samplePosition, float2(127.1, 311.7))) * 43758.5453);
            }

            float skyNoise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 local = frac(samplePosition);
                local = local * local * (3 - 2 * local);
                return lerp(lerp(skyHash(cell), skyHash(cell + float2(1, 0)), local.x), lerp(skyHash(cell + float2(0, 1)), skyHash(cell + 1), local.x), local.y);
            }

            float cloudNoise(float2 samplePosition)
            {
                float value = 0;
                float amplitude = .55;
                for (int octave = 0; octave < 4; octave++)
                {
                    value += skyNoise(samplePosition) * amplitude;
                    samplePosition = samplePosition * 2.03 + 17.1;
                    amplitude *= .48;
                }
                return value;
            }

            float _FarmSkyClock, _PersonalAurora, _FarmNight;

            // Circular coordinates keep the drifting folds continuous at the panorama seam.
            float3 curtain(float2 radial,float altitude,float t,float baseHeight,float offset)
            {
                float2 u=float2(radial.x*.92+radial.y*.39,radial.y*.92-radial.x*.39);
                float bend=.13*sin(4*u.x+offset+t*.27)+.073*sin(7*u.y-3*u.x-t*.35+offset);
                float fold=skyNoise(u*9+offset+t*.19)-.5;
                float arc=altitude-baseHeight-bend-.09*fold;
                float distanceUp=max(arc,0)/lerp(.49,1.14,_PersonalAurora);
                float2 uv=u*(1-.14*distanceUp)+offset+t*.017;
                float rays=skyNoise(uv*132)*.44+skyNoise(uv*48)*.56;
                float sheet=smoothstep(-.024,.01,arc)*exp(-distanceUp*(8.5-4*rays));
                float hem=exp(-abs(arc)*39);
                float energy=(.28+.83*skyNoise(uv*4.7))*(.5+.85*rays);
                float3 tone=lerp(float3(.056,1,.58),float3(.12,.68,1),smoothstep(.01,.13,arc));
                tone=lerp(tone,float3(.69,.24,1),smoothstep(.09,.28,arc));
                return energy*(sheet*tone+.16*hem*float3(.54,1,.74));
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = direction.y;
                // A skybox has no ForwardBase light. Match the farm's fixed sun rotation.
                float night=_FarmNight;
                float3 sun = normalize(float3(.22,.208-night*.49,.953));
                float facing = saturate(dot(direction,sun));
                float glow = pow(facing,6);
                float discDistance = length(direction-sun);
                float3 apricot = _HorizonColor.rgb * float3(1.06,.81,.86);
                float3 coral = lerp(float3(.94,.315,.197),apricot,.23);
                float3 sky = lerp(apricot,coral,smoothstep(.015,.28,height));
                sky = lerp(sky,_MidColor.rgb * float3(.85,.64,.84),smoothstep(.17,.61,height));
                sky = lerp(sky,_TopColor.rgb,smoothstep(.41,.95,height));
                float3 color = lerp(_GroundColor.rgb,sky,smoothstep(-.22,-.035,height));
                color += glow * float3(.37,.15,.014) + exp(-discDistance*6.5)*float3(.58,.38,.04);
                float disc = 1-smoothstep(.080,.083,discDistance);
                color = lerp(color,_SunColor.rgb * float3(2.4,1.93,1.8),disc);

                // High cirrus drifts independently of the lower bank.
                float2 plane = direction.xz / max(.08,height+.075);
                float2 drift = float2(_Time.y*.005,_Time.y*.001);

                float wisps = cloudNoise(plane*float2(.84,2.6) + drift*.44 + 5);
                float veil = smoothstep(.53,.72,wisps)*smoothstep(.01,.22,height)*smoothstep(.085,.24,discDistance);
                color = lerp(color, _CloudColor.rgb * float3(1,.7,.76),veil*.4);
                // Angular pixels cover a full turn. Explicit gradients keep mip
                // selection continuous at the atan2 seam behind the player.
                float2 bearing = direction.xz;
                float azimuth = atan2(bearing.x,bearing.y);
                float2 panorama = float2(azimuth*.159154943+.5,(52+asin(clamp(height,-1,1))*1303.7973)/512);
                float2 dx = ddx(panorama), dy = ddy(panorama);
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                // Directional light on the moving cloud bank. RG stores the
                // projected normal, B transmission and A cloud coverage.
                float2 cloudUV = panorama*float2(1,.25) + float2(_Time.y*.00048,-52./2048.);
                float4 puff = tex2Dgrad(_Billows,cloudUV,dx*float2(1,.25),dy*float2(1,.25));
                float2 n = puff.rg*2-1;
                float3 moon=normalize(float3(-.27,.47,.87));
                float moonDistance=length(direction-moon);
                float3 nocturne=lerp(float3(.068,.095,.23),float3(.009,.014,.062),smoothstep(.05,.62,height));
                nocturne+=float3(.092,.062,.184)*exp(-abs(height-.17)*8);
                nocturne+=float3(.16,.21,.39)*exp(-moonDistance*10);
                float2 chart=direction.xz/max(.12,1+height)*186;
                float2 starCell=floor(chart);
                float seed=skyHash(starCell);
                float2 loc=.16+.68*float2(skyHash(starCell+1.4),skyHash(starCell+9.1));
                float radius=length(frac(chart)-loc);
                float stars=step(.93,seed)*(1-smoothstep(.012,.074+.104*pow(seed,56),radius));
                nocturne+=stars*smoothstep(.08,.37,height)*float3(.77,.84,1)*(.81+.19*sin(seed*1483+_Time.y*1.7));
                color=lerp(color,nocturne,night);
                float rim=1-smoothstep(.062,.064,moonDistance);
                float shadowDistance=length(direction-normalize(moon+float3(-.016,.013,-.01)));
                float crescent=rim*smoothstep(.061,.063,shadowDistance)*smoothstep(.28,.78,night);
                if(height>.16 && _PersonalAurora>0)
                {
                    float t=(_FarmSkyClock>0?_FarmSkyClock:_Time.y)*.48;
                    float2 radial=direction.xz*rsqrt(max(.0001,dot(direction.xz,direction.xz)));
                    float3 lights=curtain(radial,height,t,.401,1.7)
                        +.74*smoothstep(.18,.86,_PersonalAurora)*curtain(radial,height,t*.83,.565,4.8);
                    float visibility=smoothstep(.16,.39,height)*(1-smoothstep(.78,.996,height))
                        *smoothstep(.12,.48,discDistance)*(1-.78*_Overcast);
                    visibility*=saturate(_PersonalAurora*1.23);
                    color=lerp(color,color*float3(.48,.59,.81),visibility);
                    color+=lights*visibility*(.67+.53*_PersonalAurora);
                }
                float side = sin(.227-azimuth);
                float key = saturate(.32 + .86*side*n.x + .38*n.y + puff.b*.66);
                float3 plum = lerp(float3(.65,.293,.364),float3(.28,.12,.42),smoothstep(.18,.7,height));
                float3 pink = lerp(float3(1.06,.645,.37),float3(.96,.47,.44),smoothstep(.17,.65,height));
                float3 cloud = lerp(plum,pink,key);
                cloud += float3(.45,.37,.18)*(puff.b*.86+glow*.66);
                float coverage = puff.a*smoothstep(.07,.18,height)*(1-smoothstep(.89,.98,height));
                coverage *= smoothstep(.081,.24,discDistance);
                cloud=lerp(cloud,lerp(float3(.019,.023,.084),float3(.092,.115,.232),key),night);
                coverage*=1-night*(1-smoothstep(.06,.20,moonDistance))*.9;
                color=lerp(color,cloud,coverage*lerp(.92,.71,night));
                color+=crescent*float3(2.15,2.25,2.08);
                color = lerp(color,float3(.49,.37,.58),_Overcast*.45*(1-night*.86));
                if (_DistantFlash.z>0)
                {
                    float2 axis=_DistantFlash.xy;
                    float lateral=dot(direction.xz,float2(axis.y,-axis.x));
                    float h=height-.27;
                    float pulse=_DistantFlash.z*smoothstep(.36,.9,dot(direction.xz,axis));
                    // A diffuse flash wraps the whole cloud ceiling. Keep the horizon
                    // and mountains darker to retain their silhouettes.
                    float sky=smoothstep(-.08,.22,height);
                    float scatter=(.14+.2*sky+coverage*(.26+.14*key))*_DistantFlash.z;
                    color=lerp(color,float3(.79,.86,1),saturate(scatter));
                    float halo=exp2(-6*lateral*lateral-10*h*h)*(.48+coverage*.64);
                    float y=height+_DistantFlash.w;
                    float jag=.019*sin(y*56)+.006*sin(y*158)+.003*sin(y*383);
                    float boltDistance=abs(lateral+jag+.17*h);
                    float bolt=exp2(-boltDistance*470)*(1-smoothstep(.24,.36,height))*smoothstep(.01,.06,height);
                    color+=float3(.53,.76,1)*pulse*(halo+bolt*3.25+exp2(-55*boltDistance)*.38*(1-smoothstep(.17,.36,height)));
                }
                if (height < .35)
                {
                    float4 valley = tex2Dgrad(_Valley,panorama,dx,dy);
                    float haze = _Overcast * (.3 + .32*saturate(height*5));
                    float3 mountain = lerp(valley.rgb,float3(.54,.41,.61),haze);
                    mountain=lerp(mountain,mountain*float3(.15,.25,.47)+float3(.009,.017,.041),night);
                    color = lerp(color,mountain,valley.a*smoothstep(-.06,-.018,height));
                }
                // Rain shafts below the drifting cloud bank, in front of the far hills.
                // Sample along the wind so the foot of each shower trails its cloud.
                if(_Overcast>.001 && height<.42 && height>-.03)
                {
                    float drop=.30-height;
                    float2 foot=float2(cloudUV.x-.025*drop*cos(azimuth),.19-.042*drop);
                    float4 source=tex2Dlod(_Billows,float4(foot,0,3));
                    float theta=foot.x*6.2831853;
                    float2 radial=float2(sin(theta),cos(theta));
                    float bank=skyNoise(radial*5.4+1.27);
                    float threads=skyNoise(radial*98+float2(.16,-.12)*_Time.y);
                    float fall=smoothstep(.24,.79,bank+.18*threads)*source.a;
                    fall*=smoothstep(-.03,.09,height)*(1-smoothstep(.16,.42,height));
                    fall*=1-.83*coverage;
                    float3 mist=lerp(float3(.41,.37,.54)+float3(.37,.214,.109)*exp(-5*discDistance),
                        float3(.10,.15,.32),night);
                    mist+=_DistantFlash.z*float3(.39,.46,.59);
                    color=lerp(color,mist,_Overcast*fall*(.52+.29*threads));
                }
                return fixed4(color * _Exposure, 1);
            }
            ENDCG
        }
    }
}
