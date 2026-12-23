Shader "Farm/Roller finish"
{
    Properties
    {
        _MainTex ("Cotton paper",2D)="white"{}
        _Wood ("Cedar",2D)="white"{}
        _Brass ("Turned metal",2D)="white"{}
        _Enamel ("Baked enamel",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        sampler2D _MainTex,_Wood,_Brass,_Enamel;
        float _Advance;
        struct Input { float2 uv_MainTex; float4 color:COLOR; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            half a=i.color.a;
            float2 uv=i.uv_MainTex;
            half3 paper=tex2D(_MainTex,uv).rgb;
            half3 wood=tex2D(_Wood,uv).rgb;
            half metal=tex2D(_Brass,uv).g;
            half enamel=tex2D(_Enamel,uv).r;
            half wear=saturate(.62+metal*.92);
            o.Albedo=i.color.rgb;
            o.Smoothness=.16;
            if(a<.1)o.Albedo*=paper;
            else if(a<.25)
            {
                float2 web=float2(uv.x,frac(uv.y-_Advance));
                half3 cotton=tex2D(_MainTex,web).rgb;
                half margin=abs(uv.x-.5);
                half border=1-smoothstep(.003,.005,abs(margin-.45));
                half cut=(1-smoothstep(.002,.006,abs(web.y-.5)))*step(.45,frac(web.x*44));
                half mark=step(.417,margin)*step(margin,.44)*step(.81,frac(web.y*16));
                o.Albedo*=cotton*lerp(half3(1,1,1),half3(.58,.35,.12),max(border*.69,max(cut,mark)));
            }
            else if(a<.55)o.Albedo*=wood;
            else if(a>.96)
            {
                o.Albedo*=.71+.37*enamel;
                o.Smoothness=.25+.24*enamel;
                o.Metallic=.18;
            }
            else if(a>.75)
            {
                o.Albedo*=wear;
                o.Smoothness=.32+.34*metal;
                o.Metallic=.48;
                o.Emission=o.Albedo*.033;
            }
        }
        ENDCG
    }
    Fallback "Diffuse"
}
