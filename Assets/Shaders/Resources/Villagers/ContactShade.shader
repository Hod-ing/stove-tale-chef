Shader "Kitchen Story/Contact Shade"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float envelope = saturate(1 - dot(i.uv, i.uv));
                float2 feet = (abs(i.uv) - float2(.26, 0)) * float2(3.2, 1.6);
                float sole = saturate(1 - dot(feet, feet));
                return fixed4(.10, .055, .025, .32 * envelope * envelope + .31 * sole * sole);
            }
            ENDCG
        }
    }
}
