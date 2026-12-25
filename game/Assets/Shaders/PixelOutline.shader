Shader "Hamster/PixelOutline"
{
    Properties
    {
        _OutlineColor ("Outline", Color) = (0.290, 0.169, 0.157, 1)
        _OutlineAmount ("Outline amount", Range(0, 1)) = 0.75
        _StepDistance ("Step inside one piece that makes a line", Float) = 0.8
        _BackTop ("Backdrop top", Color) = (0.975, 0.905, 0.875, 1)
        _BackBottom ("Backdrop bottom", Color) = (0.955, 0.865, 0.840, 1)
        _SlabShadow ("Slab shadow min x, min z, max x, max z", Vector) = (-6.39, -6.39, -0.13, -0.13)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "Outline"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _OutlineColor;
                float _OutlineAmount;
                float _StepDistance;
                float4 _BackTop;
                float4 _BackBottom;
                float4 _SlabShadow;
            CBUFFER_END

            bool IsEmpty(float depth)
            {
                return abs(depth - UNITY_RAW_FAR_CLIP_VALUE) < 1e-6;
            }

            float3 WorldAt(int2 pixel, float depth)
            {
                float2 uv = (pixel + 0.5) / _ScreenParams.xy;
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, depth);
                #endif
                return ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
            }

            float EyeDepth(float3 positionWS)
            {
                return -TransformWorldToView(positionWS).z;
            }

            // 방 판의 밑면(y = -0.5)에 시선을 내려, 방 아래의 옅은 그림자를 만든다
            half3 Backdrop(int2 pixel, float2 uv)
            {
                float3 nearWS = WorldAt(pixel, UNITY_NEAR_CLIP_VALUE > 0.5 ? 1.0 : 0.0);
                float3 forward = -UNITY_MATRIX_V[2].xyz;
                float3 hit = nearWS + forward * ((-0.5 - nearWS.y) / forward.y);
                float2 center = (_SlabShadow.xy + _SlabShadow.zw) * 0.5;
                float2 halfSize = (_SlabShadow.zw - _SlabShadow.xy) * 0.5;
                float2 outside = abs(hit.xz - center) - halfSize;
                float distance = length(max(outside, 0.0)) + min(max(outside.x, outside.y), 0.0);

                float top = 1.0 - uv.y;
                #if UNITY_UV_STARTS_AT_TOP
                if (_ProjectionParams.x < 0.0)
                {
                    top = uv.y;
                }
                #endif
                float fromTop = 1.0 - top;
                float3 color = lerp(LinearToSRGB(_BackTop.rgb), LinearToSRGB(_BackBottom.rgb), fromTop);
                float shade = (1.0 - smoothstep(-0.45, 0.45, distance)) * saturate((fromTop - 0.48) / 0.22);
                color *= 1.0 - shade * float3(0.16, 0.22, 0.22);
                return SRGBToLinear(color);
            }

            // PixelLit의 DepthNormals가 넣은 순위와 번호. 큰 쪽이 선을 가진다
            int PieceAt(float4 surface)
            {
                return (int)round(surface.z * 127.0) * 256 + (int)round((surface.w + 1.0) * 127.0);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                int2 pixel = int2(input.positionCS.xy);
                half3 color = LOAD_TEXTURE2D_X(_BlitTexture, pixel).rgb;
                float depth = LoadSceneDepth(pixel);
                if (IsEmpty(depth))
                {
                    return half4(Backdrop(pixel, input.texcoord), 1.0);
                }

                float3 position = WorldAt(pixel, depth);
                float4 surface = LOAD_TEXTURE2D_X(_CameraNormalsTexture, pixel);
                float3 normal = UnpackNormalOctQuadEncode(surface.xy);
                int piece = PieceAt(surface);
                float eye = EyeDepth(position);
                const int2 offsets[4] = { int2(1, 0), int2(-1, 0), int2(0, 1), int2(0, -1) };
                bool edge = false;
                for (int i = 0; i < 4; i++)
                {
                    int2 other = pixel + offsets[i];
                    float otherDepth = LoadSceneDepth(other);
                    if (IsEmpty(otherDepth))
                    {
                        edge = true;
                        continue;
                    }

                    // 맞닿은 두 물건 중 순위(같으면 번호)가 높은 쪽에만 긋는다
                    int neighbor = PieceAt(LOAD_TEXTURE2D_X(_CameraNormalsTexture, other));
                    edge = edge || piece > neighbor;
                    if (piece == neighbor)
                    {
                        // 같은 물건 안에서는 크게 떨어진 곳만 긋는다
                        float3 otherPosition = WorldAt(other, otherDepth);
                        edge = edge || (dot(normal, otherPosition - position) < -_StepDistance
                            && EyeDepth(otherPosition) - eye > _StepDistance);
                    }
                }

                if (edge)
                {
                    float3 mixed = lerp(LinearToSRGB(color), LinearToSRGB(_OutlineColor.rgb), _OutlineAmount);
                    color = SRGBToLinear(mixed);
                }
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
