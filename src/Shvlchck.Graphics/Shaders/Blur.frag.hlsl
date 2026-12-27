// Blurs a picture in one direction. Doing it across and then down gives an even, round blur.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> Picture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

cbuffer Blur : register(b0, space3)
{
    // These come from BlurUniforms.cs, in the same order.
    float2 Step; // The way to the next pixel, where the whole picture is 1.
    float Reach; // How many pixels the blur reaches to each side.
    float Unused;
};

// BlurredHalo.cs shrinks the picture until this is enough.
static const int MostReach = 12;

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float4 sum = 0.0;
    float weights = 0.0;

    for (int distance = -MostReach; distance <= MostReach; distance++)
    {
        // The same shape as the light of a lamp, which ends softly at the reach.
        float part = distance / (Reach + 1.0);
        float share = saturate(1.0 - (part * part));
        float weight = share * share;
        sum += Picture.SampleLevel(PictureSampler, textureCoordinates + (Step * distance), 0.0) * weight;
        weights += weight;
    }

    return sum / weights;
}
