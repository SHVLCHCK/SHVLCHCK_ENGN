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
};

float4 main(float3 direction : TEXCOORD0) : SV_Target0
{
    float height = degrees(asin(clamp(normalize(direction).y, -1.0, 1.0)));
    float horizonShare = exp2(-abs(height) * HalvingsPerDegree);
    float4 farColor = height >= 0.0 ? TopColor : GroundColor;
    return float4(lerp(farColor.rgb, HorizonColor.rgb, horizonShare), 1.0);
}
