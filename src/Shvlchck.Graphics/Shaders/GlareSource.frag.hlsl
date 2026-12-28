// Finds the light that is so bright that it glares, on a picture with half as many pixels in each direction.

#include "WorldLight.hlsli"

// A tiny thing that is brighter than this glares no more than one with this brightness.
static const float MostGlare = 100.0;

float3 FindGlaringLight(float2 textureCoordinates)
{
    float3 lamps = Lamps.SampleLevel(LampsSampler, textureCoordinates, 0.0).rgb;
    float3 light = FindLightInWorld(textureCoordinates, lamps) * FindBrightness();
    float brightest = max(light.r, max(light.g, light.b));
    float glaring = min(max(brightest - GlareFrom, 0.0), MostGlare);
    return light * (glaring / max(brightest, 0.0001));
}

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    // One pixel here covers four of the world. Each is read in its middle, because the sampler does not mix them.
    float2 worldSize;
    World.GetDimensions(worldSize.x, worldSize.y);
    float2 pixel = 1.0 / worldSize;
    float3 sum = 0.0;

    for (int corner = 0; corner < 4; corner++)
    {
        float2 offset = float2(corner & 1, corner >> 1) - 0.5;
        sum += FindGlaringLight(textureCoordinates + (offset * pixel));
    }

    return float4(sum / 4.0, 0.0);
}
