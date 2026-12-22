Shader "SmokeYourHeartOut/PickupGlass"
{
    Properties
    {
        _Valley ("Valley",2D)="black"{}
        _Billows ("Clouds",2D)="black"{}
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma target 3.0
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            sampler2D _Valley, _Billows;
            float _FarmNight;
            struct Output {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; UNITY_FOG_COORDS(2)};
            Output vert(appdata_base v)
            {
                Output o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 frag(Output i):SV_Target
            {
                float3 v=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float3 n=normalize(i.normal);
                float3 ray=reflect(-v,n);
                float a=atan2(ray.x,ray.z)*.159155+.5;
                float h=asin(clamp(ray.y,-1,1));
                float4 ridge=tex2D(_Valley,float2(a,saturate(.102+h*2.546)));
                float cloud=tex2D(_Billows,float2(a+_Time.y*.00048,saturate(h*.637))).a;
                float3 sky=lerp(float3(.79,.395,.18),float3(.065,.235,.39),smoothstep(.02,.85,h));
                sky=lerp(sky,float3(.67,.28,.195),cloud*.8);
                sky=lerp(sky,ridge.rgb*.45,ridge.a*(1-smoothstep(.31,.35,h)));
                sky=lerp(float3(.029,.092,.103),sky,smoothstep(-.09,.012,h));
                float edge=pow(1-saturate(abs(dot(n,v))),3);
                float3 tint=lerp(float3(.018,.097,.115),sky,.42+.54*edge);
                tint=lerp(tint,tint*float3(.08,.21,.46)+float3(.012,.024,.061),_FarmNight);
                half4 col=half4(tint,.49+.44*edge);
                UNITY_APPLY_FOG(i.fogCoord,col);
                return col;
            }
            ENDCG
        }
    }
}