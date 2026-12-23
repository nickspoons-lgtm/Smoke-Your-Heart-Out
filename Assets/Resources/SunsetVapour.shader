Shader "SmokeYourHeartOut/SunsetVapour"
{
    Properties
    {
        _Shape ("Puff, vortex or thread", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half _Shape, _FarmNight, _FarmRain;
            struct Varyings {float4 pos:SV_POSITION; float3 uv:TEXCOORD0; half4 tint:COLOR;};
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xyz;
                o.tint=v.color;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(float3(p.xyx)*float3(.1031,.11369,.13787));
                v+=dot(v,v.yzx+19.19);
                return frac((v.x+v.y)*v.z);
            }
            half noise2(float2 p)
            {
                float2 k=floor(p),a=frac(p);
                a=a*a*(3-2*a);
                return lerp(lerp(hash(k),hash(k+float2(1,0)),a.x),
                            lerp(hash(k+float2(0,1)),hash(k+1),a.x),a.y);
            }
            half4 frag(Varyings i):SV_Target
            {
                float time=_Time.y;
                float2 p=i.uv.xy*2-1;
                half alpha, light;
                if (_Shape>1.5)
                {
                    // The renderer maps the full length of the wisp along U.
                    float t=i.uv.x;
                    float phase=14*t-time*4.6;
                    float lift=smoothstep(.04,.62,t);
                    float fray=noise2(float2(t*11-time*3,p.y*3.5));
                    float drift=lift*(sin(phase)*.365+.27*(fray-.5))+.11*sin(phase*.59);
                    float strand=p.y-drift;
                    float spread=.31+.17*fray+.08*lift;
                    float echo=strand+.42*lift*cos(phase*.76+t*3);
                    half narrow=1-smoothstep(.002,.17,abs(echo));
                    half body=1-smoothstep(.005,spread,abs(strand));
                    half veil=1-smoothstep(.14,.94,abs(p.y));
                    alpha=(body*(.74-.29*lift)+narrow*.49*lift+.21*veil)*(.62+.58*fray);
                    alpha*=1-smoothstep(.74,1,abs(p.y));
                    light=.68+.29*fray+.22*narrow*lift;
                }
                else
                {
                    float age=saturate(i.uv.z);
                    float radius=length(p);
                    float2 across=float2(-p.y,p.x);
                    float2 rolled=p+across*(.75-radius)*(_Shape>.5?.85:1.55+age*1.6);
                    float cloud=noise2(rolled*3.9+float2(time*.29,-time*.56));
                    float fine=noise2(rolled*10.7+cloud+time*.41);
                    float billow=cloud*.71+fine*.29;
                    float r=radius+(_Shape>.5?.112+age*.25:.53)*(billow-.5);
                    if(_Shape>.5)
                    {
                        float band=r-.59;
                        float split=sin(rolled.x*5+rolled.y*6+time*.72)*.064;
                        float core=1-smoothstep(.004,.104+age*.085,abs(band));
                        float curl=1-smoothstep(.002,.057,abs(band-split-.068));
                        float haze=1-smoothstep(.033,.256,abs(band));
                        float breakup=smoothstep(.04,.79,age);
                        alpha=(core*.71+curl*.46+haze*.23)*(.43+.84*billow);
                        alpha*=lerp(1,smoothstep(.23,.65,billow),breakup);
                        light=.58+.52*billow+.19*curl;
                    }
                    else
                    {
                        float rim=1-smoothstep(.005,.12,abs(r-.47));
                        alpha=(1-smoothstep(.03,.85,r))*(.17+.94*billow)+rim*.14*fine;
                        light=.59+.54*billow+.12*p.y+.13*rim;
                    }
                    alpha*=1-smoothstep(.79,1,radius);
                }
                half3 sky=lerp(half3(1,.976,.94),half3(.57,.73,1),_FarmNight);
                half3 tint=i.tint.rgb*sky*light;
                tint+=half3(.085,.038,.008)*light*(1-_FarmNight)*(1-_FarmRain*.66);
                return half4(tint,saturate(i.tint.a*alpha));
            }
            ENDCG
        }
    }
}
