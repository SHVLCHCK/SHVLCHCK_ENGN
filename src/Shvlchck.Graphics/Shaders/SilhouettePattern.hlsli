// The pattern on the shape of a sprite or a mesh, for Silhouette.frag.hlsl, which has the corner that this reads.

// This has the place of the distances, because the shadow map keeps its own for all of the frame.
Texture2D<float4> Lumps : register(t2, space2);
SamplerState LumpsSampler : register(s2, space2);

#include "MixedPatterns.hlsli"
#include "PatternColor.hlsli"

cbuffer Pattern : register(b2, space3)
{
    // These come from SilhouettePatternUniforms.cs, in the same order.
    float4 HotColor; // Red, green, blue, and how much it gives light by itself.
    float4 LightOnPattern; // On the linear scale.
    float4 Choices; // Both forms, the packed choices, and the seconds.
    float4 Repeats; // Both repeats, the number for chance, and 1 for hard edges.
    float4 Motion; // The flow, the spin and the stretch.
    float4 Shape; // The wobble, how much has grown, the fill, and the reach.
    float4 Start; // Where a sprite is on the figure, and the size of a pixel of the art or 0.
    float4 Center; // The middle of the figure.
    float4 SpriteSize;
#ifdef HAS_GUISE
#include "GuiseNumbers.hlsli"
#endif
};

static const int NumbersPerPlace = 16;

PatternNumbers FindNumbers(float reach)
{
    int choices = int(Choices.z + 0.5);
    PatternNumbers numbers;
    numbers.Form = int(Choices.x + 0.5);
    numbers.Second = int(Choices.y + 0.5);
    numbers.Mix = choices % NumbersPerPlace;
    numbers.Growth = choices / (NumbersPerPlace * NumbersPerPlace);

    // A place goes from -1 to 1 over the figure, but the pattern counts in units of the world.
    numbers.Repeat = IsCount(numbers.Form) ? Repeats.x : Repeats.x * reach;
    numbers.SecondRepeat = IsCount(numbers.Second) ? Repeats.y : Repeats.y * reach;
    numbers.Flow = Motion.xy;
    numbers.Spin = Motion.z;
    numbers.Stretch = Motion.w;
    numbers.Wobble = Shape.x;
    numbers.Grown = Shape.y;
    numbers.Seconds = Choices.w;
    numbers.Chance = Repeats.z;
    numbers.HasHardEdges = Repeats.w > 0.5;
    numbers.HasPixels = Start.z > 0.0;
    return numbers;
}

#ifdef ON_MESH

// Finds the place on a mesh. A pattern that needs a flat place looks at the mesh from the side that is nearest to how it looks.
void PlaceOnShape(SilhouetteCorner input, float reach, inout PatternPlace place)
{
    float3 onMesh = input.PlaceOnMesh;
    float3 looks = normalize(cross(ddx(onMesh), ddy(onMesh)) + float3(0.0, 0.0, 0.0000001));
    float blockSize = Start.z;
    place.Pixel = max(blockSize, max(length(ddx(onMesh)), length(ddy(onMesh)))) / reach;

    // A side can lie exactly between two blocks, so the place moves a little into the mesh first. The sign of the way it looks is not known,
    // but the middle of a mesh is always inside.
    float3 inward = looks * (dot(looks, onMesh) > 0.0 ? -1.0 : 1.0);
    onMesh = blockSize > 0.0 ? (floor((onMesh + (inward * blockSize * 0.3)) / blockSize) + 0.5) * blockSize : onMesh;
    float3 share = abs(looks);
    place.Solid = onMesh / reach;
    place.Looks = looks;
    place.IsSolid = true;
    place.Flat = (share.y > share.x && share.y > share.z ? float2(onMesh.x, -onMesh.z)
        : share.x > share.z ? float2(onMesh.z, onMesh.y) : onMesh.xy) / reach;
    float3 fromCenter = input.WorldPosition - Center.xyz;
    place.OnFigure = float2(length(fromCenter.xz), fromCenter.y) / reach;
}

#else

void PlaceOnShape(SilhouetteCorner input, float reach, inout PatternPlace place)
{
    float2 inTexture = input.TextureCoordinates;
    float2 areaSize = input.TextureArea.zw - input.TextureArea.xy;

    if (Start.z > 0.0)
    {
        // The pattern has the same pixels as the picture.
        float2 sheetSize;
        ShapeTexture.GetDimensions(sheetSize.x, sheetSize.y);
        inTexture = (floor(inTexture * sheetSize) + 0.5) / sheetSize;
    }

    float2 inPicture = (inTexture - input.TextureArea.xy) / areaSize;
    float2 onSprite = float2(inPicture.x - 0.5, 0.5 - inPicture.y) * SpriteSize.xy;

    // Only a part of a figure has an angle here, so that the pattern goes on from one part to the next.
    float2 turned = float2(
        (onSprite.x * SpriteSize.z) - (onSprite.y * SpriteSize.w),
        ((onSprite.x * SpriteSize.w) + (onSprite.y * SpriteSize.z)) * (1.0 + Start.w));
    float2 onFigure = turned + Start.xy;
    float2 toNextPixel = fwidth(input.TextureCoordinates / areaSize) * abs(SpriteSize.xy);
    place.Pixel = max(Start.z, max(toNextPixel.x, toNextPixel.y)) / reach;
    place.Flat = onFigure / reach;
    place.Solid = float3(place.Flat, 0.0);
    place.Looks = float3(0.0, 0.0, 1.0);
    place.IsSolid = false;
    place.OnFigure = place.Flat;
}

#endif

// Gives the color of the pattern, and how much of it is seen.
float4 FindPatternColor(SilhouetteCorner input)
{
    float reach = Shape.w;
    PatternNumbers numbers = FindNumbers(reach);
    PatternPlace place = (PatternPlace)0;
    place.Seconds = numbers.Seconds;
    place.Chance = numbers.Chance;
    place.HasHardEdges = numbers.HasHardEdges;
    place.HasPixels = numbers.HasPixels;
    PlaceOnShape(input, reach, place);

    MixedHeight mixed = FindMixedHeight(place, numbers);
    float height = max(mixed.Height, mixed.Rim);
    float2 steps = FindSteps(height, numbers.HasHardEdges, FindSmoothing(height, numbers.HasPixels));
    float3 color = lerp(input.Color.rgb, HotColor.rgb, steps.y);
    float alpha = max(steps.x, Shape.z) * mixed.Share;

    // What does not give light by itself gets the light of a world with depth. In a flat one, the lamps do this later.
    float3 lit = FromLinear(saturate(ToLinear(color) * LightOnPattern.rgb));
    return float4(lerp(lit, color, HotColor.a), alpha);
}
