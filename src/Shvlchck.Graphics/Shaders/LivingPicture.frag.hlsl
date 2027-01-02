// Colors one pixel of a picture that moves a little by itself. LivingPictureUniforms.cs works out all that changes with time.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "ColorScale.hlsli"

Texture2D<float4> PictureTexture : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

cbuffer LivingNumbers : register(b2, space3)
{
    // These come from LivingPictureUniforms.cs, in the same order.
    float4 Region;
    float4 Inside;
    float4 View; // The middle, which part one sees, and the width for a height of 1.
    float4 Ripple; // The form, the strength, the turns from top to bottom, and the turns that went by.
    float4 Tint;
    float4 GlowColor;
    float4 Numbers; // The reach of the glow, how bright the lights are, how strong their halo is, and the time.
    float4 ShineColor;
    float4 ShinePlace;
    float4 BitColor; // And the form.
    float4 BitEdgeColor; // And how many there are.
    float4 Eyes[4];
    float4 EyeColors[4];
    float4 Bits[16];
};

static const int IsHeat = 1; // LivingRippleForm in LivingPictureLook.cs
static const int IsSway = 2;

static const int IsBubble = 1; // LivingBitForm
static const int IsLeaf = 2;
static const int IsWisp = 3;

// Gives how far the picture is bent at a place, at most 1 in each direction.
float2 FindBend(float2 at)
{
    int form = int(Ripple.x);
    float waves = Ripple.z;
    float turn = Ripple.w;

    if (form == IsSway)
    {
        // The lower edge stands still, and what is higher follows a little later.
        float height = 1.0 - at.y;
        float swing = sin(turn - (height * waves) + (at.x * 1.3));
        return float2(swing * height * height, 0.12 * swing * height);
    }

    if (form == IsHeat)
    {
        float uneven = sin((at.x * waves * 0.7) + (turn * 0.31)) * 1.9;
        float rising = sin((at.y * waves) + turn + uneven);
        float finer = sin((at.y * waves * 2.3) + (turn * 1.7) - (at.x * waves * 1.1));
        return float2((rising * 0.65) + (finer * 0.35), rising * finer * 0.5);
    }

    float first = sin((at.y * waves) + turn + (at.x * 2.1));
    float second = sin((((at.x * 0.8) - (at.y * 0.6)) * waves) - (turn * 0.73));
    return float2((first * 0.7) + (second * 0.3), (second * 0.6) + (first * 0.2));
}

struct Bit
{
    float3 Light;
    float4 Cover; // What is solid, scaled by its alpha.
};

// Gives what one small thing does to a pixel. The way from its middle is in sizes of the thing.
Bit FindLookOfBit(float2 way, int index)
{
    Bit bit;
    bit.Light = 0.0;
    bit.Cover = 0.0;
    int form = int(BitColor.w);
    float distance = length(way);

    if (form == IsBubble)
    {
        float soft = max(fwidth(way.x), 0.08);
        float ring = smoothstep(0.55, 0.95 - soft, distance) * (1.0 - smoothstep(1.0 - soft, 1.0, distance));
        float spot = saturate(1.0 - (length(way - float2(-0.38, 0.42)) * 4.0));
        bit.Light = (BitEdgeColor.rgb * (ring * 0.75)) + (BitColor.rgb * (spot + (0.10 * step(distance, 1.0))));
        return bit;
    }

    if (form == IsLeaf)
    {
        float turn = (Numbers.w * 0.9) + (index * 2.4);
        float sine, cosine;
        sincos(turn, sine, cosine);
        float2 turned = float2((way.x * cosine) + (way.y * sine), (way.y * cosine) - (way.x * sine));

        // While it tumbles, one sees it from the side now and then.
        float broad = 0.5 * max(abs(sin((turn * 1.3) + index)), 0.25);
        float edge = broad * (1.0 - (turned.x * turned.x));
        float soft = max(fwidth(way.x), 0.05);
        float covered = saturate((edge - abs(turned.y)) / soft) * step(abs(turned.x), 1.0);
        float vein = saturate(1.0 - (abs(turned.y) / (soft * 1.2)));
        bit.Cover = float4(lerp(BitColor.rgb, BitEdgeColor.rgb, max(vein * 0.6, abs(turned.y) / max(edge, 0.01))), 1.0) * covered;
        return bit;
    }

    if (form == IsWisp)
    {
        // A tail follows it, and swings.
        float below = max(-way.y, 0.0);
        float2 bent = float2(way.x + (sin((way.y * 1.6) + (Numbers.w * 2.0) + index) * 0.35 * below), way.y > 0.0 ? way.y : way.y * 0.33);
        float soft = saturate(1.0 - length(bent));
        bit.Light = lerp(BitEdgeColor.rgb, BitColor.rgb, soft) * (soft * soft);
        return bit;
    }

    float core = saturate(1.0 - distance);
    float around = saturate(1.0 - (distance / 3.0));
    bit.Light = (BitColor.rgb * smoothstep(0.0, 0.7, core)) + (BitEdgeColor.rgb * (around * around * around * 0.5));
    return bit;
}

