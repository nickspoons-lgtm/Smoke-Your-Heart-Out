Shader "Farm/PressLiner"
{
    Properties
    {
        _MainTex ("Paper", 2D) = "white" {}
        _Crush ("Compression", Range(0,1)) = 0
        _Spread ("Amber", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        half _Crush, _Spread;
        struct Input { float2 uv_MainTex; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 p=i.uv_MainTex*2-1;
            half3 fibre=tex2D(_MainTex,i.uv_MainTex).rgb;
            half3 paper=half3(.88,.775,.575)*(.24+.73*fibre);
            float edge=max(abs(p.x),abs(p.y));
            float crease=1-smoothstep(.001,.024,abs(edge-.88));
            float2 q=p*float2(1.15,1);
            float dist=length(q)+.042*sin(19*p.x+sin(7*p.y))+.032*sin(23*p.y);
            float mark=1-smoothstep(.69,.96,dist);
            float shade=1-smoothstep(.32,.73,dist-.12*_Crush);
            paper=lerp(paper,half3(.57,.232,.042),mark*_Spread*.83);
            o.Albedo=paper*(1-.28*crease)*(1-.56*shade);
            o.Occlusion=1-.59*shade;
            o.Emission=.05*paper;
            o.Smoothness=.09+.28*mark*_Spread;
            o.Alpha=1;
        }
        ENDCG
    }
}
