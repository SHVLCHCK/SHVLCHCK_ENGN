// Turns the three pictures of a video, one with the brightness and two with the colors, into red, green and blue.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float> Brightness : register(t0, space2);
SamplerState BrightnessSampler : register(s0, space2);
Texture2D<float> Blue : register(t1, space2);
SamplerState BlueSampler : register(s1, space2);
Texture2D<float> Red : register(t2, space2);
SamplerState RedSampler : register(s2, space2);

cbuffer Video : register(b0, space3)
{
    // These come from VideoUniforms.cs, in the same order.
    float2 WindowSize; // How large the window is, where the video in it is 1 by 1.
    float2 Unused;
};

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float2 place = ((textureCoordinates - 0.5) * WindowSize) + 0.5;

    // Without derivatives, so these may come before the decision about the bars.
    float brightness = Brightness.SampleLevel(BrightnessSampler, place, 0.0);
    float blue = Blue.SampleLevel(BlueSampler, place, 0.0);
    float red = Red.SampleLevel(RedSampler, place, 0.0);

    if (any(place < 0.0) || any(place > 1.0))
    {
        return float4(0.0, 0.0, 0.0, 1.0);
    }

    // The standard BT.709 for television keeps black at 16, white at 235, and gray at 128 with 112 steps to each side.
    float light = ((brightness * 255.0) - 16.0) / 219.0;
    float2 colors = ((float2(blue, red) * 255.0) - 128.0) / 224.0;

    float3 color = float3(
        light + (1.5748 * colors.y),
        light - (0.1873 * colors.x) - (0.4681 * colors.y),
        light + (1.8556 * colors.x));
    return float4(saturate(color), 1.0);
}
