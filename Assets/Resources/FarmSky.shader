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

            fixed4 frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = direction.y;
                // A skybox has no ForwardBase light. Match the farm's fixed sun rotation.
                float3 sun = normalize(float3(.22,.208,.953));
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
                float side = sin(.227-azimuth);
                float key = saturate(.32 + .86*side*n.x + .38*n.y + puff.b*.66);
                float3 plum = lerp(float3(.65,.293,.364),float3(.28,.12,.42),smoothstep(.18,.7,height));
                float3 pink = lerp(float3(1.06,.645,.37),float3(.96,.47,.44),smoothstep(.17,.65,height));
                float3 cloud = lerp(plum,pink,key);
                cloud += float3(.45,.37,.18)*(puff.b*.86+glow*.66);
                float coverage = puff.a*smoothstep(.07,.18,height)*(1-smoothstep(.89,.98,height));
                coverage *= smoothstep(.081,.24,discDistance);
                color = lerp(color,cloud,coverage*.92);
                color = lerp(color,float3(.49,.37,.58),_Overcast*.45);
                if (height < .35)
                {
                    float4 valley = tex2Dgrad(_Valley,panorama,dx,dy);
                    float haze = _Overcast * (.3 + .32*saturate(height*5));
                    float3 mountain = lerp(valley.rgb,float3(.54,.41,.61),haze);
                    color = lerp(color,mountain,valley.a*smoothstep(-.06,-.018,height));
                }
                return fixed4(color * _Exposure, 1);
            }
            ENDCG
        }
    }
}
