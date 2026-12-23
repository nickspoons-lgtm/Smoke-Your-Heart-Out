Shader "SmokeYourHeartOut/Orchard enamel"
{
 Properties {
 _MainTex("Enamel grain",2D)="white"{}
 _Color("Lacquer",Color)=(1,.52,.05,1)
 _Stripe("Pinstriping",Color)=(1,.9,.6,1)
 _Wear("Weathering",Range(0,1))=.3
 _Antique("Aged picker",Float)=0
 _Livery("Livery",Float)=0
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
 #pragma target 3.0
 sampler2D _MainTex;
 float4 _Color,_Stripe;
 float _Wear,_Livery,_Antique;
 struct Input {float3 local;float3 axis;float2 uv_MainTex;};
 void vert(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.local=v.vertex.xyz;o.axis=v.normal;
 }
 float hash21(float2 p){
   float3 v=frac(p.xyx*float3(.1031,.103,.0973));
   v+=dot(v,v.yzx+33.33);
   return frac((v.x+v.y)*v.z);
 }
 float noise2(float2 p){
   float2 f=frac(p),a=floor(p);
   f=f*f*(3-2*f);
   return lerp(lerp(hash21(a),hash21(a+float2(1,0)),f.x),lerp(hash21(a+float2(0,1)),hash21(a+1),f.x),f.y);
 }
 void surf(Input i,inout SurfaceOutputStandard o){
   float3 n=abs(normalize(i.axis));
   float2 p=float2(i.local.x+i.local.z*.73,i.local.y+i.local.z*.32)+_Livery*2.13;
   float2 q=i.uv_MainTex;
   float g=tex2D(_MainTex,q).g;
   float grit=noise2(p*117);
   float patina=.47*noise2(p*7)+.29*noise2(p*24)+.24*grit;
   float edges=saturate((1-max(n.x,max(n.y,n.z)))*4);
   float score=patina+.13*edges+.14*saturate(-i.local.y)+.29*_Wear;
   score+=_Antique*(.07+.047*noise2(p*float2(48,5))+.05*edges);
   float rust=smoothstep(.92,.985,score);
   float chip=smoothstep(.87,.918,score);
   float2 xy=float2(i.local.x+i.local.z,i.local.y);
   float stripe=abs(frac(xy.y*1.5+.48)-.5);
   if(_Livery<.5)stripe=abs(stripe-.081)*1.65;
   else if(_Livery<1.5)stripe=abs(frac((xy.y+.54*xy.x)*2.7)-.5);
   else if(_Livery<2.5)stripe=length(frac(xy*4)-.5)*.57;
   else if(_Livery<3.5)stripe=abs(frac(xy.y*2+abs(frac(xy.x*1.7)-.5))-.5);
   else if(_Livery<4.5)stripe=max(abs(frac(xy.x*3)-.5),abs(frac(xy.y*3)-.5))*.4;
   else stripe=abs(frac(xy.y*1.65+.09*sin(xy.x*14))-.5);
   float mask=(1-smoothstep(.046,.059,stripe))*(1-smoothstep(.61,.82,n.y));
   half3 paint=lerp(_Color.rgb,_Stripe.rgb,mask)*(g*.39+.785)*(1-.21*patina);
   half3 oxide=lerp(half3(.079,.019,.008),half3(.51,.123,.022),grit);
   half luma=dot(paint,half3(.3,.58,.12));
   paint=lerp(paint,lerp(paint,luma*half3(1.03,.91,.73),.49)*.77,_Antique);
   oxide=lerp(oxide,lerp(half3(.048,.019,.01),half3(.34,.108,.034),grit),_Antique);
   o.Albedo=lerp(lerp(paint,half3(.29,.26,.217),chip),oxide,rust);
   o.Metallic=lerp(.23,.72,chip)*(1-rust);
   o.Smoothness=saturate(.55-.21*_Antique-_Wear*.14-.43*rust+.13*(g-.5));
   o.Normal=normalize(float3((float2(g,grit)-.5)*(.078+.25*rust),1));
 }
 ENDCG
 }
 Fallback "Standard"
}
