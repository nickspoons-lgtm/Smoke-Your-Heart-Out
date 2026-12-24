#ifndef SYHO_CANOPY
#define SYHO_CANOPY
float4 _StrainPatch, _StrainRows;
float _StrainSeason;
half FarmStrain(float2 root)
{
    if(_StrainSeason<.5)return 0;
    float2 cell=floor(root/_StrainPatch.xy+float2(_StrainPatch.z,-_StrainPatch.w/_StrainPatch.y)+.5);
    float2 patchCell=floor(cell/_StrainRows.w);
    float groupId=fmod(dot(patchCell,float2(7,13))+patchCell.x*patchCell.y*3,17.0);
    float row=(patchCell.y-round(groupId)*(_StrainSeason>=4?1:2))*_StrainRows.w;
    float3 unlocked=step(_StrainRows.xyz,row.xxx);
    return min(_StrainSeason,unlocked.x+unlocked.y+unlocked.z);
}
half3 StrainTint(half3 baseColor,half strain,half blend)
{
    if(strain<.5)return baseColor;
    half3 pigment=strain<1.5?half3(1,.285,.028):strain<2.5?half3(.94,.046,.135):half3(.57,.085,.96);
    half value=dot(baseColor,half3(.32,1.18,.32));
    return lerp(baseColor,pigment*(value*1.18+.035),blend);
}
// Broad cloud shadows drift across the rows. Project along the low sun ray
// so the light on a flower continues onto the earth behind its stem.
float _FarmNight;
float _RowGust;
// Slow wind fronts carry a soft band of reflected light across the same plants
// whose tips are bending. Keep this independent of the player's camera.
float RowWind(float2 root)
{
    float front=dot(root,float2(.31,.16))-_Time.y*1.64;
    return _RowGust*smoothstep(.23,.96,sin(front+.68*sin(.18*root.y+_Time.y*.39)));
}
half3 FieldLight(float3 world, half rain)
{
    float2 q=world.xz-world.y*float2(1.058,4.584)+float2(.72,.15)*_Time.y;
    float2 p=float2(q.x*.125-q.y*.032,q.y*.082+q.x*.023);
    float bank=sin(p.x+.71*sin(p.y))+.77*sin(p.y*1.35+.57*p.x+1.1);
    bank+=.51*sin(p.y*2.97-.85*p.x+.69*sin(p.x*2.13));
    float sunPatch=smoothstep(-1.18,.91,bank);
    half3 tint=lerp(half3(.68,.80,.97),half3(1.14,1.08,.99),sunPatch);
    // Let the distant shadows merge into the valley haze.
    float2 delta=world.xz-_WorldSpaceCameraPos.xz;
    half haze=smoothstep(2304,25600,dot(delta,delta));
    return lerp(tint,half3(1,1,1),max(rain*.83,haze*.91))*lerp(half3(1,1,1),half3(.38,.62,.97),_FarmNight);
}
// Both representations use the same response once a whole leaflet fits inside
// a pixel. The cached views store unlit pigment, independent of the loading hour.
half RowExposure(float2 root)
{
    // A stable amount of shade for each root. Keep this phase small on the outer plots.
    float3 p=frac(round(root.xyx*10)*float3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    return .91+.18*frac((p.x+p.y)*p.z);
}
// Shared by the standing meshes and their cached views. The stem stays
// planted while the top bends lower under gusts and the weight of the crown.
float CrownDrop(float exposure,float wind)
{
    float weight=saturate((exposure-.91)*5.56);
    return .121*weight*weight+.067*wind;
}

half3 RowLight(half3 pigment,float3 world,half rain,half exposure)
{
    float3 ray=world-_WorldSpaceCameraPos;
    float range2=max(.01,dot(ray,ray));
    float alignment=saturate(dot(ray*rsqrt(range2),float3(.22,.208,.953)));
    float sun=alignment*alignment;
    sun=sun*sun*sun;
    float veil=smoothstep(1225,62500,range2);
    half3 dusk=lerp(half3(.093,.049,.127),half3(.166,.079,.119),sun);
    half3 moon=half3(.107,.098,.171);
    half3 fill=lerp(dusk,moon,_FarmNight);
    half3 tint=lerp(half3(1,1,1),half3(.91,.82,1.05),_FarmNight);
    half3 sky=FieldLight(world,rain);
    // Low peach light catches the upper bracts while leaf undersides pick
    // up scattered blue sky. Preserve the distinction at grazing angles.
    half lit=smoothstep(.16,.36,max(pigment.g,max(pigment.r,pigment.b)));
    half3 bounce=lerp(half3(.71,.78,.97),half3(1.07,1.09,.96),lit);
    half3 color=pigment*tint*sky*exposure*bounce;
    half edge=lit*lit*sun*(1-rain)*(1-_FarmNight);
    color+=half3(.054,.027,.003)*edge;
    // Reflected sky remains visible even under the shadows of passing clouds.
    color+=fill*(.72+.19*lit+.23*sky+.24*veil);
    half air=smoothstep(529,12100,range2);
    half3 distanceTint=lerp(half3(.014,.024,.019),half3(.068,.043,.014),sun);
    color+=distanceTint*air*(1-_FarmNight)*(1-rain);
    // Low-angle scattering builds along the first few dozen metres. At
    // altitude the downward view traverses much less of the ground mist.
    half grazing=1-smoothstep(.001,.048,abs(ray.y)*rsqrt(range2));
    half mist=smoothstep(64,2916,range2)*grazing;
    half3 evening=lerp(half3(.34,.204,.321),half3(.95,.481,.138),sun);
    half3 glow=lerp(lerp(evening,half3(.37,.379,.47),rain),half3(.045,.085,.196),_FarmNight);
    half scatter=mist*(.46+.22*sun+.13*rain);
    return lerp(color*(1-.16*rain),glow,scatter);
}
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
