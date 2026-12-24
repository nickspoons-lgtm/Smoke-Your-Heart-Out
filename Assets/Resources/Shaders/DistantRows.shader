Shader "SmokeYourHeartOut/DistantRows"
{
    Properties { _MainTex ("Plant views", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Canopy.cginc"
            StructuredBuffer<uint> _Living;
            StructuredBuffer<float4> _Tiles;
            float4 _Grid, _Layout;
            sampler2D _MainTex;
            half _FarmRain;
            struct Output
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float4 detail:TEXCOORD1;
                float2 other:TEXCOORD3;
                float3 world:TEXCOORD4;
                half strain:TEXCOORD5;
                UNITY_FOG_COORDS(2)
            };
            Output vert(uint vertex:SV_VertexID,uint tile:SV_InstanceID)
            {
                Output o;
                UNITY_INITIALIZE_OUTPUT(Output,o);
                float4 baseCell=_Tiles[tile];
                uint cell=vertex/6;
                uint2 offset=uint2(cell%(uint)_Layout.y,cell/(uint)_Layout.y);
                uint index=(uint)baseCell.z*(uint)_Layout.y+offset.x+offset.y*(uint)_Layout.x;
                float2 root=baseCell.xy+float2(offset)*_Grid.xy;
                float2 ray=root-_WorldSpaceCameraPos.xz;
                float range2=dot(ray,ray);
                // Match MillionPlantFieldRenderer.MeshReach, including unsigned overflow.
                uint phase=index*2654435761u;
                phase=(phase^(phase>>16))*2246822519u;
                float reach=_Grid.w-(phase>>24)*(_Layout.z/255.0);
                if ((_Living[index>>5] & (1u<<(index&31u)))==0 || range2<=reach*reach)
                {
                    o.pos=float4(0,0,-2,1);
                    return o;
                }
                uint k=vertex%6;
                float2 uv=float2(k==1||k==2||k==4,k==2||k==4||k==5);
                float distanceXZ=sqrt(range2);
                float2 direction=ray/distanceXZ;
                float3 right=float3(direction.y,0,-direction.x);
                float exposure=RowExposure(root),wind=RowWind(root);
                float drop=CrownDrop(exposure,wind);
                float3 center=float3(root.x,baseCell.w+.86-.5*drop,root.y);
                float3 up=normalize(cross(normalize(center-_WorldSpaceCameraPos.xyz),right));
                float3 world=center+((uv.x-.5)*right+(uv.y-.5)*up)*_Layout.w;
                world.y-=(world.y-center.y)*(drop/1.72);
                float az=atan2(direction.x,direction.y);
                float sector=az*(4/UNITY_PI)+8;
                uint frame=(uint)floor(sector) & 7u;
                uint next=(frame+1u) & 7u;
                float elevation=smoothstep(.08,.44,(_WorldSpaceCameraPos.y-center.y)/distanceXZ);
                o.uv=(float2(frame & 3u,frame >> 2)+uv)*.25;
                o.other=(float2(next & 3u,next >> 2)+uv)*.25;
                o.detail=float4(distanceXZ,exposure+.14*wind,frac(sector),elevation);
                o.world=world;
                o.strain=FarmStrain(root);
                o.pos=UnityWorldToClipPos(world);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                // Retain fine leaves around the transition. Widen the footprint again
                // before individual blades become smaller than a screen pixel.
                float footprint=lerp(.68,1.04,smoothstep(51,117,i.detail.x));
                float2 dx=ddx(i.uv)*footprint,dy=ddy(i.uv)*footprint;
                half4 sampleColor=lerp(tex2Dgrad(_MainTex,i.uv,dx,dy),tex2Dgrad(_MainTex,i.other,dx,dy),i.detail.z);
                UNITY_BRANCH if(i.detail.w>0)
                {
                    float2 rise=float2(0,.5);
                    half4 high=lerp(tex2Dgrad(_MainTex,i.uv+rise,dx,dy),tex2Dgrad(_MainTex,i.other+rise,dx,dy),i.detail.z);
                    sampleColor=lerp(sampleColor,high,i.detail.w);
                }
                // Filtered coverage is premultiplied against the transparent clear colour.
                clip(sampleColor.a-lerp(.338,.116,smoothstep(35,158,i.detail.x)));
                half3 rgb=sampleColor.rgb/max(sampleColor.a,.015);
                rgb=StrainTint(rgb,i.strain,.43);
                rgb=RowLight(rgb,i.world,_FarmRain,i.detail.y);
                half4 result=half4(rgb,1);
                UNITY_APPLY_FOG(i.fogCoord,result);
                return result;
            }
            ENDCG
        }
    }
}
