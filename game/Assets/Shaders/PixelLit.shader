Shader "Hamster/PixelLit"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Palette 32x5 (dark, base, bright, lamp outer, lamp inner)", 2D) = "white" {}
        _LevelSplit ("Dark below / bright above (of the usual light)", Vector) = (0.79, 1.32, 0, 0)
        _FillDir ("Fill light direction / strength", Vector) = (-0.41, 0.45, -0.81, 0.5)
        _Ambient ("Ambient", Float) = 0.6
        _KeyStrength ("Key light strength", Float) = 1.75
        _LampSteps ("Lamp light for the outer / inner step", Vector) = (0.075, 0.19, 0, 0)
        _Tint ("Placing tint (alpha = strength)", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        // 잎과 납작한 장식은 뒷면도 보인다 (Blender와 같게)
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _LevelSplit;
            float4 _FillDir;
            float _KeyStrength;
            float4 _LampSteps;
            float _Ambient;
            half4 _Tint;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Palette);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 seam : TEXCOORD1;
                float2 outline : TEXCOORD2;
                float4 flags : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                nointerpolation float2 uv : TEXCOORD2;
                nointerpolation float2 seam : TEXCOORD3;
                nointerpolation float4 flags : TEXCOORD4;
                nointerpolation float usual : TEXCOORD5;
                float3 positionOS : TEXCOORD6;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.seam = input.seam;
                output.flags = input.flags;
                output.usual = input.outline.y;
                output.positionOS = input.positionOS.xyz;
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                Light key = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float light = _Ambient + _KeyStrength * saturate(dot(normal, key.direction)) * key.shadowAttenuation
                    + _FillDir.w * saturate(dot(normal, _FillDir.xyz));
                light += 3.0 * input.flags.a;

                float ratio = light / input.usual;
                int level = ratio < _LevelSplit.x ? 0 : (ratio > _LevelSplit.y ? 2 : 1);
                if (input.flags.r > 0.5)
                {
                    level = max(level, 1);
                }
                if (input.flags.g > 0.5)
                {
                    level = min(level, 1);
                }

                int index = (int)floor(input.uv.x * 32.0);
                if (input.flags.b > 0.75)
                {
                    // 판자 이음선: 화면에서 딱 1픽셀이 되도록 반 픽셀 폭으로 잰다. 물건 좌표는 Blender의 -x, -z
                    // 픽셀 중심이 경계에 정확히 걸리면 카메라가 움직일 때 깜빡이므로 살짝 비켜 잰다
                    float2 plank = -input.positionOS.xz - 0.0013;
                    float halfPixel = 0.0102;
                    bool row = abs(plank.y - input.seam.x) < halfPixel;
                    bool cut = abs(plank.x - input.seam.y) < halfPixel;
                    // -2.81 = 바닥 판 가운데에서 잰 벽 걸레받이 안쪽
                    if ((row || cut) && plank.x > -2.81 && plank.y > -2.81)
                    {
                        index = 6; // wood_mid
                        level = 1;
                    }
                }
                else if (input.flags.b > 0.25)
                {
                    // 판 옆면은 화면 왼쪽을 보는 쪽만 어둡다
                    level = normal.x < -0.7 ? 0 : max(level, 1);
                }

                // 램프 빛은 밝기 단계와 따로, 딱 끊어지는 두 띠로 얹는다. 스스로 빛나는 면은 뺀다
                int tone = level;
                #if defined(_ADDITIONAL_LIGHTS)
                float lampLight = 0.0;
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; i++)
                {
                    Light lamp = GetAdditionalLight(i, input.positionWS);
                    lampLight += saturate(dot(normal, lamp.direction)) * lamp.distanceAttenuation * Luminance(lamp.color);
                }
                if (lampLight > _LampSteps.x && input.flags.a < 0.1)
                {
                    tone = lampLight > _LampSteps.y ? 4 : 3;
                }
                #endif

                // 그림의 윗줄부터 어두움, 보통, 밝음, 램프 바깥, 램프 안. 텍스처 좌표는 아래가 0
                float2 cell = float2((index + 0.5) / 32.0, (4.5 - tone) / 5.0);
                half3 color = SAMPLE_TEXTURE2D_LOD(_Palette, sampler_PointClamp, cell, 0).rgb;
                return half4(lerp(color, _Tint.rgb, _Tint.a), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                return ApplyShadowClamping(positionCS);
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                nointerpolation float2 piece : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 outline : TEXCOORD2)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                // 순위는 메시에, 같은 순위끼리 가를 번호는 렌더러마다 실행 중에 받는다 (RoomPiece)
                output.piece = float2(outline.x, unity_RendererUserValue);
                return output;
            }

            float4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                // 노멀은 두 칸으로 접어 넣고, 남은 두 칸에 순위와 번호를 넣는다 (외곽선 셰이더만 읽는다)
                float3 normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                return float4(PackNormalOctQuadEncode(normal), input.piece.x / 127.0, input.piece.y / 127.0 - 1.0);
            }
            ENDHLSL
        }
    }
}
