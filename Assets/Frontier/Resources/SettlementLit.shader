Shader "Frontier/Settlement Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Relief", Float) = 1
        _MetallicGlossMap("Reflectance", 2D) = "white" {}
        _OcclusionMap("Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion strength", Float) = 1
        _Smoothness("Smoothness", Float) = 0.22
        _Metallic("Metallic", Float) = 0
        _DetailAlbedoMap("Weathering", 2D) = "gray" {}
        [HideInInspector] _Surface("Surface type", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _AlphaToMask("Alpha to mask", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "Settlement"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment SettlementFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_local_fragment _ _STONEWORK _ROOFING _PANES
            #pragma multi_compile_local_fragment _ _SCANNED_SURFACE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #define _NORMALMAP 1
            #if defined(_SCANNED_SURFACE)
                #define _METALLICSPECGLOSSMAP 1
                #define _OCCLUSIONMAP 1
            #endif
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 SettlementFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);
                InputData lighting;
                InitializeInputData(input, surface.normalTS, lighting);
                InitializeBakedGIData(input, lighting);
                float3 p = TransformWorldToObject(input.positionWS);
                #if defined(_PANES)
                    // Broad sky reflection above a darker sill. The faint
                    // highlight travels with the camera, not the window frame.
                    half3 reflected = reflect(-lighting.viewDirectionWS, lighting.normalWS);
                    half ribbon = 1 - smoothstep(.02h, .20h, abs(reflected.y + .53h + reflected.x * .24h));
                    half sky = smoothstep(.025h, .50h, input.uv.y);
                    surface.albedo *= .42h + .64h * sky;
                    surface.emission += half3(.022h,.044h,.055h) * (sky + ribbon * 1.32h);
                    surface.smoothness = .66h;
                #else
                    // Continuous in object space, including across adjoining
                    // modules whose individual textures start at a corner.
                    float2 uv = p.xz * .41 + p.y * float2(.143, .283);
                    half3 grain = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, uv).rgb;
                    half variation = (grain.r - .5h) * .36h + (grain.g - .5h) * .39h + (grain.b - .5h) * .18h;
                    half dirt = 1 - smoothstep(.19h, .55h + grain.g * .82h, p.y);
                    half vertical = saturate(1 - abs(input.normalWS.y));
                    half underside = saturate(-input.normalWS.y);
                    half exposure = 1 + variation - .21h * underside;
                    #if defined(_STONEWORK)
                        // Broken mineral bands and damp lime at ground level.
                        half damp = saturate(dirt * (.46h + grain.r) * (.43h + .57h * vertical));
                        exposure -= damp * .38h;
                        surface.albedo *= lerp(half3(1,1,1),half3(.97h,.916h,.79h), damp);
                        surface.smoothness = saturate(surface.smoothness + damp * .095h + variation * .26h);
                    #elif defined(_ROOFING)
                        half lichen = smoothstep(.51h, .89h, grain.r * .65h + grain.g * .35h);
                        exposure += variation * .56h;
                        surface.albedo *= lerp(half3(1,1,1),half3(.80h,.93h,.75h),lichen);
                        surface.smoothness = saturate(surface.smoothness - .12h * lichen);
                    #else
                        exposure -= .30h * dirt;
                    #endif
                    surface.albedo *= max(.33h,exposure);
                    surface.occlusion *= saturate(1 - dirt * .24h - .29h * underside);
                #endif
                half4 lit = UniversalFragmentPBR(lighting, surface);
                return half4(MixFog(lit.rgb, lighting.fogCoord), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
