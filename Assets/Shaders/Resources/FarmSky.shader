Shader "Kitchen Story/Drifting vapour"
{
    SubShader
    {
        Tags { "Queue"="Transparent-50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 center : POSITION;
                float2 corner : TEXCOORD0;
                float3 parcel : TEXCOORD1; // horizontal radius, height, phase
            };
            struct Varying
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 info : TEXCOORD1;
            };

            Varying vert(Vertex v)
            {
                Varying o;
                float t=_Time.y;
                float3 center=v.center.xyz;
                float2 radius=v.parcel.xy;
                float phase=v.parcel.z;
                float smoke=radius.x==0 ? 1 : 0;
                float opacity;
                if (smoke>0)
                {
                    // A stream of warm air rises first, then bends with the breeze.
                    float age=frac(phase+t*.159);
                    float gust=t*1.42-age*8;
                    center+=float3(age*(.22+age*2.37)+.21*age*sin(gust),age*3.89,
                        age*(.42+.31*cos(gust)));
                    radius=float2(.19,.31)+float2(1.07,.85)*age;
                    opacity=.235*smoothstep(0,.048,age)*pow(1-age,1.14);
                }
                else
                {
                    center+=float3(13*sin(t*.032),.36*sin(t*.047+phase),4*sin(t*.025));
                    opacity=.78;
                }
                float4 view=mul(UNITY_MATRIX_MV,float4(center,1));
                view.xy+=v.corner*radius;
                o.pos=mul(UNITY_MATRIX_P,view);
                o.uv=v.corner;
                o.info=float3(phase,smoke,opacity);
                return o;
            }

            float random2(float2 p)
            {
                float3 h=frac(p.xyx*float3(.1031,.103,.0973));
                h+=dot(h,h.yzx+33.33);
                return frac((h.x+h.y)*h.z);
            }
            float noise(float2 p)
            {
                float2 a=floor(p), b=frac(p);
                b=b*b*(3-2*b);
                return lerp(lerp(random2(a),random2(a+float2(1,0)),b.x),
                    lerp(random2(a+float2(0,1)),random2(a+1),b.x),b.y);
            }
            fixed4 frag(Varying i) : SV_Target
            {
                float2 p=i.uv;
                float2 q=p*float2(3.25,2.75)+19*i.info.x+float2(.04,-.08)*_Time.y*(.27+i.info.y);
                float wisps=noise(q)*.59+noise(q*2.17)*.28+noise(q*4.11)*.13;
                float d=dot(p,p);
                float feather=1-smoothstep(.49,1,d);
                if (i.info.y>.5)
                {
                    float density=saturate(.84-d+(wisps-.5)*.81);
                    return fixed4(1,.946,.871,density*feather*i.info.z);
                }
                float rim=saturate(.68-d+.68*(wisps-.5));
                float sun=saturate(.47+.48*p.y+.16*p.x+.34*(wisps-.5));
                float3 tint=lerp(float3(.68,.80,.87),float3(1,.98,.91),sun);
                return fixed4(tint,feather*smoothstep(0,.42,rim)*i.info.z);
            }
            ENDCG
        }
    }
}
