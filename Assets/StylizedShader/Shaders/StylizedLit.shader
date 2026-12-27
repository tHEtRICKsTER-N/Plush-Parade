// Stylized Lit - soft two-tone "casual idle game" look for URP (Unity 6 / URP 17).
// Designed for low-poly models coloured by a palette/atlas texture.
// Mobile + WebGL friendly: no specular, no PBR, minimal keywords, SRP Batcher compatible.
Shader "Stylized/Stylized Lit"
{
    Properties
    {
        [Header(Base)]
        [MainTexture] _BaseMap ("Palette / Albedo", 2D) = "white" {}
        [MainColor]   _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Saturation ("Saturation", Range(0, 2)) = 1.1
        _Brightness ("Brightness", Range(0, 2)) = 1.0
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)

        [Header(Shading)]
        _ShadowColor ("Shadow Tint (multiplies albedo)", Color) = (0.72, 0.66, 0.80, 1)
        _ShadowThreshold ("Light/Shadow Threshold", Range(0, 1)) = 0.45
        _ShadowSoftness ("Light/Shadow Softness", Range(0.001, 0.5)) = 0.18
        _ShadeGradient ("Shade Gradient (0 = flat two-tone, 1 = smooth)", Range(0, 1)) = 0.5
        _LightColorInfluence ("Light Color Influence", Range(0, 1)) = 0.5
        _AmbientStrength ("Ambient (Environment) Strength", Range(0, 1)) = 0.15
        _ReceiveShadowStrength ("Cast Shadow Strength", Range(0, 1)) = 1.0

        [Header(Rim)]
        [Toggle(_RIM_ON)] _RimOn ("Enable Rim", Float) = 0
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.25

        [Header(Outline)]
        [ToggleUI] _Outline ("Enable Outline (extra pass)", Float) = 0
        _OutlineColor ("Outline Color", Color) = (0.2, 0.15, 0.15, 1)
        _OutlineWidth ("Outline Width (screen-relative)", Range(0, 10)) = 2
        _OutlineSmooth ("Outline Smooth Normals (for hard-edge meshes)", Range(0, 1)) = 0

        [Header(Advanced)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "UniversalMaterialType" = "Unlit"
        }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // Every pass shares this exact CBUFFER so the SRP Batcher can batch all of them.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4  _BaseColor;
            half4  _EmissionColor;
            half   _Saturation;
            half   _Brightness;
            half4  _ShadowColor;
            half   _ShadowThreshold;
            half   _ShadowSoftness;
            half   _ShadeGradient;
            half   _LightColorInfluence;
            half   _AmbientStrength;
            half   _ReceiveShadowStrength;
            half4  _RimColor;
            half   _RimPower;
            half   _RimStrength;
            half   _Outline;
            half4  _OutlineColor;
            half   _OutlineWidth;
            half   _OutlineSmooth;
            half   _Cull;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        ENDHLSL

        // ------------------------------------------------------------------
        // Main lit pass
        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _RIM_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half4  fogAndVertexLight : TEXCOORD3; // x: fog, yzw: vertex lights
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Soft two-tone ramp shared by every light, blended with a plain Lambert
            // gradient so top / front / side faces read as slightly different values.
            half Ramp(half NdotL)
            {
                half halfLambert = NdotL * 0.5h + 0.5h;
                half ramp = smoothstep(_ShadowThreshold - _ShadowSoftness, _ShadowThreshold + _ShadowSoftness, halfLambert);
                return ramp * lerp(1.0h, saturate(NdotL), _ShadeGradient);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                half3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogAndVertexLight.x = ComputeFogFactor(posInputs.positionCS.z);

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    output.fogAndVertexLight.yzw = VertexLighting(posInputs.positionWS, normalWS);
                #endif
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half luma = dot(albedo, half3(0.299h, 0.587h, 0.114h));
                albedo = lerp(luma.xxx, albedo, _Saturation) * _Brightness;

                half3 normalWS = normalize(input.normalWS);

                // ---- Main light: soft ramp x cast shadow, tinted toward _ShadowColor ----
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord, input.positionWS, half4(1, 1, 1, 1));
                half shadowAtten = lerp(1.0h, mainLight.shadowAttenuation, _ReceiveShadowStrength);
                half lit = min(Ramp(dot(normalWS, mainLight.direction)), shadowAtten) * mainLight.distanceAttenuation;

                half3 lightColor = lerp(half3(1, 1, 1), mainLight.color, _LightColorInfluence);
                half3 shade = lerp(_ShadowColor.rgb, half3(1, 1, 1), lit) * lightColor;

                // ---- Flat-ish ambient from the environment (spherical harmonics) ----
                shade += SampleSH(normalWS) * _AmbientStrength;

                // ---- Additional lights (cheap, no shadows) ----
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();

                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                    {
                        Light light = GetAdditionalLight(lightIndex, input.positionWS);
                        shade += light.color * (Ramp(dot(normalWS, light.direction)) * light.distanceAttenuation);
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, input.positionWS);
                        shade += light.color * (Ramp(dot(normalWS, light.direction)) * light.distanceAttenuation);
                    LIGHT_LOOP_END
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                    shade += input.fogAndVertexLight.yzw;
                #endif

                half3 color = albedo * shade;

                #if defined(_RIM_ON)
                    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                    half rim = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower) * _RimStrength;
                    color += _RimColor.rgb * rim * (0.35h + 0.65h * lit);
                #endif

                color += _EmissionColor.rgb;
                color = MixFog(color, input.fogAndVertexLight.x);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Optional inverted-hull outline. Disabled per material via
        // Material.SetShaderPassEnabled("SRPDefaultUnlit", false) so it costs
        // nothing when "Enable Outline" is off (handled by StylizedLitGUI).
        // ------------------------------------------------------------------
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half   fogFactor  : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                // Blend toward the pivot direction to close gaps on split-normal (flat shaded) meshes.
                float3 smoothDir = SafeNormalize(input.positionOS.xyz);
                float3 normalOS = normalize(lerp(input.normalOS, smoothDir, _OutlineSmooth));

                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;

                // Constant width in screen space, relative to screen height (same look on phone and desktop).
                float2 dir = SafeNormalize(float3(normalCS, 0)).xy;
                dir.x *= _ScreenParams.y / _ScreenParams.x;
                positionCS.xy += dir * (_OutlineWidth * 0.002) * positionCS.w;

                output.positionCS = positionCS;
                output.fogFactor = ComputeFogFactor(positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 color = MixFog(_OutlineColor.rgb, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Shadow caster
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth only (depth prepass / depth texture)
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half frag(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth + normals (SSAO, decals, other screen-space features)
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3  normalWS   : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remapped = saturate(octNormalWS * 0.5 + 0.5);
                    return half4(PackFloat2To888(remapped), 0.0);
                #else
                    return half4(normalWS, 0.0);
                #endif
            }
            ENDHLSL
        }
    }

    CustomEditor "StylizedShader.EditorTools.StylizedLitGUI"
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
