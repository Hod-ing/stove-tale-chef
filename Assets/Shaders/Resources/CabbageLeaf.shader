Shader "Kitchen Story/Cabbage leaf"
{
    Properties { _MainTex ("Leaf", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #pragma multi_compile_instancing
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; fixed4 color:COLOR; float face:VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv=IN.uv_MainTex;
            float x=abs(uv.x), t=uv.y;
            float width=.044+.085*(1-t);
            float centre=1-smoothstep(.0,width+fwidth(x),x);
            // Pairs of tapering secondary veins curve out of a pale midrib.
            float veinPhase=6.4*t-1.27*x*x-.39*x+.10*sin(8*t+5*x)+.19*uv.x;
            float delta=frac(veinPhase+.5)-.5;
            float aa=max(.006,fwidth(veinPhase));
            float side=(1-smoothstep(.0,.085+aa*.44,abs(delta)))*(1-smoothstep(.17,.62,aa))*(1-x);
            float ridge=(centre*.87+side*.75)*(1-smoothstep(.68,1,t));
            float cells=sin(42*uv.x+5*sin(17*t))*sin(68*t+6*x);
            float margin=smoothstep(.82,1,x)*.09+smoothstep(.86,1,t)*.11;
            half3 pigment=IN.color.rgb*half3(.82,.92,.72)*(1+.057*cells);
            half3 tint=lerp(pigment,half3(.82,.90,.58),saturate(.69*ridge+margin));
            o.Albedo=tint;
            o.Normal=normalize(half3(.13*sin(19*uv.x+7*t)+.18*centre*sign(uv.x),
                side*sign(delta)*.17+.055*cells, IN.face>0?1:-1));
            o.Smoothness=.075;
            o.Occlusion=.68+.32*t;
            o.Emission=tint*(.036+.046*IN.color.a);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
