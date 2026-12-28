// Puts the blurred background behind the sharp things, on a picture of the whole size.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

#include "BackgroundBlur.hlsli"
#include "ColorScale.hlsli"

Texture2D<float4> World : register(t0, space2);
SamplerState WorldSampler : register(s0, space2);
Texture2D<float> Distances : register(t1, space2);
SamplerState DistancesSampler : register(s1, space2);
Texture2D<float4> Background : register(t2, space2);
SamplerState BackgroundSampler : register(s2, space2);

// The blurred picture has fewer pixels, so it takes over only where the blur is wide enough to hide that.
static const float SharpRadius = 0.5;
static const float BlurredRadius = 2.0;

// Reads between the four nearest pixels, without those that belong to something sharp.
float4 ReadBackground(float2 position)
{
    int2 size;
    Background.GetDimensions(size.x, size.y);
    float2 place = (position * 0.5) - 0.5;
    int2 first = int2(floor(place));
    float2 share = place - first;
    float3 sum = 0.0;
    float weights = 0.0;

    for (int corner = 0; corner < 4; corner++)
    {
        int2 offset = int2(corner & 1, corner >> 1);
        float4 color = Background.Load(int3(clamp(first + offset, 0, size - 1), 0));
        float2 part = lerp(1.0 - share, share, offset);
        float weight = color.a > 0.0 ? (part.x * part.y) + 0.0001 : 0.0;
        sum += color.rgb * weight;
        weights += weight;
    }

    return weights > 0.0 ? float4(sum / weights, 1.0) : 0.0;
}

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float2 size;
    World.GetDimensions(size.x, size.y);
    float2 position = textureCoordinates * size;
    int3 pixel = int3(position, 0);
    float4 world = World.Load(pixel);
    float share = smoothstep(SharpRadius, BlurredRadius, FindRadius(Distances.Load(pixel)));

    if (share <= 0.0)
    {
        return world;
    }

    float4 background = ReadBackground(position);
    float3 sharp = IsLinear > 0.0 ? world.rgb : ToLinear(world.rgb);
    float3 light = lerp(sharp, background.rgb, share * background.a);
    return float4(IsLinear > 0.0 ? light : FromLinear(light), world.a);
}
