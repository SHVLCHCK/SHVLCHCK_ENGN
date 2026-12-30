// Puts the finished world together: its colors, the light, what shines by itself, the halos, the mood, the dark corners and a flash.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "ColorScale.hlsli"

#ifdef HAS_BRIGHT_LIGHT

#include "WorldLight.hlsli"
#include "ScreenLight.hlsli"

Texture2D<float4> Halos : register(t4, space2);
SamplerState HalosSampler : register(s4, space2);
Texture2D<float4> Glare : register(t5, space2);
SamplerState GlareSampler : register(s5, space2);

// Less glare than this cannot be seen, and its pattern would only disturb plain colors.
static const float LeastGlare = 0.0005;

#else

Texture2D<float4> World : register(t0, space2);
SamplerState WorldSampler : register(s0, space2);

// The part of the world's colors that comes from sprites which shine by themselves.
Texture2D<float4> OwnColors : register(t1, space2);
SamplerState OwnColorsSampler : register(s1, space2);

Texture2D<float4> Lamps : register(t2, space2);
SamplerState LampsSampler : register(s2, space2);
Texture2D<float4> Halos : register(t3, space2);
SamplerState HalosSampler : register(s3, space2);

cbuffer Effects : register(b0, space3)
{
    // These come from EffectsUniforms.cs, in the same order.
    float3 LightEverywhere;
    float HaloStrength;
    float3 MoodTint;
    float Colorfulness;
    float4 Flash;
    float Contrast;
    float DarkCorners;
    float HasSoftLight; // 1 when lamps in space shine, whose light is soft and shows rings as well.
    float BlackAndWhite; // How much of the picture is only black and white. Below 0, both are swapped.
};

#endif

// Dark corners start at this part of the way from the middle to a corner.
static const float CornerStart = 0.4;

// How bright each color looks to the eye.
static const float3 EyeWeights = float3(0.2126, 0.7152, 0.0722);

// A screen has only 256 steps for each color, which would show as rings in soft light. This moves each pixel up or down by less
// than half a step, in a pattern of 8 by 8 pixels that never moves.
float FindPatternOffset(uint2 pixel)
{
    uint x = pixel.x ^ pixel.y;
    uint y = pixel.y;
    uint order = ((x & 1) << 5) | ((y & 1) << 4) | ((x & 2) << 2) | ((y & 2) << 1) | ((x & 4) >> 1) | ((y & 4) >> 2);
    return (((order + 0.5) / 64.0) - 0.5) / 255.0;
}

// Gives the finished color of the world at one place of the picture, and how much of its light is uneven.
float4 FindFinishedColor(float2 textureCoordinates, out float3 unevenLight)
{
#ifdef HAS_BRIGHT_LIGHT
    float3 lamps = Lamps.Sample(LampsSampler, textureCoordinates).rgb;
    float brightness = FindBrightness();
    float3 halo = Halos.Sample(HalosSampler, textureCoordinates).rgb * (HaloStrength * brightness);
    float3 glare = Glare.Sample(GlareSampler, textureCoordinates).rgb * GlareStrength;
    float alpha = World.Sample(WorldSampler, textureCoordinates).a;
    float3 light = (FindLightInWorld(textureCoordinates, lamps) * brightness) + halo + glare;
    float3 color = FromLinear(ShowOnScreen(light, WhiteFrom));
    unevenLight = lamps + halo + max(glare - LeastGlare, 0.0) + HasSoftLight;
#else
    float4 world = World.Sample(WorldSampler, textureCoordinates);
    float3 ownColor = OwnColors.Sample(OwnColorsSampler, textureCoordinates).rgb;
    float3 lamps = Lamps.Sample(LampsSampler, textureCoordinates).rgb;
    float3 halo = Halos.Sample(HalosSampler, textureCoordinates).rgb * HaloStrength;

    // The light changes only what does not shine by itself.
    float3 surface = ToLinear(max(world.rgb - ownColor, 0.0));
    float3 color = FromLinear(saturate(surface * (LightEverywhere + lamps))) + ownColor;
    color = FromLinear(saturate(ToLinear(color) + halo));
    float alpha = world.a;
    unevenLight = lamps + halo + HasSoftLight;
#endif

    color *= MoodTint;
    color = lerp(dot(color, EyeWeights).xxx, color, Colorfulness);
    color = saturate(((color - 0.5) * Contrast) + 0.5);

    return float4(color, alpha);
}

// Gives how bright the picture is on the whole, from a few places all over it.
float FindUsualLight()
{
    const int PlacesAcross = 4;
    float sum = 0.0;

    for (int index = 0; index < PlacesAcross * PlacesAcross; index++)
    {
        float2 place = (float2(index % PlacesAcross, index / PlacesAcross) + 0.5) / float(PlacesAcross);
        float3 unused;
        sum += dot(FindFinishedColor(place, unused).rgb, EyeWeights);
    }

    return sum / float(PlacesAcross * PlacesAcross);
}

// Gives white where a color is brighter than the picture usually is, and black elsewhere. Only the width of a pixel lies between them.
float3 MakeBlackAndWhite(float3 color)
{
    float light = dot(color, EyeWeights) - clamp(FindUsualLight(), 0.06, 0.8);
    float white = saturate((light / max(fwidth(light), 0.004)) + 0.5);
    return BlackAndWhite < 0.0 ? 1.0 - white : white;
}

float4 main(float2 textureCoordinates : TEXCOORD0, float4 position : SV_Position) : SV_Target0
{
    float3 unevenLight;
    float4 finished = FindFinishedColor(textureCoordinates, unevenLight);
    float3 color = finished.rgb;

    // The middle of the picture is 0 and each corner is 1.
    float fromMiddle = length((textureCoordinates * 2.0) - 1.0) / sqrt(2.0);
    float corner = DarkCorners * smoothstep(CornerStart, 1.0, fromMiddle);
    color = lerp(color * (1.0 - corner), Flash.rgb, Flash.a);

    // Where the light is even, colors stay exactly as they are.
    bool isEven = !any(unevenLight) && corner == 0.0;
    color += isEven ? 0.0 : FindPatternOffset(uint2(position.xy));

    if (BlackAndWhite != 0.0)
    {
        color = lerp(color, MakeBlackAndWhite(color), abs(BlackAndWhite));
    }

    return float4(color, finished.a);
}
