Shader "SmokeYourHeartOut/Maple Drift"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Output { float4 pos:SV_POSITION; half3 tint:COLOR; };
            Output vert(appdata_full v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 trunk=unity_ObjectToWorld._m03_m13_m23;
                float id=v.texcoord.x+frac(dot(trunk.xz,float2(.171,.391)))*31;
                float seed=frac(id*.618034);
                float cycle=frac(_Time.y*(.092+.047*seed)+id*.381966);
                float fall=saturate(cycle*1.24);
                float phase=seed*6.28318+fall*13;
                float3 center=float3(2.32*sin(id*2.4),4.9+seed,2.32*cos(id*2.4));
                center.x+=1.48*fall+.52*sin(phase);
                center.z+=.58*cos(phase*.83);
                center.y=lerp(center.y,.235,fall)+.13*sin(phase*2)*(1-fall);
                float radius=(.052+.055*seed)*smoothstep(0,.12,cycle)*(1-smoothstep(.84,1,cycle));
                float pitch=lerp(.85*sin(phase*1.53),1.57,smoothstep(.87,1,fall));
                float yaw=phase*.75;
                float3 side=float3(cos(yaw),0,-sin(yaw));
                float3 axis=float3(sin(yaw)*sin(pitch),cos(pitch),cos(yaw)*sin(pitch));
                float3 p=center+radius*(v.vertex.x*side+v.vertex.y*axis+v.vertex.z*cross(side,axis));
                Output o;
                o.pos=UnityObjectToClipPos(float4(p,1));
                o.tint=v.color.rgb*(.83+.21*cos(phase*2.16));
                return o;
            }
            half4 frag(Output i):SV_Target { return half4(i.tint,1); }
            ENDCG
        }
    }
}
