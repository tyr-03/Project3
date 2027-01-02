Shader "Hidden/GenesisLab/MeteorTen" {
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass {
Blend One One
ZWrite Off
Cull Back
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V {float4 p:SV_POSITION;float3 v:TEXCOORD0;float3 w:TEXCOORD1;};
V vert(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.v=p.xyz*2;o.w=TransformObjectToWorld(p.xyz);return o;}
float hash10(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
float noisef(float2 p){float2 i=floor(p);float2 f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash10(i),hash10(i+float2(1,0)),f.x),lerp(hash10(i+float2(0,1)),hash10(i+1),f.x),f.y);}
half4 frag(V i):SV_Target{
 float2 p=float2(i.w.z+i.w.x*.35,i.w.y*.37)*8;
 float n=noisef(p)*.56+noisef(p*2.1)*.32+noisef(p*4.6)*.12;
 float t=saturate(.5+.5*i.v.z);
 float x=length(i.v.xy);
 float d=x*(1.1-.5*t)+t*.5+.31*(.5-n);
 float a=exp(-d*d*8)*(1-smoothstep(.65,1,t))*smoothstep(0,.12,t);
 return half4(half3(4,.85,.085)*a*(.51+1.24*n)+half3(3,3.6,2.6)*pow(a,3.2),0);}
ENDHLSL
}
}
}
