// What FlatFalling.vert.hlsl gives to FlatFalling.frag.hlsl, and the numbers that both have.

struct FlatFallingCorner
{
    float2 Place : TEXCOORD0; // In the world.
    nointerpolation float4 Drop : TEXCOORD1; // Its middle, and half of its width and its length.
    nointerpolation float4 Way : TEXCOORD2; // Where it goes, what it looks like, and how much of its time on the ground is over.
    nointerpolation float3 Own : TEXCOORD3; // What makes it different, how blurred it is, and how much of it is seen.
    nointerpolation float4 Color : TEXCOORD4;
    float4 Position : SV_Position;
};

// These are the numbers in FlatDrop.cs.
static const int ShapeStreak = 0;
static const int ShapeFlake = 1;
static const int ShapeSplash = 2;
static const int ShapeBall = 3;
