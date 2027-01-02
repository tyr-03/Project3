Shader "Hidden/GenesisLab/CinemaContact"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend Zero OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.vertex = TransformObjectToHClip(position);
                o.uv = uv * 2 - 1;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float d = saturate(1 - dot(i.uv,i.uv));
                return half4(0,0,0,d*d*d*0.86);
            }
            ENDHLSL
        }
    }
}
