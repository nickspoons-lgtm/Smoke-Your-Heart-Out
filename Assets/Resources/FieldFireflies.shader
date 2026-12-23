Shader "SmokeYourHeartOut/FieldFireflies"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _FarmNight, _FarmRain;
            struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 light:TEXCOORD1;};
            V vert(appdata_base v)
            {
                V o;
                // Wrap a repeating field of points outside its fade radius, so the
                // player can drive through the rows without dragging lights along.
                float2 cell=v.vertex.xz;
                float2 center=_WorldSpaceCameraPos.xz;
                float2 field=cell+64*floor((center-cell)/64+.5);
                float seed=v.vertex.y;
                float phase=seed*43.1;
                float t=_Time.y*(.54+seed*.37)+phase;
                field+=float2(.84*sin(t)+.36*cos(1.94*t),.83*cos(.71*t)+.24*sin(2.1*t));
                float3 position=float3(field.x,1.49+.78*seed+.34*sin(1.4*t)+.13*cos(2.26*t),field.y);
                float3 local=mul(UNITY_MATRIX_V,float4(position,1)).xyz;
                float distance=length(position-_WorldSpaceCameraPos);
                float fade=smoothstep(1.55,4.5,distance)*(1-smoothstep(18,29,distance));
                fade*=smoothstep(.1,3.8,field.y)*smoothstep(.18,.81,_FarmNight)*(1-.93*_FarmRain);
                float pulse=.5+.5*sin(_Time.y*(1.42+seed*1.35)+phase);
                float visible=fade*(.025+.975*pulse*pulse*pulse);
                o.uv=v.texcoord.xy;
                local.xy+=o.uv*clamp(distance*.017,.089,.32);
                o.pos=mul(UNITY_MATRIX_P,float4(local,1));
                o.light=float2(visible,seed);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half d=dot(i.uv,i.uv);
                half3 glow=lerp(half3(1,.44,.074),half3(.58,1,.16),i.light.y);
                half3 halo=glow*(.26*exp2(-8*d)+.63*exp2(-74*d));
                return half4((halo+half3(1,.95,.47)*exp2(-340*d))*i.light.x,0);
            }
            ENDCG
        }
    }
}
