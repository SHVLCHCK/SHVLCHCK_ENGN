// Brings the eyes of the player a little nearer to the brightness of the world. It draws on a single pixel.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> WorldBrightness : register(t0, space2);
SamplerState WorldBrightnessSampler : register(s0, space2);
Texture2D<float> Eyes : register(t1, space2);
SamplerState EyesSampler : register(s1, space2);

cbuffer Adapting : register(b0, space3)
{
    // These come from EyeUniforms.cs, in the same order.
    float Strength;
    float MostDarker; // As a power of 2, like the next one.
    float MostBrighter;
    float ShareToDark; // How much of the way to the goal the eyes go when it got darker.
    float ShareToBright;
    float3 Unused;
};

// A world that is as bright as this on average looks the same as without adapting. It is what a gray card in a photo has.
static const float UsualBrightness = 0.18;

float main() : SV_Target0
{
    float wished = (log2(UsualBrightness) - WorldBrightness.Load(int3(0, 0, 0)).r) * Strength;
    float goal = clamp(wished, -MostDarker, MostBrighter);
    float now = Eyes.Load(int3(0, 0, 0));
    return lerp(now, goal, goal > now ? ShareToDark : ShareToBright);
}
