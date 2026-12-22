Shader "SmokeYourHeartOut/LiveCoal"
{
    Properties { [HDR] _EmissionColor ("Temperature", Color) = (1,.2,.02,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _EmissionColor;
            struct Varyings { float4 pos:SV_POSITION; float3 local:TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.local=v.vertex.xyz;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 cell=floor(i.local*12);
                float fleck=frac(52.982*frac(dot(cell,float3(.06711,.00583,.166))));
                half flicker=.87+.13*sin(_Time.y*21+cell.z+cell.x*2);
                half heat=smoothstep(.17,.76,fleck+.32*i.local.y);
                half3 ash=lerp(half3(.096,.035,.041),half3(.46,.36,.31),fleck);
                return half4(ash*(1-heat)+_EmissionColor.rgb*(.14+heat*flicker),1);
            }
            ENDCG
        }
    }
}
