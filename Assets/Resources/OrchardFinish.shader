Shader "Farm/Orchard tools"
{
    Properties
    {
        _Color ("Finish", Color)=(1,1,1,1)
        _MainTex ("Surface", 2D)="white"{}
        _Type ("Material",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        half4 _Color;
        half _Type;
        float _FarmNight;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; };
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            half3 textureColor=tex2D(_MainTex,i.uv_MainTex).rgb;
            half grain=dot(textureColor,half3(.32,.51,.17));
            half3 n=normalize(i.worldNormal);
            half3 view=normalize(_WorldSpaceCameraPos-i.worldPos);
            half3 reflected=reflect(-view,n);
            half rim=pow(1-saturate(dot(view,n)),3);
            half sky=smoothstep(-.2,.7,reflected.y);
            half glint=pow(saturate(dot(reflected,normalize(half3(-.65,.68,.31)))),12);
            half metal=step(1.5,_Type);
            half grip=step(.5,_Type)*(1-metal);
            // Keep tool marks visible on shaded faces in first person.
            half fine=tex2D(_MainTex,i.uv_MainTex*3.7).r;
            half wear=clamp(1.42*grain+.64*fine-.66,.25,1.22);
            half3 base=_Color.rgb*(.68+.38*grain+.2*fine);
            base+=grip*half3(.078,.067,.051)*wear;
            base*=.87+.17*wear;
            o.Albedo=base;
            o.Smoothness=.32+.28*grain+.09*metal-.27*grip;
            o.Metallic=.15+.4*metal-.14*grip;
            half3 bounce=lerp(half3(.038,.014,.006),half3(.035,.076,.113),sky);
            half3 softbox=(bounce*(.29+.46*wear)+glint*half3(.11,.084,.06))*(.75+.37*metal);
            o.Emission=(base*(.14+.09*metal)+softbox+rim*half3(.105,.131,.15)*(.38+metal))*(1-.39*_FarmNight);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
