#ifndef FRONTIER_SKINNED_TEAM_TINT_INCLUDED
#define FRONTIER_SKINNED_TEAM_TINT_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// Inputs and output use the project's working color space. In a Linear project,
// both inputs are linear RGB; the caller supplies teamTint without another tint
// or texture multiplication. Gamma projects pass gamma RGB instead.
half3 FrontierApplyTeamTint(half3 linearAlbedo, half4 teamTint,
    half tintEnabled, half maskEnabled, half authoredMask)
{
    half enabled = saturate(tintEnabled) * saturate(maskEnabled);
    if (enabled <= 0.0h)
        return linearAlbedo;

#if defined(UNITY_COLORSPACE_GAMMA)
    half3 srgbAlbedo = saturate(linearAlbedo);
    half3 sourceLinear = SRGBToLinear(max(linearAlbedo, 0.0h));
    half3 tintLinear = SRGBToLinear(max(teamTint.rgb, 0.0h));
#else
    half3 srgbAlbedo = saturate(LinearToSRGB(max(linearAlbedo, 0.0h)));
    half3 sourceLinear = max(linearAlbedo, 0.0h);
    half3 tintLinear = max(teamTint.rgb, 0.0h);
#endif

    half mask = saturate(authoredMask);
    if (maskEnabled < 1.5h)
    {
        // Older jackets select the original yellow-green cuff and collar cloth.
        float3 hsv = RgbToHsv(float3(srgbAlbedo));
        float hueDegrees = hsv.x * 360.0;
        mask = half(smoothstep(50.0, 55.0, hueDegrees)
            * (1.0 - smoothstep(75.0, 80.0, hueDegrees))
            * smoothstep(0.65, 0.75, hsv.y));
    }
    mask *= enabled;
    if (mask <= 0.0h)
        return linearAlbedo;

    // Keep texture shading as a scalar, so a blue team does not multiply the
    // source yellow's near-zero blue channel and turn the facing black.
    half sourceValue = max(sourceLinear.r, max(sourceLinear.g, sourceLinear.b));
    // Recover the dye on shaded folds at strategy scale. Preserve the
    // authored mask so leather, skin and metal keep their original colour.
    half3 replacement = tintLinear * (sourceValue + .53h * sourceValue * (1.0h - saturate(sourceValue)));
#if defined(UNITY_COLORSPACE_GAMMA)
    replacement = LinearToSRGB(replacement);
#endif
    return lerp(linearAlbedo, replacement, mask);
}

#endif
