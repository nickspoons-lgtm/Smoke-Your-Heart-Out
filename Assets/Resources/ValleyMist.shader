Shader "Farm/Valley mist"
{
    SubShader
    {
        Tags {"Queue"="Transparent-20" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _FarmNight,_FarmRain;
            struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ray=v.vertex.xyz/186;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.103,.0973));
                v+=dot(v,v.yzx+31.32);
                return frac((v.x+v.y)*v.z);
            }
            float bank(float2 uv)
            {
                float2 p=floor(uv),f=frac(uv);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(p),hash(p+float2(1,0)),f.x),
                    lerp(hash(p+float2(0,1)),hash(p+1),f.x),f.y);
            }
            half4 frag(V i):SV_Target
            {
                float2 axis=normalize(i.ray.xz);
                float h=i.ray.y+(_WorldSpaceCameraPos.y-1.65)/860;
                float2 q=axis*13+_WorldSpaceCameraPos.xz*.02+float2(-.03,-.009)*_Time.y;
                float fog=bank(q)+.37*bank(q*3.17+float2(0,34*h));
                float lift=.017+.031*fog;
                float veil=exp2(-1.73*pow(abs(h-.004)/lift,2));
                float light=saturate(dot(axis,float2(.225,.974)));
                float sun=pow(light,7)*(1-_FarmNight)*(1-_FarmRain);
                float az=dot(axis,float2(.974,-.225));
                float below=.213-.49*_FarmNight-h;
                float angle=atan2(az,max(.02,below));
                float shafts=bank(float2(angle*5.4,_Time.y*.027))+bank(float2(angle*13,9+_Time.y*.016))*.43;
                float ray=smoothstep(.5,1.36,shafts)*smoothstep(-.105,.052,h)*smoothstep(.008,.074,below)*sun*(1-smoothstep(0,.39,_FarmNight));
                half3 tint=lerp(half3(.51,.422,.55),half3(.985,.596,.285),sun);
                tint=lerp(tint,half3(.42,.46,.56),_FarmRain);
                tint=lerp(tint,half3(.097,.164,.32),_FarmNight);
                float opacity=veil*(.29+.39*fog+.13*_FarmRain)+.19*ray;
                return half4(tint+ray*half3(.13,.07,.025),saturate(opacity));
            }
            ENDCG
        }
    }
}
