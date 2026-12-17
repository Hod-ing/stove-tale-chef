Shader "Kitchen Story/Orchard lake"
{
    Properties { _Fall ("Waterfall",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            struct app {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct stream {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;UNITY_FOG_COORDS(2)};
            float _Fall;
            float hash(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
            float noise(float2 p)
            {
                float2 q=floor(p),u=frac(p);u=u*u*(3-2*u);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),u.x),lerp(hash(q+float2(0,1)),hash(q+1),u.x),u.y);
            }
            stream vert(app v)
            {
                stream o;float t=_Time.y;
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                if(_Fall<.5)
                    p.y+=(.014*sin(p.x*2+t*1.6+p.z)+.009*cos(p.z*3.4-t*2.4))*(1-smoothstep(.86,1,length(v.uv)));
                else p.z+=.045*sin(13*p.x+t*2+v.uv.y*4);
                o.world=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));o.uv=v.uv;
                UNITY_TRANSFER_FOG(o,o.pos);return o;
            }
            half4 frag(stream i):SV_Target
            {
                float time=_Time.y;
                float2 p=i.world.xz;
                float2 uv=i.uv;
                half4 col;
                if(_Fall>.5)
                {
                    float u=uv.x+.017*sin(uv.y*8+uv.x*7-time*1.3);
                    float v=sqrt(.06+uv.y);
                    float jet=noise(float2(u*24,v*5-time*3))*.7+noise(float2(u*53,v*10-time*6))*.3;
                    float spray=smoothstep(.66,.99,uv.y)+.32*(1-smoothstep(0,.24,uv.y));
                    half3 tint=lerp(half3(.106,.459,.494),half3(.9,.99,1),saturate(.17+jet*jet+spray));
                    float edge=smoothstep(0,.089,min(u,1-u)+.074*(jet-.5));
                    col=half4(tint,edge*saturate(.51+jet*.53+spray));
                }
                else
                {
                    float shore=length(uv);
                    float a=noise(p*float2(.82,2.5)+float2(time*.34,time*.58));
                    float b=noise(p*float2(1.9,4.7)+float2(-time*.75,time*.37)+a*.76);
                    float d=noise(p*float2(3,10)-float2(.23,time*1.28)+b);
                    float w=.57*a+.3*b+.13*d;
                    float3 normal=normalize(float3((a-.5)*.24,1,(b-.5)*.29+(d-.5)*.14));
                    float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                    float grazing=pow(1-saturate(dot(eye,normal)),3);
                    half3 water=lerp(half3(.038,.271,.327),half3(.226,.651,.572),smoothstep(.39,1.03,shore+.15*w));
                    half3 sky=lerp(half3(.57,.785,.852),half3(.223,.445,.397),saturate((shore-.58+w*.27)*3));
                    water=lerp(water,sky,grazing*.68)+.079*(w-.45);
                    float sun=pow(saturate(dot(reflect(-eye,normal),normalize(_WorldSpaceLightPos0.xyz))),96);
                    water+=sun*_LightColor0.rgb*.78+smoothstep(.78,.936,w)*.39;
                    float ring=length((p-float2(-16.5,25.65))*float2(.62,1));
                    float splash=(1-smoothstep(.35,2.28,ring+.62*b))*(.36+1.26*d);
                    float arcs=smoothstep(.86,1,sin(8*ring-3*time+3*a))*(1-smoothstep(1,4.5,ring))*b;
                    float lip=smoothstep(.959,.985,shore+.025*b)*(.41+.26*a);
                    water=lerp(water,half3(.82,.968,.96),saturate(splash+arcs+lip));
                    col=half4(water,(1-.27*smoothstep(.83,1,shore))*(1-smoothstep(.978,1,shore)));
                }
                col.rgb*=saturate(.37+UNITY_LIGHTMODEL_AMBIENT.rgb*.54+_LightColor0.rgb*.38);
                UNITY_APPLY_FOG(i.fogCoord,col);return col;
            }
            ENDCG
        }
    }
}
