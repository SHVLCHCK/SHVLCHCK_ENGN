// Draws only what a mesh gives off by itself, on the two pictures of what shines. A mesh has no halo, but covers those behind it.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.
#define HAS_BRIGHT_LIGHT

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "BrightMeshCorner.hlsli"

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(BrightMeshCorner input)
{
    float4 light = ToLight(MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color);
    float hazeShare = FindHazeShare(input.WorldPosition) * input.OwnLight.y;

    OwnLight output;
    output.OwnColor = float4(light.rgb * input.OwnLight.x * (1.0 - hazeShare), light.a);
    output.Halo = float4(0.0, 0.0, 0.0, light.a);
    return output;
}
