Shader "Hidden/GenesisLab/CinemaDepth"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 pos : SV_POSITION; float distance : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(position);
                o.distance = -TransformWorldToView(TransformObjectToWorld(position)).z;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half d = saturate(i.distance / 16);
                return half4(d,d,d,1);
            }
            ENDHLSL
        }
    }
}
