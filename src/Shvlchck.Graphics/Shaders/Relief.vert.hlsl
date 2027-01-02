// Places one corner of something with a raised edge, such as the frame of a card. Every one in a batch is one instance.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

#include "ReliefCorner.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

cbuffer ViewerPlace : register(b1, space1)
{
    float4 Viewer; // The place of the viewer with a last number of 1, or the direction to the viewer with 0.
};

struct ReliefInput
{
    // These come from ReliefInstance.cs, in the same order.
    float4 CenterAndSeed : TEXCOORD0;
    float4 RightAndDepth : TEXCOORD1;
    float4 UpAndBevel : TEXCOORD2;
    float4 Form : TEXCOORD3;
    float4 LightAndReach : TEXCOORD4;
    float4 SignArea : TEXCOORD5;
    float4 Pattern : TEXCOORD6;
    float4 Shine : TEXCOORD7;
    float4 BandPlace : TEXCOORD8;
    float4 BandDirection : TEXCOORD9;
    uint4 Colors : TEXCOORD10; // The color, the second color, the color of the glow and the one of the band. Each has four bytes.
    uint4 Kinds : TEXCOORD11; // The shape, the material, the pattern, and how much one sees of it.
    uint CornerNumber : SV_VertexID;
};

float4 Unpack(uint color)
{
    return float4(color & 255, (color >> 8) & 255, (color >> 16) & 255, color >> 24) / 255.0;
}

ReliefCorner main(ReliefInput input)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    float2 corner = (float2(input.CornerNumber & 1, input.CornerNumber >> 1) * 2.0) - 1.0;
    float2 place = corner * (input.Form.xy + input.LightAndReach.w);
    float3 right = input.RightAndDepth.xyz;
    float3 up = input.UpAndBevel.xyz;
    float3 front = cross(right, up);
    float3 position = input.CenterAndSeed.xyz + (right * place.x) + (up * place.y);
    float3 toViewer = Viewer.w > 0.5 ? Viewer.xyz - position : Viewer.xyz;
    float3 toLight = input.LightAndReach.xyz - position;

    ReliefCorner output;
    output.Position = mul(WorldToClip, float4(position, 1.0));
    output.PlaceAndBand = float4(place, dot(position - input.BandPlace.xyz, input.BandDirection.xyz) / input.BandPlace.w, 0.0);

    // All light is worked out as the thing sees it: to its right, to its top, and away from its front.
    output.ToViewer = float3(dot(toViewer, right), dot(toViewer, up), dot(toViewer, front));
    output.ToLight = float3(dot(toLight, right), dot(toLight, up), dot(toLight, front));
    output.Form = input.Form;
    output.Edge = float4(input.RightAndDepth.w, input.UpAndBevel.w, input.LightAndReach.w, input.CenterAndSeed.w);
    output.SignArea = input.SignArea;
    output.Pattern = input.Pattern;
    output.Shine = input.Shine;
    output.Color = Unpack(input.Colors.x);
    output.SecondColor = Unpack(input.Colors.y);
    output.GlowColor = Unpack(input.Colors.z).rgb;
    output.BandColor = float4(Unpack(input.Colors.w).rgb, input.BandDirection.w);
    output.Kinds = input.Kinds;
    return output;
}
