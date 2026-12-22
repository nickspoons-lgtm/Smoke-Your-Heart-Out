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
            half _Shape;
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR;};
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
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
                float2 p=i.uv*2-1;
                half alpha, light;
                if (_Shape>1.5)
                {
                    // The renderer maps the full length of the wisp along U.
                    float t=i.uv.x;
                    float drift=sin(t*14-time*4)*.24*t;
                    float thread=abs(p.y-drift);
                    float fray=noise2(float2(t*9-time*2.4,p.y*3));
                    alpha=(1-smoothstep(.01,.79,thread))*(.56+.44*fray);
                    alpha+=.38*t*(1-smoothstep(0,.27,abs(p.y+.39+drift)));
                    light=.76+.24*fray;
                }
                else
                {
                    float radius=length(p);
                    float2 rolled=p+float2(-p.y,p.x)*(.77-radius)*1.5;
                    float cloud=noise2(rolled*3.6+float2(time*.36,-time*.73));
                    float fine=noise2(rolled*8.7+cloud+time*.41);
                    float billow=cloud*.69+fine*.31;
                    float r=radius+(_Shape>.5?.22:.48)*(billow-.5);
                    if(_Shape>.5)
                    {
                        float band=abs(r-.616);
                        alpha=(1-smoothstep(.016,.16,band))*(.53+.63*billow);
                        alpha+=.13*(1-smoothstep(.08,.3,band));
                    }
                    else
                    {
                        alpha=(1-smoothstep(.04,.86,r))*(.29+billow*.7);
                    }
                    alpha*=1-smoothstep(.82,1,radius);
                    light=.76+.32*billow+.16*p.y;
                }
                return half4(i.tint.rgb*light+half3(.05,.016,0)*light,i.tint.a*alpha);
            }
            ENDCG
        }
    }
}
