Shader "SmokeYourHeartOut/Curved optic"
{
 Properties { _RainMirror("Farm reflection",2D)="black"{} }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _RainMirror;
 float4x4 _MirrorView;
 struct fragData {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;};
 fragData vert(appdata_base v){
    fragData o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.n=UnityObjectToWorldNormal(v.normal);
    o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
 }
 half4 frag(fragData i):SV_Target{
    float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.p);
    float3 r=reflect(-v,n);
    float3 ray=mul((float3x3)_MirrorView,r);
    float2 coord=.5+.43*ray.xy/max(.37,-ray.z);
    float fade=(1-smoothstep(.37,.5,max(abs(coord.x-.5),abs(coord.y-.5))))*step(0,-ray.z);
    half3 env=lerp(half3(.032,.075,.11),half3(.67,.87,1),saturate(r.y*.88+.23));
    half3 reflection=lerp(env,tex2D(_RainMirror,coord).rgb,fade);
    float facing=saturate(dot(n,v));
    float glint=.26+.42*(1-facing);
    float shine=pow(saturate(dot(r,normalize(float3(-.4,.65,.58)))),64);
    return half4(reflection*1.26+shine,glint+.16*shine);
 }
 ENDCG
 }
 }
}
