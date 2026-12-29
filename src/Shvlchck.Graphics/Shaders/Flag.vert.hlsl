// Makes one corner of the cloth of a flag. FlagUniforms.cs explains its shape and works out the same, and a test compares the two.
// SDL's rules for Direct3D 12: the uniform buffers of a vertex shader are in space1.

#include "FoliageCorner.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer Flag : register(b1, space1)
{
    // These come from FlagUniforms.cs, in the same order.
    float3 UpperCorner;
    float Length;
    float2 Direction;
    float Height;
    float Droop;
    float Waving;
    float Phase;
    float Folds;
    float WaveRadians;
    float4 Tint;
};

static const int Columns = 28;
static const int Rows = 10;

// Adds up the pieces of cloth from the pole to a column. Down is from 0 to 1.
float3 FindPlace(int column, float down)
{
    float3 along = float3(Direction.x, 0.0, Direction.y);
    float3 across = float3(-Direction.y, 0.0, Direction.x);
    float3 place = UpperCorner - float3(0.0, down * Height, 0.0);

    for (int index = 0; index < column; index++)
    {
        float way = (float(index) + 0.5) / float(Columns);
        float droop = Droop * smoothstep(0.0, 0.2, way);
        float turn = Waving * min(way * 2.5, 1.0) * sin((WaveRadians * way) - Phase + (down * 0.8));
        turn += Folds * 1.1 * sin((down * 9.0) + (way * 2.0));
        float3 level = (along * cos(turn)) + (across * sin(turn));
        place += ((level * cos(droop)) - float3(0.0, sin(droop), 0.0)) * (Length / float(Columns));
    }

    return place;
}

FoliageCorner main(uint corner : SV_VertexID)
{
    // Two triangles for each square of a net.
    static const int2 InSquare[6] = { int2(0, 0), int2(0, 1), int2(1, 1), int2(0, 0), int2(1, 1), int2(1, 0) };
    int square = int(corner / 6u);
    int2 place = int2(square % Columns, square / Columns) + InSquare[corner % 6u];
    float down = float(place.y) / float(Rows);

    float3 worldPosition = FindPlace(place.x, down);
    int before = max(place.x - 1, 0);
    float3 alongCloth = FindPlace(before + 2, down) - FindPlace(before, down);
    float3 downCloth = FindPlace(place.x, down + 0.05) - FindPlace(place.x, down - 0.05);

    return CreateCorner(WorldToClip, worldPosition, float2(float(place.x) / float(Columns), down), Tint.rgb, normalize(cross(downCloth, alongCloth)));
}
