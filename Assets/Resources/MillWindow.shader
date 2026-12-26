Shader "Farm/Delivery window"
{
    Properties { _StrainInk ("Strain", Color)=(0,0,0,0)
        _Front ("Resin front",Float) = -1 }
    SubShader
    {
        Tags { "Queue"="Transparent-5" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            half4 _StrainInk;
            float _FarmNight, _Front;
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 p:TEXCOORD1; };
            V vert(appdata_base v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.p=v.vertex.xyz;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(float3(0,i.p.yz));
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float3 r=reflect(-eye,n);
                float edge=pow(1-saturate(dot(n,eye)),2.8);
                float x=i.p.x, y=i.p.y;
                float aa=max(.001,fwidth(y));
                float sky=smoothstep(.04,.8,r.y);
                float shine=(1-smoothstep(.021,.055,abs(r.y-.66+.09*r.x)))*smoothstep(.02,.77,r.z);
                float hair=(1-smoothstep(.003,.007+2*aa,abs(r.y-.824)))
                    *smoothstep(.12,.42,r.z)*(1-smoothstep(.49,.8,abs(r.x)));
                float cap=1-smoothstep(.065,.194,min(x-7.36,10.05-x));
                float3 tint=lerp(float3(.08,.4,.43),float3(.58,.94,.91),sky);
                tint=lerp(tint,float3(.71,.95,.89),edge);
                float opacity=.042+.41*edge+.045*sky+.21*cap;
                // Etched graduations on the front, just under the brass stay.
                float stepId=(x-8.705)*16;
                float h=abs(frac(stepId*.2+.5)-.5)<.05?.035:.016;
                float etched=(1-smoothstep(.012,.021+fwidth(stepId),abs(frac(stepId+.5)-.5)))
                    *smoothstep(.123-h-aa,.123-h,y)*(1-smoothstep(.123,.123+aa,y))*step(.01,i.p.z);
                float glint=.32*shine+.19*hair+.65*etched;
                tint=lerp(tint,float3(1,.975,.83),saturate(2*glint));
                opacity+=glint;
                // The wave backlights the bore. A thinning film runs down the wall
                // behind it, with beads anchored to the glass rather than the mesh.
                float lag=_Front-x;
                if(lag>-.46 && lag<2.5)
                {
                    float glow=exp2(-8*(lag-.23)*(lag-.23))*(1-smoothstep(-.13,.15,y));
                    float age=saturate((lag-.25)*.46);
                    float wet=smoothstep(.42,1.01,lag)*(1-smoothstep(.82,2.46,lag));
                    float2 cell=float2(x*21,(y+.045*age*age)*26);
                    float2 id=floor(cell);
                    float2 seed=frac(sin(float2(dot(id,float2(17,41)),dot(id,float2(7,31))))*1325.4);
                    float2 p=frac(cell)-.5+.57*(seed-.5);
                    float radius=.041+.134*seed.x;
                    float bead=(1-smoothstep(radius,radius+.056,length(p)))*step(.56,seed.y)
                        *(1-smoothstep(-.124,-.02,y))*saturate(1-1.6*fwidth(cell.x));
                    float meniscus=-.124-.052*age+.005*sin(x*27)+.003*cos(x*56);
                    float trail=1-smoothstep(meniscus-.034,meniscus+aa,y);
                    float rim=1-smoothstep(.0008,aa+.002,abs(y-meniscus));
                    float film=wet*(.25*trail+.64*bead+.31*rim);
                    float3 honey=lerp(float3(1,.48,.065),float3(1,.9,.47),saturate(rim+bead*max(0,p.y*9)));
                    honey=lerp(honey,_StrainInk.rgb+.28*saturate(rim+bead),_StrainInk.a*.92);
                    tint=lerp(tint,honey,saturate(.88*glow+film*2.2));
                    opacity+=.13*glow+film;
                }
                return half4(tint*(1-.31*_FarmNight),saturate(opacity));
            }
            ENDCG
        }
    }
}
