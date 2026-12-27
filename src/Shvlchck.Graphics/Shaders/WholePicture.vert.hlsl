// Covers the whole picture with one large triangle, and says for each place where it is on another picture.

struct PictureCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    float4 Position : SV_Position;
};

PictureCorner main(uint cornerNumber : SV_VertexID)
{
    // Two of the corners are outside of the picture: (-1, -1), (3, -1) and (-1, 3).
    float2 place = float2((cornerNumber & 1) * 4.0, (cornerNumber >> 1) * 4.0) - 1.0;

    PictureCorner output;
    output.TextureCoordinates = float2(0.5 + (place.x * 0.5), 0.5 - (place.y * 0.5));
    output.Position = float4(place, 0.0, 1.0);
    return output;
}
