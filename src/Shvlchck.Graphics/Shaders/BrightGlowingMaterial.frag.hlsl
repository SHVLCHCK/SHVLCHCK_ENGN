// Draws only what a mesh with a material gives off by itself, on the two pictures of what shines. It has no halo, but covers those behind it.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.
#define HAS_BRIGHT_LIGHT

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "BrightMeshCorner.hlsli"
#include "MaterialNumbers.hlsli"
#include "MaterialPatterns.hlsli"

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(BrightMeshCorner input)
{
    float4 texel = MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color;
    float3 light = 0.0;

    if (input.OwnLight.x > 0.0 || any(GlowLight > 0.0))
    {
        Covering covering = FindCovering(input.WorldPosition, normalize(input.Normal));
        light = FindPatternGlow(covering.Average);
        light += FindPatternColor(covering.Average) * ToLinear(texel.rgb / max(texel.a, 0.0001)) * input.OwnLight.x;
    }

    float hazeShare = FindHazeShare(input.WorldPosition) * input.OwnLight.y;

    OwnLight output;
    output.OwnColor = float4(light * ((1.0 - hazeShare) * texel.a), texel.a);
    output.Halo = float4(0.0, 0.0, 0.0, texel.a);
    return output;
}
