Shader "Kitchen Story/Tableware and food"
{
    Properties
    {
        _Color ("Color",Color)=(1,1,1,1)
        _Glaze ("Glaze",Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        fixed4 _Color;
        half _Glaze;
        struct Input { float3 worldPos; float3 worldNormal; };
        float grain(float3 p)
        {
            p=frac(p*.1031);p+=dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z);
        }
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float3 p=i.worldPos;
            half wave=.5+.5*sin(184*p.x+5*sin(62*p.z)+95*p.y)*cos(153*p.z+52*p.x);
            half g=grain(floor(p*860));
            half top=saturate(i.worldNormal.y);
            half3 food=_Color.rgb*(.76+.13*g+.17*wave+.09*top);
            o.Albedo=lerp(food,_Color.rgb*(.924+.06*wave),_Glaze);
            o.Occlusion=.82+.18*top;
            o.Smoothness=lerp(.26+.2*wave+.06*g,.53,_Glaze);
            o.Emission=o.Albedo*.063;
        }
        ENDCG
    }
    FallBack "Standard"
}
