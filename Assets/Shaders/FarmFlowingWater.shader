Shader "Kitchen Story/Flowing Water"
{
    Properties
    {
        _Color ("Water", Color) = (.18,.53,.63,1)
        _Flow ("World flow axis and speed", Vector) = (0,0,-1,.65)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        fixed4 _Color;
        float4 _Flow;
        struct Input { float3 worldPos; float3 viewDir; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float t=_Time.y*_Flow.w;
            float travel=dot(p,_Flow.xyz)-t;
            float across=p.x;
            float wave=sin(travel*8+sin(across*4+t)*1.3);
            float swell=sin(travel*3.2+across*2.6);
            float sparkle=smoothstep(.71,.97,wave*.66+swell*.34);
            float fall=abs(_Flow.y);
            float streak=smoothstep(.62,.99,sin(across*31+sin(travel*5)));
            float fresnel=pow(1-saturate(abs(normalize(IN.viewDir).z)),3);
            o.Albedo=lerp(_Color.rgb*.8,_Color.rgb+float3(.22,.27,.28),sparkle*.65+fresnel*.28+fall*streak*.15);
            o.Normal=normalize(float3(.11*cos(across*4+travel*3),.13*wave,1));
            o.Smoothness=lerp(.78,.91,1-fall);
            o.Emission=_Color.rgb*.12+float3(.34,.61,.65)*sparkle*(.17+fall*.24);
            o.Alpha=1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
