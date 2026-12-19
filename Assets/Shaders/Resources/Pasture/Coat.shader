Shader "Kitchen Story/Animal Coat"
{
    Properties
    {
        _MainTex("Coat", 2D)="white"{}
        _BumpMap("Normal", 2D)="bump"{}
        _Roughness("Roughness", 2D)="white"{}
        _Color("Tint", Color)=(1,1,1,1)
        _Lid("Eyelid", Color)=(.94,.81,.61,1)
        _BumpScale("Normal intensity", Range(0,1))=.46
        _Blink("Blink",Range(0,1))=0
        [HideInInspector] _Face("Eye coordinates",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap, _Roughness;
        half4 _Color, _Lid;
        half _BumpScale, _Blink;
        struct Input { float2 uv_MainTex; float2 uv2_Face; float3 viewDir; };
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float2 uv=i.uv_MainTex, q=(i.uv2_Face-.5)*5;
            half3 coat=tex2D(_MainTex,uv).rgb;
            half rough=tex2D(_Roughness,uv).r;
            half iris=1-smoothstep(.79,1.01,length(q));
            half lid=(1-smoothstep(1.0,1.27,length(q)))*smoothstep(1.27,1.38,q.y+_Blink*2.45);
            half pupil=1-smoothstep(.46,.59,length(q));
            half3 brown=lerp(half3(.157,.072,.022),half3(.038,.021,.014),saturate(.49+.65*q.y));
            half3 eye=lerp(brown,half3(.016,.01,.009),pupil);
            half glint=1-smoothstep(.088,.208,length(q-float2(-.26,.32)));
            glint+=.46*(1-smoothstep(.045,.115,length(q-float2(.23,-.29))));
            o.Normal=UnpackScaleNormal(tex2D(_BumpMap,uv),_BumpScale);
            half fuzz=pow(1-saturate(dot(normalize(i.viewDir),o.Normal)),3);
            o.Albedo=lerp(lerp(coat,eye,iris),_Lid.rgb,lid)*_Color.rgb;
            o.Smoothness=lerp(.085+.21*(1-rough),.54,iris*(1-lid));
            o.Emission=half3(.88,.84,.745)*glint*(1-lid)+fuzz*coat*.088;
        }
        ENDCG
    }
    FallBack "Standard"
}
