// Places one corner of something with a mixed pattern. Every one in a batch is one instance with four corners.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

#include "PatternCorner.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

struct PatternInput
{
    // These come from PatternInstance.cs, in the same order.
    float4 BottomLeft : TEXCOORD0;
    float4 BottomRight : TEXCOORD1;
    float4 TopLeft : TEXCOORD2;
    float4 TopRight : TEXCOORD3;
    float4 Area : TEXCOORD4;
    float4 ToPattern : TEXCOORD5;
    float4 Blocks : TEXCOORD6;
    float4 Repeats : TEXCOORD7;
    float4 Motion : TEXCOORD8;
    float4 Shape : TEXCOORD9;
    float4 Shine : TEXCOORD10;
    float4 Surroundings : TEXCOORD11;
    uint4 Colors : TEXCOORD12; // The color, the hot color, and the color at the right side. Each has four bytes.
    uint4 FirstHits : TEXCOORD13;
    uint4 LastHits : TEXCOORD14;
    uint CornerNumber : SV_VertexID;
};

float4 Unpack(uint color)
{
    return float4(color & 255, (color >> 8) & 255, (color >> 16) & 255, color >> 24) / 255.0;
}

// Gives where the viewer of a perspective view is: the one place that is on all lines of sight. A flat view has none.
float4 FindViewer(float4 forward)
{
    float4 right = WorldToClip[0];
    float4 up = WorldToClip[1];

    if (dot(forward.xyz, forward.xyz) < 0.000001)
    {
        return 0.0;
    }

    float3 upByForward = cross(up.xyz, forward.xyz);
    float3 sum = (right.w * upByForward) + (up.w * cross(forward.xyz, right.xyz)) + (forward.w * cross(right.xyz, up.xyz));
    return float4(-sum / dot(right.xyz, upByForward), 1.0);
}

PatternCorner main(PatternInput input)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    uint2 side = uint2(input.CornerNumber & 1, input.CornerNumber >> 1);
    float3 bottom = side.x == 0 ? input.BottomLeft.xyz : input.BottomRight.xyz;
    float3 top = side.x == 0 ? input.TopLeft.xyz : input.TopRight.xyz;
    float3 position = side.y == 0 ? bottom : top;
    bool isBall = input.Surroundings.x > 0.0;
    float3 middle = (input.BottomLeft.xyz + input.TopRight.xyz) * 0.5;

    // Read once and before any branch, or the converter writes a pointer here, which a Mac refuses.
    float4 forward = WorldToClip[3];

    PatternCorner output;
    output.Center = isBall ? input.Area.xyz : middle;

    // A side of a band can have no length, which has no direction. Bands do not use it.
    float3 across = input.BottomRight.xyz - input.BottomLeft.xyz;
    float3 upward = input.TopLeft.xyz - input.BottomLeft.xyz;
    output.Right = across / max(length(across), 0.000001);
    output.Up = upward / max(length(upward), 0.000001);

    float3 fromCenter = position - output.Center;
    output.Place = isBall ? float2(dot(fromCenter, output.Right), dot(fromCenter, output.Up)) : lerp(input.Area.xy, input.Area.zw, float2(side));
    output.WorldPosition = position;
    output.Position = mul(WorldToClip, float4(position, 1.0));
    output.DistanceFromCamera = output.Position.w;
    output.Color = Unpack(side.x == 0 ? input.Colors.x : input.Colors.z);
    output.HotColor = Unpack(input.Colors.y);
    output.Choices = float4(input.BottomLeft.w, input.BottomRight.w, input.TopLeft.w, input.TopRight.w);
    output.ToPattern = input.ToPattern;
    output.Blocks = input.Blocks;
    output.Repeats = input.Repeats;
    output.Motion = input.Motion;
    output.Shape = input.Shape;
    output.Shine = input.Shine;
    output.Surroundings = input.Surroundings;
    output.FirstHits = input.FirstHits;
    output.LastHits = input.LastHits;
    output.Viewer = FindViewer(forward);
    output.Forward = forward;
    return output;
}
