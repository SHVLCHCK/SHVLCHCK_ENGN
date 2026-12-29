// Mixes 4 by 4 neighbors of AirSamples.frag.hlsl, which began at 16 different places. Those that belong to something nearer or farther do not count.

#include "Air.hlsli"

Texture2D<float4> Samples : register(t1, space2);
SamplerState SamplesSampler : register(s1, space2);

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float2 size;
    Samples.GetDimensions(size.x, size.y);
    int2 pixel = int2(textureCoordinates * size);
    float own = min(ReadDistance(pixel * 2), Farthest);
    float2 sum = 0.0;
    float weights = 0.0;

    for (int y = -2; y < 2; y++)
    {
        for (int x = -2; x < 2; x++)
        {
            int2 other = clamp(pixel + int2(x, y), 0, int2(size) - 1);
            float away = min(ReadDistance(other * 2), Farthest);
            float weight = 1.0 / (1.0 + (abs(away - own) / (own * 0.04)));
            weight *= weight;
            sum += Samples.SampleLevel(SamplesSampler, (other + 0.5) / size, 0.0).rg * weight;
            weights += weight;
        }
    }

    return float4(sum / weights, 0.0, 1.0);
}