struct LivingLook
{
    float3 Seen; // Without what shines.
    float3 Shining;
    float Alpha;
};

LivingLook FindLook(float2 place)
{
    float aspect = View.w;
    float2 at = View.xy + ((place - 0.5) * View.z);
    at += FindBend(place) * Ripple.y;
    float4 color = PictureTexture.Sample(PictureSampler, clamp(Region.xy + (at * Region.zw), Inside.xy, Inside.zw));
    float3 seen = color.rgb / max(color.a, 0.0001);

    // The glow belongs to the picture and moves with it. Light takes away from what is missing to white, so nothing gets too bright.
    float2 fromMiddle = (at - 0.5) * float2(aspect, 1.0);
    float near = saturate(1.0 - (length(fromMiddle) / Numbers.x));
    float3 glow = GlowColor.rgb * (GlowColor.w * near * near * (3.0 - (2.0 * near)));
    seen += glow * (1.0 - seen);

    float3 shining = 0.0;

    for (int eyeIndex = 0; eyeIndex < 4; eyeIndex++)
    {
        float4 eye = Eyes[eyeIndex];

        if (eye.w > 0.0)
        {
            float away = length((at - eye.xy) * float2(aspect, 1.0)) / eye.z;
            float middle = saturate(1.0 - away);
            float around = saturate(1.0 - (away / 3.5));
            shining += ((EyeColors[eyeIndex].rgb * ((middle * 0.8) + (around * around * around * 0.45))) + (middle * middle * 0.35)) * eye.w;
        }
    }

    float2 onPicture = float2(place.x * aspect, 1.0 - place.y);

    for (int bitIndex = 0; bitIndex < int(BitEdgeColor.w); bitIndex++)
    {
        float4 thing = Bits[bitIndex];
        Bit bit = FindLookOfBit((onPicture - thing.xy) / thing.z, bitIndex);
        seen = lerp(seen, bit.Cover.rgb / max(bit.Cover.a, 0.0001), bit.Cover.a * thing.w);
        shining += bit.Light * thing.w;
    }

    if (ShineColor.w > 0.0)
    {
        // Bright places catch more of it, as on printed foil.
        float along = dot(onPicture - float2(aspect * 0.5, 0.5), ShinePlace.xy) - ShinePlace.z;
        float band = saturate(1.0 - (abs(along) / ShinePlace.w));
        float streak = saturate(1.0 - (abs(along + (ShinePlace.w * 1.25)) / (ShinePlace.w * 0.2)));
        float brightness = dot(seen, float3(0.299, 0.587, 0.114));
        shining += ShineColor.rgb * (ShineColor.w * ((band * band * (3.0 - (2.0 * band))) + (streak * 0.35)) * (0.45 + (0.55 * brightness)));
    }

    LivingLook look;
    look.Seen = seen * Tint.rgb;
    look.Shining = saturate(shining) * Tint.rgb;
    look.Alpha = color.a * Tint.a;
    return look;
}

#ifdef FINDS_WHAT_SHINES

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(float2 place : TEXCOORD0)
{
    LivingLook look = FindLook(place);
    float strongest = max(look.Shining.r, max(look.Shining.g, look.Shining.b));
    float3 light = ToLinear(look.Shining) * look.Alpha;
    OwnLight output;
#ifdef HAS_BRIGHT_LIGHT
    output.OwnColor = float4(light * Numbers.y, look.Alpha);
    output.Halo = float4(light * (max(Numbers.y, 1.0) * Numbers.z), look.Alpha);
#else
    float3 lit = look.Seen + (look.Shining * (1.0 - look.Seen));
    output.OwnColor = float4(lit * (strongest * min(Numbers.y, 1.0) * look.Alpha), look.Alpha);
    output.Halo = float4(light * Numbers.z, look.Alpha);
#endif
    return output;
}

#else

float4 main(float2 place : TEXCOORD0) : SV_Target0
{
    LivingLook look = FindLook(place);
#ifdef HAS_BRIGHT_LIGHT
    return float4((ToLinear(look.Seen) + (ToLinear(look.Shining) * max(Numbers.y, 1.0))) * look.Alpha, look.Alpha);
#else
    return float4((look.Seen + (look.Shining * (1.0 - look.Seen))) * look.Alpha, look.Alpha);
#endif
}

#endif
