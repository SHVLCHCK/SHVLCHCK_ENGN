// How much of the sky straight above a place is open. Below a roof, everything stays dry.
// A shader says before in which places its picture of the roofs is, as RoofPicture and RoofSampler.

// The edge of what is dry is this wide, because the wind and splashes carry some of the rain there.
static const float SoftEdge = 0.16;

static const int LooksUp = 8;
static const float2 WaysToLook[LooksUp] =
{
    float2(0.35, 0.10), float2(-0.42, 0.28), float2(0.12, -0.55), float2(-0.20, -0.30),
    float2(0.80, 0.50), float2(-0.85, 0.40), float2(0.62, -0.75), float2(-0.60, -0.80),
};

float FindOpenSky(WeatherNow weather, float3 position, float3 normal, int looks)
{
    // A look to the side can meet the same slope a little higher up. That is no roof. In front of a wall, no look goes back into it.
    float edge = max(SoftEdge, weather.RoofPixel * 1.2);
    float slope = min(length(normal.xz) / max(abs(normal.y), 0.25), 2.0);
    float3 from = position + (normal * (edge + (weather.RoofPixel * 1.6)));
    float height = from.y + 0.05 + (slope * weather.RoofPixel);
    float sum = 0.0;

    for (int index = 0; index < looks; index++)
    {
        float2 place = from.xz + (WaysToLook[index] * edge);
        sum += FindRoof(RoofPicture, RoofSampler, weather, place) <= height ? 1.0 : 0.0;
    }

    return sum / looks;
}
