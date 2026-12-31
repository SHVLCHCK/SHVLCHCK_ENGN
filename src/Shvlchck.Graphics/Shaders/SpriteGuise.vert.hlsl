// Places one corner of a sprite in a guise. A broken signal needs room beside the sprite, because its rows slip out of it.

#include "Silhouette.hlsli"
#include "PartOfFigure.hlsli"

struct GuiseCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    float4 Color : TEXCOORD1;
    nointerpolation float4 TextureArea : TEXCOORD2;
    float3 WorldPosition : TEXCOORD3;
    float3 Normal : TEXCOORD4;
    float4 Position : SV_Position;
};

GuiseCorner main(uint cornerNumber : SV_VertexID)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right. Without room beside it, all of this
    // is exactly what Sprite.vert.hlsl does.
    float2 size = float2(abs(Size.x) < 0.000001 ? 0.000001 : Size.x, abs(Size.y) < 0.000001 ? 0.000001 : Size.y);
    float2 corner = ((float2(cornerNumber & 1, cornerNumber >> 1) - 0.5) * (1.0 + (2.0 * Width / abs(size)))) + 0.5;
    float2 offset = (corner - 0.5) * Size;
    float2 turned = TurnOnSprite(offset, Rotation);

    if (LastTurn != 0.0)
    {
        // A piece of a figure is stretched before it turns.
        turned = TurnOnSprite(float2(turned.x, turned.y * (1.0 + ExtraHeight)), LastTurn) / float2(1.0, 1.0 + ExtraHeight);
    }

    uint facing = uint(Facing);
    float3 position = PlaceOnFigure(Center, turned, facing, ToFigure, ExtraHeight);

    GuiseCorner output;
    output.Position = mul(WorldToClip, float4(position, 1.0));
    output.TextureCoordinates = lerp(TextureArea.xy, TextureArea.zw, float2(corner.x, 1.0 - corner.y));
    output.TextureArea = TextureArea;
    output.WorldPosition = position;
    output.Color = float4(Color.rgb * Color.a, Color.a);

    // The visible side looks to the viewer. The second place of these lists is for what faces the camera.
    float3 normal = cross(RightOf[facing].xyz, UpOf[facing].xyz);
    output.Normal = dot(normal, cross(RightOf[1].xyz, UpOf[1].xyz)) < 0.0 ? -normal : normal;
    return output;
}
