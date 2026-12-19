Shader "Hidden/KitchenStory/WarmLight" {
 Properties { _MainTex ("Source",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 half _FarmNightWeight;
 float4 _Grade, _MainTex_TexelSize;
 half3 glow(float2 uv){
    half3 c=tex2D(_MainTex,saturate(uv)).rgb;
    return c*smoothstep(.73,1.05,dot(c,half3(.2126,.7152,.0722)));
 }
 half4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv, p=uv-.5;
    half4 src=tex2D(_MainTex,uv);
    float2 r=abs(_MainTex_TexelSize.xy)*3.5;
    half3 light=glow(uv+r)+glow(uv-r)+glow(uv+float2(r.x,-r.y))+glow(uv+float2(-r.x,r.y));
    half3 c=src.rgb+light*(.25*_Grade.x);
    c*=1+half3(1,.12,-1)*(_Grade.z+.035*_Grade.w);
    c+=.035*_Grade.w*max(0,1-c);
    c*=1-_Grade.y*smoothstep(.07,.49,dot(p,p));
    // Keep lamp highlights warm while cooling shadows and foliage.
    half pool=smoothstep(.54,1.0,c.r)*smoothstep(.05,.45,c.r-c.b);
    half3 moon=c*half3(.45,.57,.81)+half3(.012,.022,.056);
    c=lerp(c,lerp(moon,c*half3(.96,.85,.74),pool),_FarmNightWeight);
    return half4(c,src.a);
 }
 ENDCG
 }
 }
}

