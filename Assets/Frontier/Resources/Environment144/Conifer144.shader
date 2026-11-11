Shader "Frontier/Conifer144"
{
    Properties
    {
        [MainTexture] _BaseMap("Source albedo and coverage", 2D) = "white" {}
        _CoverageMap("Original needle alpha", 2D) = "white" {}
        _UseCoverageMap("Use separate original alpha", Float) = 0
        [Normal] _BumpMap("Source tangent normal", 2D) = "bump" {}
        _RoughnessMap("Source wood roughness", 2D) = "white" {}
        _UseRoughnessMap("Use wood roughness", Float) = 0
        _Roughness("Leaf roughness", Range(0,1)) = 0.8
        _BumpScale("Normal strength", Range(0,2)) = 1
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.35
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
        _Hue("Source hue (0.5 unchanged)", Range(0,1)) = 0.5
        _Saturation("Source saturation", Range(0,2)) = 1
        _Value("Source value", Range(0,2)) = 1
        _SpecularLevel("Source specular IOR level", Range(0,1)) = 0.02238806
        _IOR("Source IOR", Range(1,2)) = 1.45
        _Translucency("Leaf backlight", Range(0,1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #define _SPECULAR_SETUP 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_CoverageMap); SAMPLER(sampler_CoverageMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half _UseCoverageMap, _UseRoughnessMap, _Roughness, _BumpScale, _Cutoff, _Cull;
            half _Hue, _Saturation, _Value, _SpecularLevel, _IOR, _Translucency;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            half3 normalWS : TEXCOORD2;
            half4 tangentWS : TEXCOORD3;
            half fog : TEXCOORD4;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings TreeVertex(Attributes input)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_TRANSFER_INSTANCE_ID(input, output);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
            VertexNormalInputs n = GetVertexNormalInputs(input.normalOS, input.tangentOS);
            output.positionCS = p.positionCS;
            output.positionWS = p.positionWS;
            output.normalWS = n.normalWS;
            output.tangentWS = half4(n.tangentWS, input.tangentOS.w * GetOddNegativeScale());
            output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
            output.fog = ComputeFogFactor(p.positionCS.z);
            return output;
        }
        half4 CoveredAlbedo(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            color.a = lerp(color.a, SAMPLE_TEXTURE2D(_CoverageMap, sampler_CoverageMap, uv).r, _UseCoverageMap);
            clip(color.a - _Cutoff);
            return color;
        }
        half3 LeafNormal(Varyings input, half faceSign)
        {
            half3 n = normalize(input.normalWS);
            half3 t = normalize(input.tangentWS.xyz);
            half3 b = cross(n, t) * input.tangentWS.w;
            half3 mapped = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
            return normalize(t * mapped.x + b * mapped.y + n * mapped.z) * faceSign;
        }
        half3 SourceColor(half3 color)
        {
            half3 hsv = RgbToHsv(color);
            hsv.x = frac(hsv.x + _Hue - 0.5h);
            hsv.y = saturate(hsv.y * _Saturation);
            hsv.z *= _Value;
            return HsvToRgb(hsv);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeVertex
            #pragma fragment TreeFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            half4 TreeFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 texel = CoveredAlbedo(input.uv);
                half3 normal = LeafNormal(input, IS_FRONT_VFACE(face, 1.0h, -1.0h));
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = SourceColor(texel.rgb);
                half f0 = (_IOR - 1.0h) / (_IOR + 1.0h);
                surface.specular = f0 * f0 * 2.0h * _SpecularLevel;
                half roughness = lerp(_Roughness, SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap, input.uv).r, _UseRoughnessMap);
                surface.smoothness = 1.0h - saturate(roughness);
                surface.normalTS = half3(0,0,1);
                surface.occlusion = 1;
                surface.alpha = 1;
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.normalWS = normal;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    data.shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                data.bakedGI = SampleSH(normal);
                data.vertexLighting = VertexLighting(input.positionWS, normal);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1,1,1,1);
                half4 color = UniversalFragmentPBR(data, surface);
                Light sun = GetMainLight(data.shadowCoord);
                // Thin leaf backlighting follows the author's diffuse normal
                // and alpha-weighted translucent lobe; it is not glass blending.
                half3 transmittedHSV = RgbToHsv(surface.albedo);
                transmittedHSV.y = saturate(transmittedHSV.y * 1.2h);
                color.rgb += HsvToRgb(transmittedHSV) * sun.color * (_Translucency * texel.a
                    * saturate(dot(-normal, sun.direction)) * sun.distanceAttenuation * sun.shadowAttenuation);
                color.rgb = MixFog(color.rgb, input.fog);
                return color;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeShadowVertex
            #pragma fragment TreeShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Varyings TreeShadowVertex(Attributes input)
            {
                Varyings output = TreeVertex(input);
                float3 direction = _LightDirection;
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    direction = normalize(_LightPosition - output.positionWS);
                #endif
                half3 normal = output.normalWS;
                if (_Cull < 0.5h && dot(normal, direction) < 0) normal = -normal;
                output.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(output.positionWS, normal, direction)));
                return output;
            }
            half4 TreeShadowFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                CoveredAlbedo(input.uv);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeVertex
            #pragma fragment TreeDepthFragment
            #pragma multi_compile_instancing
            half TreeDepthFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                CoveredAlbedo(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex TreeVertex
            #pragma fragment TreeNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 TreeNormalsFragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                CoveredAlbedo(input.uv);
                half3 normal = LeafNormal(input, IS_FRONT_VFACE(face, 1.0h, -1.0h));
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(normal);
                    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
                #else
                    return half4(normal, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
