Shader "Kitchen Story/Natural surfaces"
{
    Properties
    {
        _Color("Pigment", Color) = (1,1,1,1)
        _Kind("Surface", Float) = 0
        _Vertical("Upright grain", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing
        fixed4 _Color;
        half _Kind, _Vertical, _VillageSeason;
        struct Input { float3 worldPos; float3 worldNormal; fixed4 color:COLOR; };

        float hash21(float2 p)
        {
            float3 q=frac(float3(p.xyx)*.1031);
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float grain(float2 p)
        {
            float2 cell=floor(p), f=frac(p);
            f=f*f*(3-2*f);
            return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),
                        lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float3 n=abs(IN.worldNormal);
            float2 uv=n.y>max(n.x,n.z)?p.xz:(n.z>n.x?p.xy:p.zy);
            half value=IN.color.r;
            half3 paint=_Color.rgb;
            o.Smoothness=.14;
            if (_Kind < -1.5) // Graded, damp sediment under the waterline
            {
                half ripple=grain(p.xz*3.6);
                half grit=grain(p.xz*61+ripple);
                half dry=smoothstep(.05,.139,p.y+.018*(ripple-.5));
                paint=lerp(half3(.21,.159,.094),half3(.489,.374,.202),dry);
                value=.85+.13*grit+.13*ripple;
                o.Smoothness=lerp(.4,.08,dry);
            }
            else if (_Kind < -.5) // Stream-worn limestone and moss above the spray line
            {
                half a=grain(uv*.93), b=grain(uv*5.4+a), c=grain(uv*24+b);
                half bands=grain(float2(p.x*.61+p.z*.43,p.y*5.8+a+.29*b));
                half wet=1-smoothstep(.05,.95,p.y-.25*b);
                wet=max(wet,(1-smoothstep(1.45,2.97,abs(p.x+16.5)+.36*a))*step(24,p.z));
                half moss=smoothstep(.72,1.2,.62*IN.worldNormal.y+.63*a+.23*b+.2*c)*(1-wet);
                paint=lerp(paint,half3(.258,.394,.112),moss);
                value*= (.63+.26*bands+.21*b+.15*c+.14*a)*(1-.29*wet);
                o.Smoothness=.13+.51*wet;
            }
            else if (_Kind < .5) // Limewash, clay, slate and fieldstone
            {
                half a=grain(uv*2.7), b=grain(uv*16+a), c=grain(uv*83);
                value*=.76+.17*a+.10*b+.09*c;
                paint=lerp(paint, paint*half3(.69,.74,.64),.74*saturate(1-p.y*1.6));
            }
            else if (_Kind < 1.5) // Timber with flowing earlywood and darker growth rings
            {
                float2 w=_Vertical>.5?uv.yx:uv;
                float bend=grain(w*float2(1.8,4.4));
                float t=w.y*19+.84*bend+.10*sin(9*w.x+3*bend);
                float rings=smoothstep(.36,.50,abs(frac(t)-.5));
                float detail=grain(float2(w.x*4,t*5));
                value*=.81+.18*bend+.12*detail-.088*rings;
                o.Smoothness=.235;
            }
            else if (_Kind < 2.5) // Layered meadow
            {
                float patch=grain(p.xz*.36);
                float mottling=grain(p.xz*2.65+patch);
                float grass=grain(p.xz*float2(43,23));
                paint=lerp(half3(.257,.406,.174),half3(.656,.70,.321),patch*.73+mottling*.27);
                value*=.83+.14*mottling+.12*grass;
                if (_VillageSeason>2.5)
                    paint=lerp(paint,half3(.82,.88,.89),smoothstep(.18,.77,patch+.18*mottling)*.94);
                else if (_VillageSeason>1.5)
                    paint=lerp(paint,half3(.84,.586,.22),.32+.16*mottling);
            }
            else if (_Kind>4.5) // Warm panes with a soft reflection of the sky
            {
                float band=frac(uv.x*.84+uv.y*.61);
                half reflection=smoothstep(.5,.53,band)*(1-smoothstep(.63,.68,band));
                half light=.48+.37*grain(uv*2)+.13*reflection;
                o.Emission=half3(.98,.61,.185)*light;
                paint=half3(.23,.18,.1);
                o.Smoothness=.67;
            }
            else
            {
                half fleck=grain((p.xz+p.y*.57)*7.5);
                value*=.86+fleck*.16;
                // Colour treetops by altitude and variation across a crown.
                half high=smoothstep(1.1,2.6,p.y);
                if (_VillageSeason>2.5)
                    paint=lerp(paint,half3(.84,.924,.975),smoothstep(.27,.78,IN.worldNormal.y+.32*fleck)*.9);
                else if (_VillageSeason>1.5)
                {
                    half patch=grain(p.xz*.31);
                    paint=lerp(paint,lerp(half3(.61,.128,.03),half3(.95,.64,.089),patch),high*(.54+.39*fleck));
                }
                else if (_VillageSeason>.5)
                    paint*=half3(.83,1.04,.87);
                o.Emission=paint*(.19+.19*saturate(1-p.y))*value;
                paint*=.87;
                o.Smoothness=.065;
            }
            o.Albedo=paint*value;
            o.Occlusion=lerp(.68,1,saturate(value));
        }
        ENDCG
    }
    FallBack "Diffuse"
}
