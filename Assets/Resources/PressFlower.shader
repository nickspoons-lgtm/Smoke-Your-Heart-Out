Shader "Farm/PressFlower"
{
    Properties
    {
        _StrainInk ("Strain",Color)=(0,0,0,0)
        [HideInInspector] _Packing ("Jar fill",Vector)=(0,0,0,0)
        _MainTex ("Flower tissue", 2D) = "white" {}
        _Crush ("Compression", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
            half4 _StrainInk;
        #pragma surface surf Standard fullforwardshadows addshadow vertex:PackFlowers
        #pragma target 3.0
        #include "UnityCG.cginc"
        #include "JarPacking.cginc"
        void PackFlowers(inout appdata_full v){SettleStock(v.vertex,v.texcoord1.xy);}
        sampler2D _MainTex;
        half _Crush;
        struct Input { float2 uv_MainTex; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float2 uv=i.uv_MainTex;
            float layer=floor(uv.y*.5+.15);
            float t=uv.y-2*layer;
            float2 st=float2(.24,.427)+frac(layer*float2(.73,.27))*.12+float2(frac(uv.x),t)*float2(.37,.27);
            half3 sampleColor=tex2D(_MainTex,st).rgb;
            half light=saturate(.31+.59*t+.29*sampleColor.g);
            half3 body=lerp(half3(.017,.086,.034),half3(.137,.54,.095),light*light);
            body=body*(.68+.66*sampleColor.g)+sampleColor*.08;
            if(uv.x>3.5)body=lerp(half3(.019,.157,.049),half3(.31,.51,.034),t);
            else if(uv.x>1.5)body=half3(1,.37,.039);
            if(uv.x<1.5)body=lerp(body,_StrainInk.rgb*(.31+light*.69),_StrainInk.a*.92);
            o.Albedo=lerp(body,body*half3(.51,.31,.2),_Crush);
            o.Emission=body*(.19-.13*_Crush);
            o.Smoothness=.22+.26*_Crush;
            o.Occlusion=.6+.4*t;
            o.Alpha=1;
        }
        ENDCG
    }
}
