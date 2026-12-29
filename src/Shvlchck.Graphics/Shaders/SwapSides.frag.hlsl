// Puts a drawn view on one side of the picture of the surroundings. The graphics card sees those sides from outside, so left and right are
// swapped.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> View : register(t0, space2);
SamplerState ViewSampler : register(s0, space2);

cbuffer Numbers : register(b0, space3)
{
    // These come from SurroundingsRenderer.cs, in the same order.
    float MostLight;
    float3 Unused;
};

float4 main(float2 place : TEXCOORD0) : SV_Target0
{
    return float4(min(View.Sample(ViewSampler, float2(1.0 - place.x, place.y)).rgb, MostLight), 1.0);
}
