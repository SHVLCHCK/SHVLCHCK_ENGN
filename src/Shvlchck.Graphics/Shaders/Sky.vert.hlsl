// Covers the whole picture with one large triangle, and says for each place which way the viewer looks there.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

cbuffer View : register(b0, space1)
{
    // These come from SkyViewUniforms.cs, in the same order.
    float4 Middle;
    float4 ToRightEdge;
    float4 ToTopEdge;
};

struct SkyCorner
{
    float3 Direction : TEXCOORD0;
    float4 Position : SV_Position;
};

SkyCorner main(uint cornerNumber : SV_VertexID)
{
    // Two of the corners are outside of the picture: (-1, -1), (3, -1) and (-1, 3).
    float2 place = float2((cornerNumber & 1) * 4.0, (cornerNumber >> 1) * 4.0) - 1.0;

    SkyCorner output;
    output.Direction = Middle.xyz + (ToRightEdge.xyz * place.x) + (ToTopEdge.xyz * place.y);
    output.Position = float4(place, 0.0, 1.0);
    return output;
}
