// Spreads each point of the background over a disk. Nothing sharp in front spreads, and nothing spreads over it.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

#include "BackgroundBlur.hlsli"

// Red, green and blue on the linear scale, and how far the point spreads in pixels of this picture. 0 is something sharp.
Texture2D<float4> Background : register(t0, space2);
SamplerState BackgroundSampler : register(s0, space2);

static const int Points = 48;

// Turning each point by this angle after the one before spreads them evenly, like the seeds of a sunflower.
static const float GoldenAngle = 2.39996323;

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float4 middle = Background.SampleLevel(BackgroundSampler, textureCoordinates, 0.0);

    if (middle.a <= 0.0)
    {
        return 0.0;
    }

    float2 size;
    Background.GetDimensions(size.x, size.y);
    float reach = middle.a * RadiusShare;
    float3 sum = middle.rgb;
    float weights = 1.0;

    for (int index = 0; index < Points; index++)
    {
        float away = reach * sqrt((index + 0.5) / Points);
        float2 offset;
        sincos(index * GoldenAngle, offset.y, offset.x);
        float2 place = textureCoordinates + (offset * away / size);

        // Beyond the edge of the picture there is nothing to see.
        bool isInside = all(place >= 0.0) && all(place <= 1.0);
        float4 other = Background.SampleLevel(BackgroundSampler, place, 0.0);

        // A point that is less blurred than this place spreads only as far as its own disk.
        float weight = isInside && other.a > 0.0 ? saturate((other.a * RadiusShare) - away + 1.0) : 0.0;
        sum += other.rgb * weight;
        weights += weight;
    }

    return float4(sum / weights, middle.a);
}
