// What a drop or a flake passes from its corners to its pixels.

static const int ShapeStreak = 0;
static const int ShapeRing = 1;
static const int ShapeSplash = 2;
static const int ShapeBall = 3;
static const int ShapeFlake = 4;
static const int ShapeAsh = 5;

struct FallingCorner
{
    float2 Place : TEXCOORD0; // From -1 to 1 on the quad.
    float3 WorldPosition : TEXCOORD1;
    nointerpolation float4 Light : TEXCOORD2; // Its color on the linear scale, and how much it hides.
    nointerpolation float3 Shape : TEXCOORD3; // Which shape, how old a splash is from 0 to 1, and a number by chance.
    float4 Position : SV_Position;
};
