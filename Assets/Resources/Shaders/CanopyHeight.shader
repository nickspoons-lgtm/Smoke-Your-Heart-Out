Shader "SmokeYourHeartOut/CanopyHeight"
{
    Properties { _Stamp ("Projected plant", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend One One
            BlendOp Max
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Canopy.cginc"

            struct projected {float4 position:SV_POSITION; float height:TEXCOORD0;};
            projected vert(float4 vertex:POSITION)
            {
                float3 world=vertex.xyz+float3(0,.11,0);
                float2 projectedXZ=world.xz-world.y*float2(1.058,4.584);
                projectedXZ.x-=projectedXZ.y*(1.058/4.584);
                float2 clip=(projectedXZ+float2(1.25,10))/float2(2.5,11.25)*2-1;
                #if UNITY_UV_STARTS_AT_TOP
                clip.y=-clip.y;
                #endif
                projected o;
                o.position=float4(clip,.5,1);
                o.height=world.y/2.2;
                return o;
            }
            float4 frag(projected input):SV_Target {return saturate(input.height);}
            ENDCG
        }
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend One One
            BlendOp Max
            CGPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Canopy.cginc"
            StructuredBuffer<float4> _Roots;
            sampler2D _Stamp;
            struct imprint {float4 position:SV_POSITION; float2 uv:TEXCOORD0;};
            imprint vert(uint v:SV_VertexID,uint id:SV_InstanceID)
            {
                imprint o;
                o.uv=float2(v==1 || v==2 || v==4, v==2 || v==4 || v==5);
                float2 offset=o.uv*float2(2.5,11.25)-float2(1.25,10);
                offset.x+=offset.y*(1.058/4.584);
                float2 clip=(_Roots[id].xz+offset-_CanopyArea.xy)*_CanopyArea.z*2;
                #if UNITY_UV_STARTS_AT_TOP
                clip.y=-clip.y;
                #endif
                o.position=float4(clip,.5,1);
                return o;
            }
            float4 frag(imprint i):SV_Target {return tex2D(_Stamp,i.uv).rrrr;}
            ENDCG
        }
    }
}
