Shader "SmokeYourHeartOut/RainStreak"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #pragma target 3.0
            float4 _Roofs[7];
            float _RoofY[7];
            float4 _DistantFlash;
            float _FarmNight;
            struct Drop {float4 vertex:POSITION;half4 color:COLOR;float3 center:TEXCOORD0;};
            struct Output {float4 pos:SV_POSITION;float2 q:TEXCOORD0;half4 tint:COLOR;float3 world:TEXCOORD1;float age:TEXCOORD2;};
            Output vert(Drop v)
            {
                Output o;
                float3 c=v.center;
                float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
                float3 corner=mul(unity_ObjectToWorld,v.vertex).xyz-c;
                o.q=sign(float2(dot(right,corner),dot(up,corner)));
                o.tint=v.color;
                o.tint.rgb*=lerp(half3(1,1,1),half3(.64,.78,.96),_FarmNight);
                o.tint.rgb+=_DistantFlash.z*half3(.55,.64,.7);
                float size=saturate((v.color.a-.28)*4.17);
                float3 velocity=float3(2.1,-13,.52);
                float3 hit=c+velocity*(c.y/13);
                o.age=-c.y/(13*.17);
                if(c.y>0)
                {
                    float3 axis=velocity*.011;
                    float3 width=cross(axis,UNITY_MATRIX_V[2].xyz);
                    width*=rsqrt(max(1e-7,dot(width,width)));
                    o.world=c+o.q.x*width*(.005+.006*size)+o.q.y*axis*(.8+.4*size);
                }
                else
                {
                    // Rewind the drop along its flight path. Its splash stays fixed
                    // on the apron as the underlying particle travels underground.
                    float radius=.048+.054*size;
                    o.world=hit+right*o.q.x*radius+up*o.q.y*radius*.62;
                    o.world.y+=radius*.59;
                    o.tint.a*=1-smoothstep(.22,1,o.age);
                    o.tint.a*=1-smoothstep(4,10,distance(hit,_WorldSpaceCameraPos));
                    if(abs(hit.x)>80 || abs(hit.z+19.25)>18.25 || size<.14)o.tint.a=0;
                }
                o.pos=UnityWorldToClipPos(o.world);
                o.tint.a*=smoothstep(.6,2.1,o.pos.w)*(1-smoothstep(9,14,o.pos.w));
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                [unroll] for(int k=0;k<7;k++)
                {
                    float4 roof=_Roofs[k];
                    if(i.world.y<_RoofY[k] && all(abs(i.world.xz-roof.xy)<roof.zw))discard;
                }
                half2 q=i.q;
                half streak=saturate(1-dot(q,q));
                if(i.age>=0)
                {
                    // A low crown breaks into a pair of beads on ballistic arcs.
                    half t=saturate(i.age);
                    half arc=4*t*(1-t);
                    half2 bead=half2(abs(q.x)-(.08+.74*t),q.y+.8-arc*(q.x>0?1.5:.91));
                    bead.x*=1.6;
                    half spray=1-smoothstep(.045,.21,length(bead));
                    half2 crown=half2(q.x,q.y+.8);
                    half rim=abs(length(crown*half2(.94,2.4))-.1-.84*t);
                    streak=max(spray,(1-smoothstep(.02,.13,rim))*(1-t));
                }
                return half4(i.tint.rgb,i.tint.a*streak);
            }
            ENDCG
        }
    }
}
