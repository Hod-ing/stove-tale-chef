Shader "Kitchen Story/Worn pasture"
{
    Properties { _Color("Soil",Color)=(.58,.402,.24,1) }
    SubShader
    {
        Tags { "Queue"="AlphaTest+25" "RenderType"="TransparentCutout" }
        ZWrite Off Offset -1,-1
        CGPROGRAM
        #pragma surface surf Lambert decal:blend
        #pragma target 3.0
        half4 _Color;
        struct Input { float3 worldPos; float4 color:COLOR; };
        float hash(float2 p)
        {
            float3 q=frac(float3(p.xyx)*.1031);
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float noise(float2 p)
        {
            float2 a=floor(p), f=frac(p);
            f=f*f*(3-2*f);
            return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
        }
        void surf(Input i,inout SurfaceOutput o)
        {
            float2 p=i.worldPos.xz;
            float fleck=noise(p*56);
            float dust=noise(p*4.4)*.52+noise(p*1.7)*.48;
            half amount=saturate(1-length(i.color.rg*2-1)+.54*(dust-.54)+.16*(fleck-.52));
            o.Albedo=_Color.rgb*(.64+.41*dust+.34*fleck);
            o.Alpha=smoothstep(.14,.59,amount)*i.color.b;
        }
        ENDCG
    }
    FallBack Off
}
