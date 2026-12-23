Shader "SmokeYourHeartOut/FarmGrade"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Saturation ("Saturation", Range(0,2)) = 1.23
        _Contrast ("Contrast", Range(0,2)) = 1.08
        _Vignette ("Vignette", Range(0,1)) = 0.18
        _Grain ("Grain", Range(0,0.1)) = 0.012
        _BloomTex ("Bloom", 2D) = "black" {}
        _BloomThreshold ("Bloom Threshold", Range(0,2)) = 0.8
        _BloomIntensity ("Bloom Intensity", Range(0,1)) = 0.2
        _ShadowTint ("Shadow Tint", Color) = (0.1,0.2,0.3,1)
        _HighlightTint ("Highlight Tint", Color) = (1,0.9,0.7,1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // Pass 0: isolate only the bright sunset, lamps, embers and glass highlights.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBright
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _BloomThreshold;

            fixed4 fragBright(v2f_img input) : SV_Target
            {
                float3 color = tex2D(_MainTex, input.uv).rgb;
                float peak = max(color.r, max(color.g, color.b));
                float contribution = saturate((peak - _BloomThreshold) / max(.001, 1.35 - _BloomThreshold));
                return fixed4(color * contribution, 1);
            }
            ENDCG
        }

        // Pass 1: separable five-tap blur at quarter resolution.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlur
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float2 _BlurDirection;

            fixed4 fragBlur(v2f_img input) : SV_Target
            {
                float3 color = tex2D(_MainTex, input.uv).rgb * .375;
                color += tex2D(_MainTex, input.uv + _BlurDirection * 1.4).rgb * .25;
                color += tex2D(_MainTex, input.uv - _BlurDirection * 1.4).rgb * .25;
                color += tex2D(_MainTex, input.uv + _BlurDirection * 3.1).rgb * .0625;
                color += tex2D(_MainTex, input.uv - _BlurDirection * 3.1).rgb * .0625;
                return fixed4(color, 1);
            }
            ENDCG
        }

        // Pass 2: filmic composite and restrained palette grade.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragComposite
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _BloomTex;
            sampler2D _ScatterTex;
            float4 _MainTex_TexelSize;
            float _Saturation;
            float _Contrast;
            float _Vignette;
            float _Grain;
            float _BloomIntensity;
            fixed4 _ShadowTint;
            fixed4 _HighlightTint;

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float3 FilmicShoulder(float3 color)
            {
                // Compact ACES-style curve: keeps the neon sunset vivid while
                // rolling bright leaves and sky back into visible colour detail.
                color = max(0, color * 1.08);
                return (color * (2.51 * color + 0.03)) / (color * (2.43 * color + 0.59) + 0.14);
            }

            float _PersonalAurora, _FarmNight;
            fixed4 fragComposite(v2f_img input) : SV_Target
            {
                fixed4 sample = tex2D(_MainTex, input.uv);
                float2 texel = _MainTex_TexelSize.xy;
                float3 neighbour = (
                    tex2D(_MainTex, input.uv + float2(texel.x, 0)).rgb +
                    tex2D(_MainTex, input.uv - float2(texel.x, 0)).rgb +
                    tex2D(_MainTex, input.uv + float2(0, texel.y)).rgb +
                    tex2D(_MainTex, input.uv - float2(0, texel.y)).rgb) * .25;
                // Reduce high-contrast foliage shimmer without softening low-contrast textures.
                float edge = abs(dot(sample.rgb-neighbour,float3(.2126,.7152,.0722)));
                // Fine, alternating leaf silhouettes can flicker without meeting
                // the high-contrast edge threshold. Limit the softer pass to foliage.
                float3 localColor=(sample.rgb+neighbour)*.5;
                float foliage=smoothstep(.012,.073,localColor.g-max(localColor.r,localColor.b*.84));
                float weight=max(smoothstep(.055,.26,edge)*.34,foliage*smoothstep(.013,.117,edge)*.58);
                sample.rgb=lerp(sample.rgb,neighbour,weight);
                float3 bloom = tex2D(_BloomTex, input.uv).rgb;
                float3 scatter = tex2D(_ScatterTex, input.uv).rgb;
                float3 color = FilmicShoulder(sample.rgb + bloom * _BloomIntensity + scatter);
                float luminance = dot(color, float3(0.2126, 0.7152, 0.0722));
                float chroma=max(color.r,max(color.g,color.b))-min(color.r,min(color.g,color.b));
                float vibrance=_PersonalAurora*(1-smoothstep(.12,.89,chroma));
                color=lerp(luminance.xxx,color,_Saturation+.42*vibrance);
                color*=1+.075*vibrance;
                color+=float3(.041,.061,.103)*_FarmNight*saturate(1-luminance*3);
                color = (color - 0.5) * _Contrast + 0.5;
                float shadowMask = saturate((0.48 - luminance) * 1.45);
                float highlightMask = saturate((luminance - 0.52) * 1.15);
                color = lerp(color, color * _ShadowTint.rgb * 1.22, shadowMask * 0.12);
                color = lerp(color, color * _HighlightTint.rgb, highlightMask * 0.075);
                float2 centered = input.uv * 2 - 1;
                float vignette = smoothstep(1.28, 0.3, dot(centered, centered));
                color *= lerp(1 - _Vignette, 1, vignette);
                color += (hash(input.uv * _ScreenParams.xy + _Time.y) - 0.5) * _Grain;
                return fixed4(saturate(color), sample.a);
            }
            ENDCG
        }
        // Integrate warm highlights towards the sun. Dark silhouettes break up the rays.
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragScatter
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _SunViewport;

            half4 fragScatter(v2f_img i) : SV_Target
            {
                float2 offset = _SunViewport.xy - i.uv;
                float radius = length(offset * float2(_SunViewport.z, 1));
                half falloff = _SunViewport.w * exp2(-6.4*radius);
                float jitter = frac(52.982 * frac(dot(i.pos.xy, float2(.06711056,.00583715))));
                half illumination = 0;
                [unroll] for (int tap=0; tap<16; tap++)
                {
                    float f = (tap + jitter) * (.94/16);
                    float2 uv = i.uv + offset*f;
                    half3 highlight = tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
                    illumination += saturate(min(highlight.r,highlight.g*1.7)*2.2);
                }
                return half4(half3(1,.45,.125)*(illumination/16)*falloff*.54,1);
            }
            ENDCG
        }
    }
}
