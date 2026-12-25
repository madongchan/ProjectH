Shader "Hamster/PixelLit"
{
    Properties
    {
        [NoScaleOffset] _Palette ("Palette 32x3 (dark, base, bright)", 2D) = "white" {}
        _LevelSplit ("Dark below / bright above (of the usual light)", Vector) = (0.83, 1.18, 0, 0)
        _FillDir ("Fill light direction / strength", Vector) = (-0.41, 0.45, -0.81, 0.5)
        _Ambient ("Ambient", Float) = 0.35
        _KeyStrength ("Key light strength", Float) = 1.75
        _LampStrength ("Lamp strength", Float) = 0.6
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
            float _LampStrength;
            float _Ambient;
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
                return output;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 normal = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                Light key = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float light = _Ambient + _KeyStrength * saturate(dot(normal, key.direction)) * key.shadowAttenuation
                    + _FillDir.w * saturate(dot(normal, _FillDir.xyz));
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; i++)
                {
                    Light lamp = GetAdditionalLight(i, input.positionWS);
                    light += _LampStrength * saturate(dot(normal, lamp.direction)) * lamp.distanceAttenuation
                        * Luminance(lamp.color);
                }
                #endif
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
                    // 판자 이음선: 화면에서 딱 1픽셀이 되도록 반 픽셀 폭으로 잰다. 방 좌표는 Blender의 -x, -z
                    // 픽셀 중심이 경계에 정확히 걸리면 카메라가 움직일 때 깜빡이므로 살짝 비켜 잰다
                    float2 room = -input.positionWS.xz - 0.0013;
                    float halfPixel = 0.0102;
                    bool row = abs(room.y - input.seam.x) < halfPixel && input.seam.x < 5.92;
                    bool cut = abs(room.x - input.seam.y) < halfPixel;
                    if ((row || cut) && room.x > 0.1 && room.y > 0.1)
                    {
                        index = 6; // wood_mid
                        level = 1;
                    }
                }
                else if (input.flags.b > 0.25)
                {
                    level = 0;
                }

                // 텍스처의 아래 줄이 0번: 2 = 어두움, 1 = 보통, 0 = 밝음
                float2 cell = float2((index + 0.5) / 32.0, (2.5 - level) / 3.0);
                return half4(SAMPLE_TEXTURE2D_LOD(_Palette, sampler_PointClamp, cell, 0).rgb, 1.0);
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
                nointerpolation float order : TEXCOORD1;
            };

            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 outline : TEXCOORD2)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.order = outline.x / 32.0;
                return output;
            }

            float4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                return float4(normalize(input.normalWS) * (front ? 1.0 : -1.0), input.order);
            }
            ENDHLSL
        }
    }
}
