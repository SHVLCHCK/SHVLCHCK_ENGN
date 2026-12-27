// Draws a picture at half the size. Reading exactly between four pixels gives their average.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

Texture2D<float4> Picture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

float4 main(float2 textureCoordinates : TEXCOORD0) : SV_Target0
{
    return Picture.Sample(PictureSampler, textureCoordinates);
}
