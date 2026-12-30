// Draws a picture at half the size and a little softer, so that something small and bright does not flicker while it moves.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

Texture2D<float4> Picture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    float2 size;
    Picture.GetDimensions(size.x, size.y);
    float4 sum = 0.0;

    // Reading between four pixels gives their average, so this reads 16 of them.
    for (int corner = 0; corner < 4; corner++)
    {
        float2 offset = (float2(corner & 1, corner >> 1) * 2.0) - 1.0;
        sum += Picture.SampleLevel(PictureSampler, textureCoordinates + (offset / size), 0.0);
    }

    return sum / 4.0;
}
