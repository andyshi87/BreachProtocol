Shader "BreachProtocol/IndustrialSurface"
{
    Properties
    {
        _MainTex ("细节贴图", 2D) = "gray" {}
        _NormalMap ("细节法线", 2D) = "bump" {}
        _Color ("底色", Color) = (0.35, 0.40, 0.50, 1)
        _Tiling ("世界平铺", Float) = 0.12
        _Metallic ("金属度", Range(0, 1)) = 0.35
        _Glossiness ("光滑度", Range(0, 1)) = 0.40
        _DetailStrength ("细节强度", Range(0, 1)) = 0.90
        _NormalStrength ("法线强度", Range(0, 2)) = 1.0
        _EmissionColor ("自发光", Color) = (0, 0, 0, 1)
        _EmissionDetail ("自发光随贴图", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 250

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_NormalMap);
        SAMPLER(sampler_NormalMap);

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _EmissionColor;
            float _Tiling;
            half _Metallic;
            half _Glossiness;
            half _DetailStrength;
            half _NormalStrength;
            half _EmissionDetail;
        CBUFFER_END

        struct LitAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct LitVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            half3 vertexLighting : TEXCOORD2;
            half fogFactor : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        LitVaryings LitVertex(LitAttributes input)
        {
            LitVaryings output = (LitVaryings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

            VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
            VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
            output.positionCS = positionInputs.positionCS;
            output.positionWS = positionInputs.positionWS;
            output.normalWS = normalInputs.normalWS;
            output.vertexLighting = VertexLighting(positionInputs.positionWS, normalInputs.normalWS);
            output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
            return output;
        }

        half4 LitFragment(LitVaryings input) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

            float3 normalWS = normalize(input.normalWS);
            // 权重指数从 4 提到 8，收窄三个投影面的混合带，减轻斜坡和倒角处贴图重影。
            float3 blend = pow(abs(normalWS), 8.0);
            blend /= max(dot(blend, float3(1.0, 1.0, 1.0)), 0.0001);

            half3 sampleX = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.positionWS.zy * _Tiling).rgb;
            half3 sampleY = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.positionWS.xz * _Tiling).rgb;
            half3 sampleZ = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.positionWS.xy * _Tiling).rgb;
            half3 detail = sampleX * blend.x + sampleY * blend.y + sampleZ * blend.z;
            // 收敛明暗反差，保留大块金属分区，避免细碎纹理把梁柱和地面打成一片闪点。
            half3 detailFactor = lerp(half3(1.0, 1.0, 1.0), saturate(0.68 + detail * 0.55), _DetailStrength);

            half3 normalX = UnpackNormalScale(
                SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.positionWS.zy * _Tiling), _NormalStrength);
            half3 normalY = UnpackNormalScale(
                SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.positionWS.xz * _Tiling), _NormalStrength);
            half3 normalZ = UnpackNormalScale(
                SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.positionWS.xy * _Tiling), _NormalStrength);
            half3 normalDetail = normalX * blend.x + normalY * blend.y + normalZ * blend.z;
            half normalTint = saturate(0.95 + (normalDetail.x + normalDetail.y * 0.5) * 0.08 * _NormalStrength);
            // 把三个投影面的切线法线按白盒法转到世界空间，再按面权重混合，让法线贴图真正影响受光方向。
            half3 worldNX = half3(abs(normalX.z) * normalWS.x, normalX.y + normalWS.y, normalX.x + normalWS.z);
            half3 worldNY = half3(normalY.x + normalWS.x, abs(normalY.z) * normalWS.y, normalY.y + normalWS.z);
            half3 worldNZ = half3(normalZ.x + normalWS.x, normalZ.y + normalWS.y, abs(normalZ.z) * normalWS.z);
            half3 perturbedNormalWS = normalize(worldNX * blend.x + worldNY * blend.y + worldNZ * blend.z);

            SurfaceData surfaceData = (SurfaceData)0;
            surfaceData.albedo = _Color.rgb * detailFactor;
            surfaceData.metallic = _Metallic;
            surfaceData.specular = 0;
            surfaceData.smoothness = _Glossiness * (0.78 + 0.22 * saturate(detail.g * 1.6)) * normalTint;
            surfaceData.normalTS = half3(0.0, 0.0, 1.0);
            surfaceData.emission = _EmissionColor.rgb *
                lerp(1.0, saturate(0.55 + detail.g * 1.15), _EmissionDetail);
            surfaceData.occlusion = saturate(0.88 + detail.g * 0.18);
            surfaceData.alpha = 1.0;

            InputData inputData = (InputData)0;
            inputData.positionWS = input.positionWS;
            inputData.normalWS = perturbedNormalWS;
            inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
            inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
            inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
            inputData.vertexLighting = input.vertexLighting;
            inputData.bakedGI = SampleSH(perturbedNormalWS);
            inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
            inputData.shadowMask = half4(1.0, 1.0, 1.0, 1.0);

            half4 color = UniversalFragmentPBR(inputData, surfaceData);
            color.rgb = MixFog(color.rgb, inputData.fogCoord);
            color.a = 1.0;
            return color;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitVertex
            #pragma fragment LitFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVaryings ShadowVertex(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(
                    ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFragment(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthVaryings DepthVertex(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFragment(DepthVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            struct DepthNormalsAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthNormalsVaryings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthNormalsVaryings DepthNormalsVertex(DepthNormalsAttributes input)
            {
                DepthNormalsVaryings output = (DepthNormalsVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFragment(DepthNormalsVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return half4(normalize(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Lit"
}
