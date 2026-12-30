// Draws what is behind the sharp distance on a picture with half as many pixels in each direction, with how blurred it is.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

#include "BackgroundBlur.hlsli"
#include "ColorScale.hlsli"

Texture2D<float4> World : register(t0, space2);
SamplerState WorldSampler : register(s0, space2);
Texture2D<float> Distances : register(t1, space2);
SamplerState DistancesSampler : register(s1, space2);

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    uint2 size;
    World.GetDimensions(size.x, size.y);
    uint2 first = uint2(textureCoordinates * ((size + 1) / 2)) * 2;
    float3 light = 0.0;
    float radius = 0.0;
    float weights = 0.0;

    for (uint corner = 0; corner < 4; corner++)
    {
        // The color of something sharp in front must not get into the blur, so it does not count.
        int3 pixel = int3(min(first + uint2(corner & 1, corner >> 1), size - 1), 0);
        float pixelRadius = FindRadius(Distances.Load(pixel));
        float weight = saturate(pixelRadius);
        float3 color = World.Load(pixel).rgb;
        light += (IsLinear > 0.0 ? color : ToLinear(color)) * weight;
        radius += pixelRadius * weight;
        weights += weight;
    }

    // One pixel here is two of the whole picture.
    return weights > 0.0 ? float4(light / weights, radius / weights * 0.5) : 0.0;
}
