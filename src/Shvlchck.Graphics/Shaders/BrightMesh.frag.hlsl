// Colors one pixel of a mesh without a light, on the linear scale, where a color can be brighter than white.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.
#define HAS_BRIGHT_LIGHT

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#include "ColorScale.hlsli"
#include "Haze.hlsli"
#include "BrightMeshCorner.hlsli"

float4 main(BrightMeshCorner input) : SV_Target0
{
    float4 light = ToLight(MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color);
    float hazeShare = FindHazeShare(input.WorldPosition) * input.OwnLight.y;
    light.rgb = lerp(light.rgb * max(input.OwnLight.x, 1.0), HazeColor * light.a, hazeShare);
    return light;
}
