Shader "SmokeYourHeartOut/Orchard"
{
    Properties { _MainTex ("Leaf spray", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert addshadow fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { fixed4 color : COLOR; float2 uv_MainTex; };
        void vert(inout appdata_full v)
        {
            float3 p = mul(unity_ObjectToWorld,v.vertex).xyz;
            v.vertex.x += (.064*sin(p.x*.74+p.z+_Time.y*1.1)+.026*sin(p.y*4+_Time.y*2.5))*v.color.a;
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            half4 spray=tex2D(_MainTex,i.uv_MainTex);
            half leaf=step(.1,i.color.a);
            clip(lerp(1,spray.a-.36,leaf));
            half3 pigment=i.color.rgb*lerp(1,spray.r+.21,leaf);
            o.Albedo = pigment*.71;
            o.Emission = pigment*(.085+i.color.a*.18);
            o.Alpha=1;
        }
        ENDCG
    }
}
