Shader "SmokeYourHeartOut/Orchard"
{
    Properties { _Bark ("Bark",2D)="white" {}
     _MainTex ("Leaf spray", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert addshadow fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _Bark;
        struct Input { fixed4 color : COLOR; float2 uv_MainTex; float3 worldPos; };
        void vert(inout appdata_full v)
        {
            float3 p = mul(unity_ObjectToWorld,v.vertex).xyz;
            v.vertex.x += (.064*sin(p.x*.74+p.z+_Time.y*1.1)+.026*sin(p.y*4+_Time.y*2.5))*v.color.a;
        }
        void surf(Input i, inout SurfaceOutput o)
        {
            half4 spray=tex2D(_MainTex,i.uv_MainTex);
            half leaf=step(.1,i.color.a);
            clip(lerp(1,spray.a-.43,leaf));
            half3 wood=tex2D(_Bark,i.uv_MainTex).rgb;
            half3 pigment=i.color.rgb*lerp(.32+wood*half3(1.17,1.34,1.78),spray.r+.16,leaf);
            half3 view=normalize(i.worldPos-_WorldSpaceCameraPos);
            half glow=pow(saturate(dot(view,half3(.22,.208,.953))),5);
            half crown=saturate(i.worldPos.y*.17);
            pigment*=lerp(half3(.74,.81,1),half3(1,1,1),crown);
            o.Albedo = pigment*.71;
            o.Emission = pigment*(.056+i.color.a*.16)
                + leaf*crown*glow*half3(.22,.102,.013)*spray.r;
            o.Alpha=1;
        }
        ENDCG
    }
}
