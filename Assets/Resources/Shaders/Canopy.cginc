#ifndef SYHO_CANOPY
#define SYHO_CANOPY
float4 _CanopyArea;
sampler2D _CanopyHeight;
float2 SunProjection(float3 p)
{
    return .5+(p.xz-p.y*float2(1.058,4.584)-_CanopyArea.xy)*_CanopyArea.z;
}
half CanopyShade(float3 p)
{
    float2 uv=SunProjection(p);
    float2 border=abs(uv-.5);
    float weight=1-smoothstep(.32,.495,max(border.x,border.y));
    if(weight<=0 || _CanopyArea.z==0) return 0;
    float2 t=float2(.83,.39)*_CanopyArea.w*1.6;
    float2 b=float2(-t.y,t.x);
    float4 cover=float4(tex2Dlod(_CanopyHeight,float4(uv+t,0,0)).r,
                        tex2Dlod(_CanopyHeight,float4(uv-t,0,0)).r,
                        tex2Dlod(_CanopyHeight,float4(uv+b,0,0)).r,
                        tex2Dlod(_CanopyHeight,float4(uv-b,0,0)).r);
    return weight*dot(smoothstep(.055,.22,cover*2.2-max(0,p.y)),float4(.25,.25,.25,.25));
}
#endif
