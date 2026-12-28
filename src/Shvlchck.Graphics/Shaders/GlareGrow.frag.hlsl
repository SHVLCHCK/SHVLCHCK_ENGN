// Draws a picture softly at twice the size. The graphics card adds it to the picture that is there.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> Picture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

cbuffer Growing : register(b0, space3)
{
    // These come from GlareRenderer.cs, in the same order.
    float Share; // How strong it is, compared with the picture that it is added to.
    float3 Unused;
};

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float2 size;
    Picture.GetDimensions(size.x, size.y);
    float4 sum = 0.0;

    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            // The middle counts four times, the sides twice and the corners once.
            float weight = (2 - abs(x)) * (2 - abs(y));
            sum += Picture.SampleLevel(PictureSampler, textureCoordinates + (float2(x, y) / size), 0.0) * weight;
        }
    }

    return sum * (Share / 16.0);
}
