Shader "Hidden/KitchenStory/PortraitLens"
{
    Properties { _MainTex("View",2D)="white"{} }
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _MainTex_TexelSize;
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 uv=i.uv, depthUV=i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                    if(_MainTex_TexelSize.y<0) depthUV.y=1-depthUV.y;
                #endif
                float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,depthUV));
                half coc=smoothstep(2.05,6.6,depth);
                half3 result=tex2D(_MainTex,uv).rgb;
                float2 r=float2(.0041*_ScreenParams.y/_ScreenParams.x,.0041)*coc;
                [unroll] for (int j=0;j<12;j++)
                {
                    float a=j*2.39996;
                    result+=tex2D(_MainTex,uv+r*sqrt((j+1)*.08333)*float2(cos(a),sin(a))).rgb;
                }
                float2 d=uv-.5;
                result/=13;
                result*=1-.46*dot(d,d);
                result=lerp(result,result*half3(.77,.82,.78),coc);
                return fixed4(result,1);
            }
            ENDCG
        }
    }
}
