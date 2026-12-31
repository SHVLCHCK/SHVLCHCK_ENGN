// Places one corner of a sprite whose shape is drawn in one color. For an edge, the sprite needs room around it.

#include "Silhouette.hlsli"
#include "PartOfFigure.hlsli"

struct SilhouetteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    nointerpolation float2 Step : TEXCOORD2; // The width of the edge in the texture.
    float4 Color : TEXCOORD3;
    float4 Position : SV_Position;
};

SilhouetteCorner main(uint cornerNumber : SV_VertexID)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    float2 corner = (float2(cornerNumber & 1, cornerNumber >> 1) * 2.0) - 1.0;
    float2 offset = corner * ((abs(Size) * 0.5) + Width);

    // A sprite without a width or height cannot be seen, but it must not divide by 0.
    float2 size = float2(abs(Size.x) < 0.000001 ? 0.000001 : Size.x, abs(Size.y) < 0.000001 ? 0.000001 : Size.y);
    float2 inPicture = (offset / size) + 0.5;
    float2 areaSize = TextureArea.zw - TextureArea.xy;

    SilhouetteCorner output;
    output.Position = PlaceCloser(PlaceOnFigure(Center, TurnOnSprite(offset, Rotation), uint(Facing), ToFigure, ExtraHeight));

    // Y points up in the world and down in a texture.
    output.TextureCoordinates = TextureArea.xy + (areaSize * float2(inPicture.x, 1.0 - inPicture.y));
    output.TextureArea = TextureArea;
    output.Step = areaSize * Width / abs(size);
    output.Color = Color;
    return output;
}
