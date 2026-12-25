Shader "Hamster/PixelBlob"
{
    Properties
    {
        _Radius ("Radius on the floor", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "RenderType" = "Transparent" }
        Blend DstColor Zero
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Blob"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Radius;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 offset : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.offset = positionWS.xz - UNITY_MATRIX_M._m03_m23;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float distance = length(input.offset) / _Radius;
                clip(1.0 - distance);
                // sRGB에서 0.9배, 안쪽은 한 번 더 0.88배
                float3 factor = distance < 0.66 ? float3(0.792, 0.776, 0.776) : float3(0.9, 0.882, 0.882);
                return half4(SRGBToLinear(factor), 1.0);
            }
            ENDHLSL
        }
    }
}
