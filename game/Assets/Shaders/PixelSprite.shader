// 도트 그림을 돌려도 외곽선이 끊기지 않게 그린다. 도트 안은 또렷하게 두고 도트 경계 한 화면 픽셀만 섞는다.
// 그림의 필터는 Point 그대로 두고 여기서만 선형으로 읽는다
Shader "Hamster/PixelSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            float4 _MainTex_TexelSize;

            struct Attributes
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 texel = input.uv * _MainTex_TexelSize.zw;
                float2 seam = floor(texel + 0.5);
                texel = seam + clamp((texel - seam) / max(fwidth(texel), 1e-5), -0.5, 0.5);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_LinearClamp, texel * _MainTex_TexelSize.xy) * input.color;
            }
            ENDHLSL
        }
    }
}
