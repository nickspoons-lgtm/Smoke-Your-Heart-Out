Shader "SmokeYourHeartOut/PatrolGlass"
{
    Properties
    {
        _Valley ("Valley",2D)="black"{}
        _Billows ("Sunset",2D)="black"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _Valley, _Billows;
            struct Output {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1;};
            Output vert(appdata_base v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float3 n=normalize(i.normal);
                float3 ray=reflect(-v,n);
                float a=atan2(ray.x,ray.z)*.159155+.5;
                float h=asin(clamp(ray.y,-1,1));
                float2 uv=float2(a,.102+h*2.546);
                float4 ridge=tex2D(_Valley,float2(a,saturate(uv.y)));
                float cloud=tex2D(_Billows,float2(a+_Time.y*.00048,saturate(h*.637))).a;
                float3 tint=lerp(float3(.31,.21,.24),float3(.039,.113,.192),smoothstep(.02,.74,h));
                tint=lerp(tint,float3(.235,.133,.163),cloud*.72);
                tint=lerp(tint,ridge.rgb*.24,ridge.a*(1-smoothstep(.86,1,uv.y)));
                float edge=1-saturate(dot(n,v));
                return half4(lerp(float3(.011,.037,.064),tint,.34+.62*edge*edge),1);
            }
            ENDCG
        }
    }
}
