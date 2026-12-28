// Measures how bright the world is, on a small picture. The numbers are powers of 2, because that is how the eye compares light.

#include "WorldLight.hlsli"

// How bright each color looks to the eye.
static const float3 EyeWeights = float3(0.2126, 0.7152, 0.0722);

// Something darker than this counts as this dark, so that a black background does not decide everything.
static const float Darkest = 0.001;

// As many places in each direction for one pixel of the small picture.
static const int Places = 4;

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float2 pixel = float2(ddx(textureCoordinates.x), ddy(textureCoordinates.y));
    float sum = 0.0;

    for (int index = 0; index < Places * Places; index++)
    {
        float2 offset = ((float2(index % Places, index / Places) + 0.5) / Places) - 0.5;
        float2 place = textureCoordinates + (offset * pixel);
        float3 lamps = Lamps.SampleLevel(LampsSampler, place, 0.0).rgb;
        sum += log2(max(dot(FindLightInWorld(place, lamps), EyeWeights), Darkest));
    }

    return float4((sum / (Places * Places)).xxx, 1.0);
}
