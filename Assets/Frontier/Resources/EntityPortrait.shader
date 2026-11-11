Shader "Frontier/Entity Portrait"
{
    Properties
    {
        [MainTexture] _BaseMap("Model albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Model tint", Color) = (1, 1, 1, 1)
        _TeamTint("Owner colour", Color) = (1, 1, 1, 1)
        _TeamTintEnabled("Enable owner colour", Float) = 0
        _TeamMaskEnabled("Team mask mode (0 off, 1 yellow, 2 texture)", Float) = 0
        _TeamMaskMap("Authored team mask", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SkinnedTeamTint.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_TeamMaskMap);
            SAMPLER(sampler_TeamMaskMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _TeamTint;
                half _TeamTintEnabled;
                half _TeamMaskEnabled;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                // Fixed broad key and fill: no world sun, fog, probes or scene lights.
                half key = saturate(dot(normal, normalize(half3(-.55, .85, 1))));
                half fill = saturate(dot(normal, normalize(half3(1, .35, -.25))));
                half light = .46h + .58h * key + .16h * fill;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half authoredMask = _TeamMaskEnabled > 1.5h && _TeamTintEnabled > 0.0h
                    ? SAMPLE_TEXTURE2D(_TeamMaskMap, sampler_TeamMaskMap, input.uv).r : 0.0h;
                albedo = FrontierApplyTeamTint(albedo, _TeamTint, _TeamTintEnabled, _TeamMaskEnabled, authoredMask);
                return half4(albedo * light, 1);
            }
            ENDHLSL
        }
    }
}
