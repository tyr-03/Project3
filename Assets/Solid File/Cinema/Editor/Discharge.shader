Shader "Hidden/GenesisLab/Discharge" {
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass {
Blend One One
ZWrite Off
Cull Back
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct output {float4 p:SV_POSITION; float2 uv:TEXCOORD0;};
output vert(float4 v:POSITION) {
 output o;o.p=TransformObjectToHClip(v.xyz);o.uv=v.xy*2;return o;
}
half4 frag(output i):SV_Target {
 float d=dot(i.uv,i.uv);
 return half4(half3(.075,.22,.65)*exp(-d*5)+half3(.8,1,1)*exp(-d*90),0);
}
ENDHLSL
}
}
}
