// Shows the picture behind it from a place a little to the side, so that the picture looks bent.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

Texture2D<float4> PictureBehind : register(t0, space2);
SamplerState PictureSampler : register(s0, space2);

// The second picture of a pass that draws on two of them, such as the one for what shines.
Texture2D<float4> SecondPictureBehind : register(t1, space2);
SamplerState SecondPictureSampler : register(s1, space2);

// How far away the solid things are.
Texture2D<float> Distances : register(t2, space2);
SamplerState DistancesSampler : register(s2, space2);

cbuffer Bend : register(b2, space3)
{
    // These come from BendUniforms.cs, in the same order.
    float2 HalfSize; // In units of the world, as everything without a note.
    float Strength;
    float Shape;
    float RingWidth; // As a part of the radius.
    float WaveLength;
    float Seconds;
    float BlockSize; // How large a pixel of the art is, or 0 without pixel art.
    float2 BlockStart; // Where the blocks begin, seen from the center.
    float PixelsPerUnit; // Of the picture, where the bend is.
    float OwnDistance;
    float Softness; // How far something solid must be behind the bend to be bent fully, or 0 when there is nothing solid.
    float3 Unused;
};

static const float Ring = 1.0;
static const float Pi = 3.14159265;

// How fast the waves of heat rise, in their own lengths each second.
static const float RisingWaves = 1.4;

// Gives a number from 0 to 1 that looks like chance, but is always the same for a place.
float FindChance(int2 place)
{
    uint number = (uint(place.x) * 374761393u) + (uint(place.y) * 668265263u);
    number = (number ^ (number >> 13)) * 1274126177u;
    return ((number ^ (number >> 16)) & 0xFFFFFF) / 16777215.0;
}

// Gives soft hills and valleys from -1 to 1.
float FindHill(float2 place)
{
    int2 corner = int2(floor(place));
    float2 share = place - corner;
    share = share * share * share * ((share * ((share * 6.0) - 15.0)) + 10.0);
    float bottom = lerp(FindChance(corner), FindChance(corner + int2(1, 0)), share.x);
    float top = lerp(FindChance(corner + int2(0, 1)), FindChance(corner + int2(1, 1)), share.x);
    return (lerp(bottom, top, share.y) * 2.0) - 1.0;
}

// Heat swings mostly to the sides. It is strongest near the bottom, and ends softly on all sides.
float2 FindHeat(float2 fromCenter)
{
    float2 part = fromCenter / HalfSize;
    float sides = 1.0 - smoothstep(0.4, 1.0, abs(part.x));
    float height = smoothstep(-1.0, -0.6, part.y) * (1.0 - smoothstep(-0.4, 1.0, part.y));
    float2 place = fromCenter / WaveLength;
    float2 slow = place - float2(0.0, Seconds * RisingWaves);
    float2 fast = (place * 2.1) - float2(7.3, Seconds * RisingWaves * 3.1);
    float2 swing = float2(
        FindHill(slow) + (0.5 * FindHill(fast)),
        0.4 * (FindHill(slow + 31.7) + (0.5 * FindHill(fast + 17.9))));
    return swing * (Strength * sides * height);
}

// A ring looks like the edge of a lens: what is behind it moves outward.
float2 FindRing(float2 fromCenter)
{
    float2 part = fromCenter / HalfSize;
    float radius = length(part);
    float across = saturate((radius - (1.0 - RingWidth)) / RingWidth);
    float wave = sin(across * Pi);
    return radius > 0.0001 ? -normalize(fromCenter) * (Strength * wave * wave) : 0.0;
}

// Shortens a way so that it goes at most half as far as the edge of the picture. What is there gets wider toward the edge, but nothing from
// beyond it is shown, and nothing comes twice. A way that is much shorter than that stays as it is.
float2 KeepInside(float2 way, float2 pixel, float2 pictureSize)
{
    float2 most = lerp(pixel, pictureSize - pixel, step(0.0, way)) * 0.5;
    float2 share = way / max(most, 0.0001);
    float2 square = share * share;
    return way / sqrt(sqrt(1.0 + (square * square)));
}

// Gives 1 for something behind the bend and 0 for something in front of it, which must stay where it is.
float FindShareBehind(float2 pixel)
{
    return Softness > 0.0 ? saturate((Distances.Load(int3(pixel, 0)) - OwnDistance) / Softness) : 1.0;
}

struct BentPictures
{
    float4 Picture : SV_Target0;
#ifdef HAS_SECOND_PICTURE
    float4 SecondPicture : SV_Target1;
#endif
};

BentPictures main(float2 fromCenter : TEXCOORD0, float4 position : SV_Position)
{
    float2 place = BlockSize > 0.0
        ? ((floor((fromCenter - BlockStart) / BlockSize) + 0.5) * BlockSize) + BlockStart
        : fromCenter;
    float2 way = Shape == Ring ? FindRing(place) : FindHeat(place);

    // In pixel art, every pixel of the art moves by a whole number of them.
    way = BlockSize > 0.0 ? round(way / BlockSize) * BlockSize : way;

    float2 pictureSize;
    PictureBehind.GetDimensions(pictureSize.x, pictureSize.y);

    // Y points up in the world and down on the picture.
    float2 wayOnPicture = float2(way.x, -way.y) * PixelsPerUnit;
    wayOnPicture = KeepInside(wayOnPicture * FindShareBehind(position.xy), position.xy, pictureSize);
    wayOnPicture *= FindShareBehind(position.xy + wayOnPicture);

    if (BlockSize > 0.0)
    {
        float blockOnPicture = BlockSize * PixelsPerUnit;
        wayOnPicture = round(trunc((wayOnPicture / blockOnPicture) + (sign(wayOnPicture) * 0.001)) * blockOnPicture);
    }

    // What is not bent stays exactly as it is, with its smooth edges.
    if (dot(wayOnPicture, wayOnPicture) < 0.0001)
    {
        discard;
    }

    float2 coordinates = (position.xy + wayOnPicture) / pictureSize;
    BentPictures output;
    output.Picture = PictureBehind.SampleLevel(PictureSampler, coordinates, 0.0);
#ifdef HAS_SECOND_PICTURE
    output.SecondPicture = SecondPictureBehind.SampleLevel(SecondPictureSampler, coordinates, 0.0);
#endif
    return output;
}
