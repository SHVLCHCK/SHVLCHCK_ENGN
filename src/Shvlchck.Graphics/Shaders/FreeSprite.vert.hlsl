// Places one corner of a sprite that is turned in any direction or has sharp edges. Every sprite in a batch is one instance.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

struct FreeSpriteInput
{
    // These come from FreeSpriteInstance.cs, in the same order.
    float3 Center : TEXCOORD0;
    float3 Right : TEXCOORD1;
    float3 Up : TEXCOORD2;
    float4 TextureArea : TEXCOORD3;
    float4 Tint : TEXCOORD4;
    float4 Outline : TEXCOORD5;
    float2 Edge : TEXCOORD6;
    float2 Glow : TEXCOORD7;
    uint CornerNumber : SV_VertexID;
};

struct FreeSpriteCorner
{
    float2 TextureCoordinates : TEXCOORD0;
    nointerpolation float4 TextureArea : TEXCOORD1;
    nointerpolation float4 Tint : TEXCOORD2;
    nointerpolation float4 Outline : TEXCOORD3;
    nointerpolation float2 Edge : TEXCOORD4;
    nointerpolation float2 Glow : TEXCOORD5;
    float4 Position : SV_Position;
};

FreeSpriteCorner main(FreeSpriteInput input)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    float2 corner = float2(input.CornerNumber & 1, input.CornerNumber >> 1);
    float3 position = input.Center + (input.Right * (corner.x - 0.5)) + (input.Up * (corner.y - 0.5));

    FreeSpriteCorner output;
    output.Position = mul(WorldToClip, float4(position, 1.0));
    output.TextureCoordinates = lerp(input.TextureArea.xy, input.TextureArea.zw, float2(corner.x, 1.0 - corner.y));
    output.TextureArea = input.TextureArea;
    output.Tint = float4(input.Tint.rgb * input.Tint.a, input.Tint.a);
    output.Outline = float4(input.Outline.rgb * input.Outline.a, input.Outline.a);
    output.Edge = input.Edge;
    output.Glow = input.Glow;
    return output;
}
