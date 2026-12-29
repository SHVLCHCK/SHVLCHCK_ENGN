// Places one corner of something that is painted by a formula. Every one in a batch is one instance with four corners.
// SDL's rules for Direct3D 12: inputs are named TEXCOORD<location>, and the uniform buffers of a vertex shader are in space1.

#include "PaintingCorner.hlsli"

cbuffer Scene : register(b0, space1)
{
    float4x4 WorldToClip;
};

#ifdef HAS_LIGHT
#include "LampLight.hlsli"

// Meshes keep their place in the slot before this one.
cbuffer Lighting : register(b2, space1)
{
    // These come from LampLightUniforms.cs, in the same order.
    float4x4 WorldToShadow;
    float3 TowardLight;
    float ShadowPixelSize;
    float3 DirectLight;
    float Unused1;
    float3 AmbientLight;
    float Unused2;
    float LampCount;
    float3 Unused3;
    LampLight Lamps[32];
};

// Light goes through a cloud, so its far side is not dark.
static const float CloudSoftness = 0.45;

// How far a corner looks to the side. Together, the corners look like the front of a ball.
static const float RoundnessOfCorners = 0.8;

#endif

struct PaintingInput
{
    // These come from PaintingInstance.cs, in the same order.
    float4 BottomLeft : TEXCOORD0;
    float4 BottomRight : TEXCOORD1;
    float4 TopLeft : TEXCOORD2;
    float4 TopRight : TEXCOORD3;
    float4 Area : TEXCOORD4;
    float4 Blocks : TEXCOORD5;
    float4 BlockStart : TEXCOORD6;
    float4 Look : TEXCOORD7;
    float4 Shine : TEXCOORD8;
    float4 Color : TEXCOORD9;
    float4 GlowColor : TEXCOORD10;
    float4 HotColor : TEXCOORD11;
    float Turned : TEXCOORD12;
    uint CornerNumber : SV_VertexID;
};

#ifdef HAS_LIGHT

// Lamps are added up for each corner and not for each pixel, because many clouds cover each other.
float3 FindLampLight(float3 position, float3 right, float3 up, float2 corner)
{
    float3 normal = normalize(cross(right, up) + (((right * corner.x) + (up * corner.y)) * RoundnessOfCorners));
    float3 sum = 0.0;

    for (int index = 0; index < int(LampCount); index++)
    {
        ArrivingLight arriving = FindArrivingLight(Lamps[index], position);
        sum += arriving.Light * FindShareOfFacing(dot(normal, arriving.Toward), CloudSoftness);
    }

    return sum;
}

#endif

#ifdef ON_SURFACE

// Gives where the viewer of a perspective view is: the one place that is on all lines of sight.
float3 FindEye()
{
    float4 right = WorldToClip[0];
    float4 up = WorldToClip[1];
    float4 forward = WorldToClip[3];
    float3 upByForward = cross(up.xyz, forward.xyz);
    float3 sum = (right.w * upByForward) + (up.w * cross(forward.xyz, right.xyz)) + (forward.w * cross(right.xyz, up.xyz));
    return -sum / dot(right.xyz, upByForward);
}

#endif

static const int LinesInFront = 12;

PaintingCorner main(PaintingInput input)
{
    // The four corners in the order of a triangle strip: bottom left, bottom right, top left, top right.
    uint2 side = uint2(input.CornerNumber & 1, input.CornerNumber >> 1);
    float3 bottom = side.x == 0 ? input.BottomLeft.xyz : input.BottomRight.xyz;
    float3 top = side.x == 0 ? input.TopLeft.xyz : input.TopRight.xyz;
    float3 position = side.y == 0 ? bottom : top;

    PaintingCorner output;
#ifndef ON_SURFACE
    output.Place = lerp(input.Area.xy, input.Area.zw, float2(side));
#endif
    output.WorldPosition = position;
    output.Position = mul(WorldToClip, float4(position, 1.0));

    // With a perspective view, this is the distance straight along the view. With a flat one, it is always 1.
    output.DistanceFromCamera = output.Position.w;
    output.Numbers = float4(input.BottomLeft.w, input.BottomRight.w, input.TopLeft.w, input.TopRight.w);

    // Lines around the picture lie in front of everything, or the ground would hide half of them. So nothing makes them soft either.
    if ((int)input.BottomLeft.w == LinesInFront)
    {
        output.Position.z = output.Position.w * 0.99999;
        output.Numbers.w = 0.0;
    }

    output.Blocks = input.Blocks;
    output.BlockStart = input.BlockStart;
    output.Look = input.Look;
    output.Shine = input.Shine;
    output.Color = input.Color;
    output.GlowColor = input.GlowColor;
    output.HotColor = input.HotColor;
    output.Turned = input.Turned;
#ifdef ON_SURFACE
    output.Eye = FindEye();
    output.Surface = input.Area;
#elif defined(HAS_LIGHT)
    // A band can have a side without a length, which has no direction.
    float3 across = (input.BottomRight.xyz + input.TopRight.xyz) - (input.BottomLeft.xyz + input.TopLeft.xyz);
    float3 upward = (input.TopLeft.xyz + input.TopRight.xyz) - (input.BottomLeft.xyz + input.BottomRight.xyz);
    output.Right = across / max(length(across), 0.000001);
    output.Up = upward / max(length(upward), 0.000001);
    output.LampLight = FindLampLight(position, output.Right, output.Up, (float2(side) * 2.0) - 1.0);
#endif
    return output;
}
