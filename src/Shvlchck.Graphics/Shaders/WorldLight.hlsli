// How bright each place of the finished world is, for the passes that turn it into what a screen can show. Everything here is on the
// linear scale.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> World : register(t0, space2);
SamplerState WorldSampler : register(s0, space2);

// The part of the world's light that comes from things which shine by themselves.
Texture2D<float4> OwnColors : register(t1, space2);
SamplerState OwnColorsSampler : register(s1, space2);

Texture2D<float4> Lamps : register(t2, space2);
SamplerState LampsSampler : register(s2, space2);

// A single pixel: how the eyes of the player have adapted, as a power of 2. It is 0 when they always see the same.
Texture2D<float> Eyes : register(t3, space2);
SamplerState EyesSampler : register(s3, space2);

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
    float Brightness;
    float WhiteFrom;
    float GlareFrom;
    float GlareStrength;
};

// The light changes only what does not shine by itself.
float3 FindLightInWorld(float2 textureCoordinates, float3 lamps)
{
    float3 world = World.SampleLevel(WorldSampler, textureCoordinates, 0.0).rgb;
    float3 ownColor = OwnColors.SampleLevel(OwnColorsSampler, textureCoordinates, 0.0).rgb;
    return (max(world - ownColor, 0.0) * (LightEverywhere + lamps)) + ownColor;
}

// Gives how much brighter the picture is than the world.
float FindBrightness()
{
    // Reading it with a sampler keeps its place on a Mac, where a texture without one would get the first place.
    return Brightness * exp2(Eyes.SampleLevel(EyesSampler, float2(0.5, 0.5), 0.0));
}
