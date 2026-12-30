// Colors one pixel of the sky by how high above the horizon the viewer looks there.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

cbuffer Sky : register(b0, space3)
{
    // These come from SkyUniforms.cs, in the same order.
    float4 TopColor;
    float4 HorizonColor;
    float4 GroundColor;
    float HalvingsPerDegree; // How often each degree away from the horizon halves what is left of its color.
    float3 Unused;
#ifdef HAS_BRIGHT_LIGHT
    float3 TowardSun;
    float SunRadius; // In radians.
    float3 SunLight; // On the linear scale, and 0 without a sun.
    float UnusedBySun;
#endif
};

#ifdef HAS_BRIGHT_LIGHT

#include "ColorScale.hlsli"

// Gives the light of the sun. Its edge is as soft as one pixel.
float3 FindSun(float3 direction)
{
    float angle = 2.0 * asin(min(length(direction - TowardSun) * 0.5, 1.0));
    float softness = max(fwidth(angle), 0.00001);
    return SunLight * saturate(((SunRadius - angle) / softness) + 0.5);
}

#endif

float4 main(float3 direction : TEXCOORD0) : SV_Target0
{
    float height = degrees(asin(clamp(normalize(direction).y, -1.0, 1.0)));
    float horizonShare = exp2(-abs(height) * HalvingsPerDegree);
    float4 farColor = height >= 0.0 ? TopColor : GroundColor;
    float3 color = lerp(farColor.rgb, HorizonColor.rgb, horizonShare);

#ifdef HAS_BRIGHT_LIGHT
    color = ToLinear(color) + FindSun(normalize(direction));
#endif

    return float4(color, 1.0);
}
