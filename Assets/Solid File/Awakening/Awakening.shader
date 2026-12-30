Shader "GenesisLab/Awakening"
{
    Properties
    {
        [PerRendererData] _MainTex ("Art", 2D) = "black" {}
        _Opening ("Opening", Float) = 1
        _Focus ("Focus", Float) = 1
        _First ("First", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            sampler2D _MainTex;
            float _Opening, _First, _Focus;
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float y = (1-i.uv.y)*1080 + (i.uv.x*1920-950)*0.032;
                float top = lerp(468-735*_Opening,678-535*_Opening,_First);
                float bottom = lerp(400+950*_Opening,610+280*_Opening,_First);
                float mask = saturate((y-top)/230)*saturate((bottom-y)/205);
                float3 col = tex2Dlod(_MainTex,float4(i.uv,0,0)).rgb;
                if (_Focus < 1)
                {
                    float3 blur = 0;
                    [unroll] for(int x=-2;x<=2;x++)
                    {
                        [unroll] for(int z=-2;z<=2;z++)
                        {
                            float2 d = float2(x,z);
                            float weight = (3-abs(x))*(3-abs(z));
                            float2 uv = i.uv+d*float2(0.00625,0.011111);
                            blur += tex2Dlod(_MainTex,float4(uv,0,4)).rgb*weight;
                        }
                    }
                    col = lerp(blur/81.0,col,_Focus);
                }
                return fixed4(col,mask)*i.color;
            }
            ENDCG
        }
    }
}
