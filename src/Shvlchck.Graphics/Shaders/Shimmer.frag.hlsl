// Draws a thing that cannot be seen, but bends the picture behind it a little, as glass or hot air does.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

#include "Guise.hlsli"

Texture2D<float4> PictureBehind : register(t1, space2);
SamplerState PictureSampler : register(s1, space2);

// The second picture of a pass that draws on two of them, such as the one for what shines.
Texture2D<float4> SecondPictureBehind : register(t3, space2);
SamplerState SecondPictureSampler : register(s3, space2);

struct ShimmeringPictures
{
    float4 Picture : SV_Target0;
#ifdef HAS_SECOND_PICTURE
    float4 SecondPicture : SV_Target1;
#endif
};

// Gives where the thing seems to look, to the right and up on the picture, and how near its outline is, from 0 to 1.
float3 FindLens(SilhouetteCorner input, GuisePlace place)
{
#ifdef ON_MESH
    float3 toViewer = FindWayToViewer(input.WorldPosition);
    float3 normal = normalize(input.Normal);
    float3 right = normalize(ddx(input.WorldPosition) + float3(0.0000001, 0.0, 0.0));
    right = normalize(right - (toViewer * dot(right, toViewer)) + float3(0.0000001, 0.0, 0.0));
    float3 up = cross(toViewer, right);
    float rim = pow(1.0 - saturate(dot(normal, toViewer)), 2.0);
    return float3(dot(normal, right), dot(normal, up), rim);
#else
    // A sprite is thicker in the middle. Its alpha a little to the sides says where the outline is.
    float2 sheetSize;
    ShapeTexture.GetDimensions(sheetSize.x, sheetSize.y);
    float2 stepOnTexture = (input.TextureArea.zw - input.TextureArea.xy) / abs(SpriteSize.xy) * (Shape.w * 0.07);
    float2 coordinates = input.TextureCoordinates;
    float right = FindOwnColor(input, coordinates + float2(stepOnTexture.x, 0.0)).a;
    float left = FindOwnColor(input, coordinates - float2(stepOnTexture.x, 0.0)).a;
    float below = FindOwnColor(input, coordinates + float2(0.0, stepOnTexture.y)).a;
    float above = FindOwnColor(input, coordinates - float2(0.0, stepOnTexture.y)).a;
    float2 slope = float2(left - right, below - above);
    float rim = saturate(1.0 - ((right + left + below + above) * 0.25)) * 1.6;

    // Seen from the side, a sprite has nothing to look through.
    float facing = abs(dot(normalize(input.Normal), FindWayToViewer(input.WorldPosition)));
    return float3(slope + (place.OnFigure.xy * 0.35), saturate(rim)) * facing;
#endif
}

ShimmeringPictures main(SilhouetteCorner input, float4 position : SV_Position)
{
    GuisePlace place = FindGuisePlace(input);
    clip(FindOwnColor(input, input.TextureCoordinates).a - 0.5);

    float strength = Look.z;
    float seconds = Choices.w;
    float3 moving = place.Pattern.Solid * 2.6;
    float2 waves = float2(
        FindLumpsAt(moving + float3(0.0, -seconds * 0.7, seconds * 0.3), place.Pattern),
        FindLumpsAt(moving + float3(7.7, seconds * 0.5, 3.1), place.Pattern)) - 0.5;
    float3 lens = FindLens(input, place);
    float2 way = ((lens.xy * 0.16) + (waves * 0.2)) * (Shape.w * strength);

    // In pixel art, every pixel of the art moves by a whole number of them.
    way = Start.z > 0.0 ? round(way / Start.z) * Start.z : way;

    float2 pictureSize;
    PictureBehind.GetDimensions(pictureSize.x, pictureSize.y);

    // Y points up in the world and down on the picture. Nothing from beyond the edge of the picture is shown.
    float2 onPicture = position.xy + (float2(-way.x, way.y) * Extra.z);
    float2 coordinates = clamp(onPicture, 0.5, pictureSize - 0.5) / pictureSize;

    // The outline catches a little light, and a glint wanders over it.
    float glint = smoothstep(0.62, 0.85, FindLumpsAt((place.Pattern.Solid * 1.3) + float3(seconds * 0.5, seconds * 0.8, 0.0), place.Pattern));
    float3 light = EdgeColor.rgb * (strength * lens.z * (0.1 + (0.35 * glint)));
    light = place.Pattern.HasHardEdges ? EdgeColor.rgb * (strength * 0.22 * step(0.5, lens.z) * step(0.3, glint + 0.35)) : light;

    ShimmeringPictures output;
    output.Picture = PictureBehind.SampleLevel(PictureSampler, coordinates, 0.0);
    output.Picture.rgb += light * output.Picture.a;
#ifdef HAS_SECOND_PICTURE
    output.Picture = PictureBehind.SampleLevel(PictureSampler, coordinates, 0.0) + float4(light, 0.0);
    output.SecondPicture = SecondPictureBehind.SampleLevel(SecondPictureSampler, coordinates, 0.0);
#endif
    return output;
}
