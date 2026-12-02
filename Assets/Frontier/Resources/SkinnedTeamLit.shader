Shader "Frontier/SkinnedTeamLit"
{
    Properties
    {
        _TeamTint("Team Tint", Color) = (1,1,1,1)
        _TeamTintEnabled("Team Tint Enabled", Float) = 0
        _TeamMaskEnabled("Team mask mode (0 off, 1 yellow, 2 texture)", Float) = 0
        _TeamMaskMap("Authored team mask", 2D) = "black" {}
        _RifleGreen("Rifle green coat", Float) = 0
        _WardrobeDye("Military cloth dye", Color) = (1,1,1,1)
        _WardrobeDyeEnabled("Military cloth dye enabled", Float) = 0
        _LegwearDye("Legwear cloth or leather color", Color) = (1,1,1,1)
        _LegwearDyeEnabled("Legwear color enabled", Float) = 0
        _LegwearReference("Original legwear luminance", Float) = 0.35

        // Specular vs Metallic workflow
        _WorkflowMode("WorkflowMode", Float) = 1.0

        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)

        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5

        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0

        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap("Metallic", 2D) = "white" {}

        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _SpecGlossMap("Specular", 2D) = "white" {}

        [ToggleOff] _SpecularHighlights("Specular Highlights", Float) = 1.0
        [ToggleOff] _EnvironmentReflections("Environment Reflections", Float) = 1.0
        [ToggleOff] _ScreenSpaceReflections("Screen Space Reflections", Float) = 1.0
        [ToggleOff] _ScreenSpaceReflectionsContributeTransparent("Screen Space Reflections Contribute Transparent", Float) = 1.0

        _BumpScale("Scale", Float) = 1.0
        _BumpMap("Normal Map", 2D) = "bump" {}

        _Parallax("Scale", Range(0.005, 0.08)) = 0.005
        _ParallaxMap("Height Map", 2D) = "black" {}

        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        _OcclusionMap("Occlusion", 2D) = "white" {}

        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}

        _DetailMask("Detail Mask", 2D) = "white" {}
        _DetailAlbedoMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _DetailAlbedoMap("Detail Albedo x2", 2D) = "linearGrey" {}
        _DetailNormalMapScale("Scale", Range(0.0, 2.0)) = 1.0
        [Normal] _DetailNormalMap("Normal Map", 2D) = "bump" {}

        // SRP batching compatibility for Clear Coat (Not used in Lit)
        [HideInInspector] _ClearCoatMask("_ClearCoatMask", Float) = 0.0
        [HideInInspector] _ClearCoatSmoothness("_ClearCoatSmoothness", Float) = 0.0

        // Blending state
        _Surface("__surface", Float) = 0.0
        _Blend("__blend", Float) = 0.0
        _Cull("__cull", Float) = 2.0
        [ToggleUI] _AlphaClip("__clip", Float) = 0.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _SrcBlendAlpha("__srcA", Float) = 1.0
        [HideInInspector] _DstBlendAlpha("__dstA", Float) = 0.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
        [HideInInspector] _BlendModePreserveSpecular("_BlendModePreserveSpecular", Float) = 1.0
        [HideInInspector] _AlphaToMask("__alphaToMask", Float) = 0.0
        [HideInInspector] _AddPrecomputedVelocity("_AddPrecomputedVelocity", Float) = 0.0
        [HideInInspector] _XRMotionVectorsPass("_XRMotionVectorsPass", Float) = 1.0

        [ToggleUI] _ReceiveShadows("Receive Shadows", Float) = 1.0
        // Editmode props
        _QueueOffset("Queue offset", Float) = 0.0

        // ObsoleteProperties
        [HideInInspector] _MainTex("BaseMap", 2D) = "white" {}
        [HideInInspector] _Color("Base Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _GlossMapScale("Smoothness", Float) = 0.0
        [HideInInspector] _Glossiness("Smoothness", Float) = 0.0
        [HideInInspector] _GlossyReflections("EnvironmentReflections", Float) = 0.0

        [HideInInspector][NoScaleOffset]unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            ZWrite [_ZWrite]
            Cull [_Cull]
            AlphaToMask [_AlphaToMask]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment

            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _PARALLAXMAP
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local _ _DETAIL_MULX2 _DETAIL_SCALED
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _ _ALPHAPREMULTIPLY_ON _ALPHAMODULATE_ON
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local_fragment _SPECULAR_SETUP

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            // Retain URP 17.6's complete Lit surface setup. Rename only its
            // initializer, then wrap the albedo before the stock lighting pass.
            #define InitializeStandardLitSurfaceData FrontierInitializeOriginalLitSurfaceData
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #undef InitializeStandardLitSurfaceData
            #include "SkinnedTeamTint.hlsl"

            // Per-renderer overrides use MaterialPropertyBlock; keep the stock
            // UnityPerMaterial layout unchanged for the reused depth passes.
            half4 _TeamTint;
            half _TeamTintEnabled;
            half _TeamMaskEnabled;
            half _RifleGreen;
            half4 _WardrobeDye;
            half _WardrobeDyeEnabled;
            half4 _LegwearDye;
            half _LegwearDyeEnabled;
            half _LegwearReference;
            TEXTURE2D(_TeamMaskMap);
            SAMPLER(sampler_TeamMaskMap);

            void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData surfaceData)
            {
                FrontierInitializeOriginalLitSurfaceData(uv, surfaceData);
                if (_RifleGreen > 0.0h)
                {
                    // Recolor the original scarlet cloth, leaving yellow team
                    // facings, pale straps and sewn metal buttons intact.
                    half3 cloth = surfaceData.albedo;
                    half scarlet = smoothstep(0.12h, 0.55h, (cloth.r - cloth.g) / max(cloth.r, 0.001h));
                    scarlet *= smoothstep(0.025h, 0.10h, cloth.r);
                    half3 green = cloth.r * half3(0.15h, 0.39h, 0.23h);
                    surfaceData.albedo = lerp(cloth, green, scarlet * _RifleGreen);
                }
                if (_WardrobeDyeEnabled > 0.0h)
                {
                    half dyeMask = SAMPLE_TEXTURE2D(_TeamMaskMap, sampler_TeamMaskMap, uv).g;
                    surfaceData.albedo *= lerp(half3(1,1,1), _WardrobeDye.rgb, dyeMask);
                }
                if (_LegwearDyeEnabled > 0.0h)
                {
                    // Preserve the original fabric shading without carrying a
                    // donor uniform's red or blue into every civilization.
                    half shade = dot(surfaceData.albedo, half3(0.2126h, 0.7152h, 0.0722h));
                    shade = clamp(shade / max(_LegwearReference, 0.01h), 0.25h, 1.5h);
                    surfaceData.albedo = _LegwearDye.rgb * shade;
                }
                half authoredMask = _TeamMaskEnabled > 1.5h && _TeamTintEnabled > 0.0h
                    ? SAMPLE_TEXTURE2D(_TeamMaskMap, sampler_TeamMaskMap, uv).r : 0.0h;
                surfaceData.albedo = FrontierApplyTeamTint(surfaceData.albedo,
                    _TeamTint, _TeamTintEnabled, _TeamMaskEnabled, authoredMask);
            }

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }

        // Tint changes only albedo; silhouettes, alpha and tangent-space normals
        // keep the same URP Lit shadow/depth behavior and material inputs.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
    CustomEditor "UnityEditor.Rendering.Universal.ShaderGUI.LitShader"
}
