// Colors one pixel of a lit mesh. Textures and colors are premultiplied, which means the color is already scaled by alpha.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> MeshTexture : register(t0, space2);
SamplerState MeshSampler : register(s0, space2);

#include "WorldLighting.hlsli"
#include "ColorScale.hlsli"

#ifdef HAS_HAZE
#include "Haze.hlsli"
#endif

#ifdef HAS_BRIGHT_LIGHT
#include "BrightMeshCorner.hlsli"
#define LitCorner BrightMeshCorner
#else
struct LitCorner
{
    // With smooth edges, the middle of a pixel can be outside the triangle. A centroid is always inside, so that the edge
    // does not show the other side of the texture. With one sample for each pixel, it is the middle.
    centroid float2 TextureCoordinates : TEXCOORD0;
    centroid float4 Color : TEXCOORD1;
    centroid float3 Normal : TEXCOORD2;
    centroid float3 WorldPosition : TEXCOORD3;
};
#endif

float4 main(LitCorner input) : SV_Target0
{
    float4 color = MeshTexture.Sample(MeshSampler, input.TextureCoordinates) * input.Color;

    float3 normal = normalize(input.Normal);
    float facing = saturate(dot(normal, TowardLight));
    float arriving = FindLightThatArrives(input.WorldPosition, normal, facing);
    float3 light = AmbientLight + (DirectLight * facing * arriving);

#ifdef HAS_LAMPS
    light += AddUpLamps(input.WorldPosition, normal, 0.0);
#endif

    // The color must not be scaled by its alpha while the light changes it. The small number prevents a division by 0.
    float3 surface = ToLinear(color.rgb / max(color.a, 0.0001));

#ifdef HAS_BRIGHT_LIGHT
    // Nothing is cut off at white here. The last pass does that.
    float3 brightColor = surface * (light + input.OwnLight.x) * color.a;
    float hazeShare = FindHazeShare(input.WorldPosition) * input.OwnLight.y;
    return float4(lerp(brightColor, HazeColor * color.a, hazeShare), color.a);
#else
    float4 litColor = float4(FromLinear(saturate(surface * light)) * color.a, color.a);

#ifdef HAS_HAZE
    litColor.rgb = AddHaze(litColor.rgb, litColor.a, input.WorldPosition);
#endif

    return litColor;
#endif
}
