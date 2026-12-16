Shader "Kitchen Story/Villager"
{
    Properties
    {
        _MainTex("Color",2D)="white"{}
        _Color("Dye",Color)=(1,1,1,1)
        _BumpMap("Normal",2D)="bump"{}
        _BumpScale("Normal intensity", Range(0,1))=.37
        _EyeA("Iris A",Vector)=(.48,.85,.008,.008)
        _EyeB("Iris B",Vector)=(.53,.85,.008,.008)
        [HideInInspector] _DetailTex("Face projection",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex, _BumpMap;
        half4 _Color;
        half _BumpScale;
        float4 _EyeA, _EyeB;
        struct Input { float2 uv_MainTex; float2 uv2_DetailTex; float3 viewDir; };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 uv=IN.uv_MainTex;
            float2 face=IN.uv2_DetailTex;
            half3 base=tex2D(_MainTex,uv).rgb*_Color.rgb;
            float4 eye=face.x<(_EyeA.x+_EyeB.x)*.5 ? _EyeA : _EyeB;
            float2 q=(face-eye.xy)/eye.zw;
            float r=length(q);
            half iris=1-smoothstep(.8,1.03,r);
            half pupil=1-smoothstep(.42,.55,r);
            half catchlight=1-smoothstep(.12,.24,length(q-float2(-.29,.34)));
            catchlight+=.42*(1-smoothstep(.035,.14,length(q-float2(.35,-.19))));
            half3 walnut=lerp(half3(.14,.062,.027),half3(.405,.208,.093),saturate(.52-q.y));
            half3 pigment=lerp(walnut,half3(.051,.029,.019),pupil);
            half cloth=step(.4,face.y)*step(face.y,.70);
            float2 thread=uv*1448;
            half weave=sin(thread.x)*sin(thread.y)*saturate(1-length(fwidth(thread))*.30);
            o.Albedo=lerp(base*(1+.048*weave*cloth),pigment,iris);
            o.Normal=UnpackScaleNormal(tex2D(_BumpMap,uv),_BumpScale);
            half rim=pow(1-saturate(dot(normalize(IN.viewDir),o.Normal)),3);
            o.Smoothness=lerp(.19,.51,iris);
            o.Emission=catchlight*half3(.92,.865,.765)+rim*base*.065;
        }
        ENDCG
    }
    Fallback "Standard"
}
