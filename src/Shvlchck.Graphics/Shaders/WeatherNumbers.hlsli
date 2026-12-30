// How wet and how white the world is, and where its roofs are.

struct WeatherNow
{
    // These come from WeatherUniforms.cs, in the same order.
    float2 RoofMiddle; // The X and Z in the middle of the picture of the roofs.
    float RoofReach;
    float RoofTop;
    float RoofDepth;
    float RoofPixel;
    float SeaHeight;
    float Cover;
    float3 SnowColor; // On the linear scale.
    float Wetness;
    float Puddles;
    float Rain;
    float Seconds;
    float HasMirror;
    float4 MirrorArea; // The smallest X and Z, and the largest ones.
    float MirrorHeight;
    float Unused;
    float2 PictureSize;
};

// Where nothing is, there is no roof either.
static const float NoRoof = -1000000.0;

// Gives how high the highest thing at a place is. It needs the picture of the roofs.
float FindRoof(Texture2D<float> roofs, SamplerState roofSampler, WeatherNow weather, float2 place)
{
    float2 onPicture = 0.5 + ((place - weather.RoofMiddle) / (2.0 * weather.RoofReach));

    if (any(onPicture < 0.0) || any(onPicture > 1.0))
    {
        return weather.SeaHeight;
    }

    float depth = roofs.SampleLevel(roofSampler, onPicture, 0.0);
    return max(depth > 0.0 ? weather.RoofTop - ((1.0 - depth) * weather.RoofDepth) : NoRoof, weather.SeaHeight);
}
