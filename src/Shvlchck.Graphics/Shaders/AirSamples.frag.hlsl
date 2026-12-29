// Walks along the way of the view through the air, on a picture with half as many pixels in each direction. Red is how much of the way has the
// light of the sun, and green is how dense the fog is there because of its lumps. Each pixel begins its walk at another place, and the
// next pass mixes 16 neighbors, which began at 16 different ones.

#include "Air.hlsli"
#include "PictureNoise.hlsli"

Texture2D<float> ShadowMap : register(t1, space2);
SamplerComparisonState ShadowSampler : register(s1, space2);

static const int BeamSteps = 24;
static const int FogSteps = 10;

// Gives 16 different numbers from 0 to 1 for 4 by 4 neighbors, with far numbers side by side. They stay the same in each picture.
float FindStart(uint2 pixel)
{
    uint x = pixel.x & 3;
    uint y = pixel.y & 3;
    uint mixed = x ^ y;
    uint order = ((mixed & 1) << 3) | ((y & 1) << 2) | (mixed & 2) | ((y & 2) >> 1);
    return (order + 0.5) / 16.0;
}

// Gives how much of the light arrives at a place in the air.
float FindLight(float3 place)
{
    float3 inMap = mul(WorldToShadow, float4(place, 1.0)).xyz;
    float2 center = float2(0.5 + (inMap.x * 0.5), 0.5 - (inMap.y * 0.5));
    float arrives = ShadowMap.SampleCmpLevelZero(ShadowSampler, center, inMap.z);

    // The map covers a ball around the camera's target. Shadows fade at its edge, as they do on things.
    float fromTarget = length(float3(inMap.xy, (inMap.z * 2.0) - 1.0));
    return lerp(arrives, 1.0, saturate((fromTarget - 0.9) / 0.1));
}

float FindDust(float3 place)
{
    float2 first = (place.xz * 0.9) + (place.y * float2(0.7, -0.5)) + (DustSeconds * float2(0.05, 0.03));
    float2 second = (place.xz * 2.3) + (place.y * float2(-1.1, 1.7)) - (DustSeconds * float2(0.06, -0.08));
    float lumps = (FindSoftLumps(first, 71) * 0.6) + (FindSoftLumps(second, 72) * 0.4);
    return lerp(1.0, 2.0 * smoothstep(0.25, 0.75, lumps), BeamDust);
}

float FindBeams(ViewWay way, float start)
{
    float length = min(way.Length, BeamReach);
    float sum = 0.0;

    for (int index = 0; index < BeamSteps; index++)
    {
        float along = (index + start) / BeamSteps;
        float3 place = Eye + (way.Direction * (along * length));

        // The beams get weaker toward the end of their reach, so that nobody sees where they end.
        float left = 1.0 - (along * length / BeamReach);
        float light = FindLight(place) * left;
        sum += BeamDust > 0.0 ? light * FindDust(place) : light;
    }

    return sum * 2.0 * length / (BeamSteps * BeamReach);
}

float FindFogLumps(ViewWay way, float start)
{
    // Most of what one sees of the fog is in front of where it has halved a color three times.
    float length = min(way.Length, 3.0 / FogHalvings);
    float sum = 0.0;
    float weights = 0.0001;

    for (int index = 0; index < FogSteps; index++)
    {
        float3 place = Eye + (way.Direction * (length * (index + start) / FogSteps));
        float weight = exp2(-max(place.y - FogTop, 0.0) / FogFadeHeight);
        float2 onLumps = (place.xz - FogOffset) * LumpsPerUnit;
        float up = place.y * LumpsPerUnit;

        // The smaller lumps move faster, so that the banks change their shape.
        float lumps = (FindSoftLumps(onLumps + (up * float2(0.6, 0.4)), 81) * 0.62)
            + (FindSoftLumps((onLumps * 2.3) - (FogOffset * LumpsPerUnit * 0.7) + (up * float2(-0.9, 1.3)), 82) * 0.38);
        sum += weight * smoothstep(0.28, 0.72, lumps) * 2.0;
        weights += weight;
    }

    return sum / weights;
}

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    uint2 pixel = uint2(textureCoordinates * ceil(PictureSize * 0.5));
    ViewWay way = FindWay(int2(pixel) * 2);
    float start = FindStart(pixel);
    float beams = any(BeamLight > 0.0) ? FindBeams(way, start) : 0.0;
    float lumps = FogStrength > 0.0 && FogLumps > 0.0 ? FindFogLumps(way, start) : 1.0;
    return float4(beams, lumps, 0.0, 1.0);
}
