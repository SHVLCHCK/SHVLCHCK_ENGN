// Lays fog and beams of light over the finished world. The result is premultiplied: its alpha says how much of the world is hidden.

#include "Air.hlsli"
#include "ColorScale.hlsli"

Texture2D<float4> Samples : register(t1, space2);
SamplerState SamplesSampler : register(s1, space2);

// Reads between the four nearest pixels of the small picture. One that belongs to something nearer or farther hardly counts.
float2 ReadSamples(int2 pixel)
{
    float2 size;
    Samples.GetDimensions(size.x, size.y);
    float own = min(ReadDistance(pixel), Farthest);
    float2 place = pixel * 0.5;
    int2 first = int2(floor(place));
    float2 share = place - first;
    float2 sum = 0.0;
    float weights = 0.0;

    for (int corner = 0; corner < 4; corner++)
    {
        int2 offset = int2(corner & 1, corner >> 1);
        int2 other = min(first + offset, int2(size) - 1);
        float2 part = lerp(1.0 - share, share, offset);
        float away = min(ReadDistance(other * 2), Farthest);
        float difference = abs(away - own) / (own * 0.04);
        float weight = ((part.x * part.y) + 0.001) / (1.0 + (difference * difference));
        sum += Samples.SampleLevel(SamplesSampler, (other + 0.5) / size, 0.0).rg * weight;
        weights += weight;
    }

    return sum / weights;
}

// Adds up the density from very far below to a height. Below the top it is 1, and above it halves again and again.
float AddUpDensity(float height)
{
    float above = max(height - FogTop, 0.0);
    return min(height, FogTop) + (FogFadeHeight * 1.442695 * (1.0 - exp2(-above / FogFadeHeight)));
}

float FindFog(ViewWay way, float lumps)
{
    float end = Eye.y + (way.Direction.y * way.Length);
    float climb = end - Eye.y;

    // On a level way the density is the same everywhere.
    float density = abs(climb) > 0.01
        ? (AddUpDensity(end) - AddUpDensity(Eye.y)) / climb
        : exp2(-max(((Eye.y + end) * 0.5) - FogTop, 0.0) / FogFadeHeight);
    float halvings = way.Length * density * FogHalvings * lerp(1.0, lumps, FogLumps);
    return FogStrength * (1.0 - exp2(-halvings));
}

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    int2 pixel = int2(textureCoordinates * PictureSize);
    float2 samples = ReadSamples(pixel);
    ViewWay way = FindWay(pixel);
    float fog = FogStrength > 0.0 ? FindFog(way, samples.g) : 0.0;

    if (IsOwnColors > 0.0)
    {
        return float4(0.0, 0.0, 0.0, fog);
    }

    // Dust sends most of the light on, and only a little of it back.
    float facing = (dot(way.Direction, TowardLight) * 0.5) + 0.5;
    float share = lerp(1.0, 0.22 + (2.6 * pow(facing, 7.0)), BeamTowardLight);
    float3 beams = BeamLight * (samples.r * share);

    if (IsLinear > 0.0)
    {
        return float4((FogColor * fog) + beams, fog);
    }

    // On the scale for the eye, light that is added to something bright changes less. Hiding a little of the world does the same.
    float3 seen = FromLinear(saturate(beams));
    float hidden = max(seen.r, max(seen.g, seen.b)) * 0.75;
    return float4((FogColor * fog * (1.0 - hidden)) + (seen * 0.85), 1.0 - ((1.0 - fog) * (1.0 - hidden)));
}
