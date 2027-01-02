Shader "Hidden/GenesisLab/Plasma9"{
SubShader{
Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass{
Blend One One
ZWrite Off
Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct output{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
output vert(float4 p:POSITION,float2 uv:TEXCOORD0){output o;o.p=TransformObjectToHClip(p.xyz);o.uv=uv;return o;}
half4 frag(output i):SV_Target{
 float x=abs(i.uv.y*2-1);
 float w=max(.06,fwidth(x)*.74);
 return half4(half3(.075,.32,1.25)*exp(-x*5)+half3(1.35,1.8,2.2)*min(1,.10/w)*exp(-x*x/(w*w)),0);
}
ENDHLSL
}
}
}
