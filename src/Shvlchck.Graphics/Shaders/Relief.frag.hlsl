// Colors one pixel of something with a raised edge, such as the metal frame of a card. No picture is needed for it.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2.

Texture2D<float4> SheetTexture : register(t0, space2);
SamplerState SheetSampler : register(s0, space2);

#include "ColorScale.hlsli"
#include "ReliefCorner.hlsli"
#include "ReliefShapes.hlsli"
#include "ReliefPatterns.hlsli"

// ReliefMaterial in ReliefLook.cs has the same numbers.
static const uint IsMetal = 0;
static const uint IsStone = 1;
static const uint IsGem = 2;
static const uint IsPaper = 3;
static const uint IsGlass = 4;
static const uint IsWood = 5;
static const uint IsLight = 6;
static const uint IsShadow = 7;

float FindDistance(ReliefCorner input, float2 place)
{
    float outer = FindShapeDistance(place, input.Kinds.x, input.Form, input.SignArea);
    return input.Form.w > 0.0 ? max(outer, -outer - input.Form.w) : outer;
}

// How much one sees of the grain of a material, and how fine it is.
float FindGrain(ReliefCorner input, float2 place)
{
    float chance = input.Edge.w * 97.0;
    float unit = input.Pattern.x;

    if (input.Kinds.y == IsStone)
    {
        return FindRoughHills((place / unit * 2.3) + chance) * 0.5;
    }

    if (input.Kinds.y == IsWood)
    {
        float bent = FindHills((place / unit * float2(0.6, 0.25)) + chance) * 3.0;
        return abs((frac((place.x / unit * 2.2) + bent) * 2.0) - 1.0) * 0.35;
    }

    if (input.Kinds.y == IsMetal)
    {
        return FindHills((place / unit * float2(0.8, 26.0)) + chance) * 0.012;
    }

    return 0.0;
}

float FindHeight(ReliefCorner input, float2 place)
{
    float toEdge = FindDistance(input, place);
    float bevel = input.Edge.y;
    float height = 0.0;

    if (bevel > 0.0)
    {
        float up = saturate(-toEdge / bevel);

        // A gem has flat sides. Everything else is round at its edge.
        height = bevel * (input.Kinds.y == IsGem ? up : sqrt(saturate(1.0 - ((1.0 - up) * (1.0 - up)))));
    }

    float flatPart = bevel > 0.0 ? saturate(-toEdge / bevel) : 1.0;
    float cut = input.Pattern.y * FindPattern(place, toEdge, input.Kinds.z, input.Pattern.x, input.Edge.w);
    return (height * input.Edge.x) + ((FindGrain(input, place) - (cut * 0.16)) * input.Pattern.x * 0.6 * flatPart);
}

// What polished things mirror: a dark room with two soft windows above and a warm floor.
float3 FindRoom(float3 way)
{
    float height = smoothstep(-0.9, 0.9, way.y + (way.x * 0.25));
    float3 room = lerp(float3(0.13, 0.11, 0.10), float3(0.50, 0.54, 0.62), height);
    float across = (way.x * 0.55) + (way.y * 0.83);
    float window = smoothstep(0.34, 0.46, across) * (1.0 - smoothstep(0.66, 0.80, across));
    float narrow = smoothstep(-0.30, -0.24, across) * (1.0 - smoothstep(-0.18, -0.10, across));
    return room + (window * 0.95) + (narrow * 0.28);
}

// The colors of foil change with the place and with the way from which one looks at it.
float3 FindFoil(float turn)
{
    return 0.5 + (0.5 * cos(6.2831853 * (turn + float3(0.0, 0.33, 0.67))));
}

struct ReliefSurface
{
    float3 Seen; // Without what shines by itself.
    float3 Shining;
    float Alpha;
};

ReliefSurface FindLightAround(ReliefCorner input, float toEdge, float pixel)
{
    ReliefSurface surface;
    float reach = max(input.Edge.z, 0.0001);
    float outside = saturate(1.0 - (max(toEdge, 0.0) / reach));

    if (input.Kinds.y == IsShadow)
    {
        surface.Seen = input.Color.rgb;
        surface.Shining = 0.0;
        surface.Alpha = input.Color.a * outside * outside * (3.0 - (2.0 * outside));
        return surface;
    }

    // The edge itself is the brightest, and the light gets weaker to both sides of it.
    float body = saturate(0.5 - (toEdge / pixel));
    float around = outside * outside * outside * 0.55;
    float dash = 1.0;

    if (input.Kinds.z == HasLines)
    {
        // The place along the edge is about the way around the middle.
        float2 side = input.Form.xy;
        float2 place = input.PlaceAndBand.xy;
        bool isUpright = abs(place.x / side.x) > abs(place.y / side.y);
        float along = isUpright ? place.y * sign(place.x) : -place.x * sign(place.y);
        float run = (along / input.Pattern.x) + (input.Pattern.w * 0.9);
        float soft = max(pixel / input.Pattern.x, 0.02);
        float wave = abs((frac(run) * 2.0) - 1.0);
        dash = lerp(1.0, smoothstep(0.42 - soft, 0.42 + soft, wave), input.Pattern.y);
    }

    float strength = max(body, around) * dash;
    surface.Seen = 0.0;
    surface.Shining = lerp(input.Color.rgb, 1.0, body * 0.25) * strength;
    surface.Alpha = input.Color.a * strength;
    return surface;
}

ReliefSurface FindSurface(ReliefCorner input)
{
    float2 place = input.PlaceAndBand.xy;
    float pixel = max(length(float2(ddx(place.x), ddy(place.x))) + length(float2(ddx(place.y), ddy(place.y))), 0.000001) * 0.5;
    float toEdge = FindDistance(input, place);

    if (input.Kinds.y >= IsLight)
    {
        return FindLightAround(input, toEdge, pixel);
    }

    ReliefSurface surface;
    surface.Alpha = saturate(0.5 - (toEdge / pixel));

    if (surface.Alpha <= 0.0)
    {
        surface.Seen = 0.0;
        surface.Shining = 0.0;
        return surface;
    }

    // Steps of about a pixel show every scratch when it is large, and do not flicker when it is small.
    float way = max(pixel * 0.8, input.Edge.y * 0.03);
    float height = FindHeight(input, place);
    float2 slope = float2(FindHeight(input, place + float2(way, 0.0)) - height, FindHeight(input, place + float2(0.0, way)) - height) / way;
    float3 normal = normalize(float3(-slope, 1.0));

    float3 toViewer = normalize(input.ToViewer);
    float3 toLight = normalize(input.ToLight);
    float3 mirrored = reflect(-toViewer, normal);
    float lit = saturate(dot(normal, toLight));
    float gloss = input.Shine.x;
    float glint = pow(saturate(dot(mirrored, toLight)), lerp(8.0, 90.0, gloss)) * gloss;
    float edgeOn = pow(1.0 - saturate(dot(normal, toViewer)), 3.0);

    float cut = input.Pattern.y * FindPattern(place, toEdge, input.Kinds.z, input.Pattern.x, input.Edge.w);
    float3 base = lerp(input.Color.rgb, input.SecondColor.rgb, cut);
    float3 room = FindRoom(mirrored);
    float3 seen;

    if (input.Kinds.y == IsGem)
    {
        // Light goes in at the top and comes out again on the other side.
        float2 inside = place / max(input.Form.xy, 0.0001);
        float2 shifted = inside + (toViewer.xy * 0.35) - (normal.xy * 0.5);
        float deep = saturate(0.45 - (dot(shifted, normalize(toLight.xy + float2(0.0001, 0.4))) * 0.55));
        float facet = 0.82 + (0.36 * saturate(dot(normal, normalize(float3(-0.4, 0.7, 0.6)))));
        seen = lerp(input.SecondColor.rgb, input.Color.rgb, deep * 0.85 + 0.15) * facet;
        seen += input.Color.rgb * pow(deep, 3.0) * 0.55;
        seen = lerp(seen, room, 0.10 + (0.35 * edgeOn)) + (glint * 0.9);
    }
    else if (input.Kinds.y == IsMetal)
    {
        float3 metal = base * ((room * (0.55 + (0.95 * gloss))) + 0.16 + (lit * 0.42));
        seen = metal + (lerp(base, 1.0, 0.45) * glint * 0.95);
    }
    else if (input.Kinds.y == IsGlass)
    {
        seen = (base * (0.72 + (0.28 * lit))) + (room * gloss * 0.10) + (glint * 0.5) + (edgeOn * gloss * 0.2);
        surface.Alpha *= lerp(input.Color.a, 1.0, saturate((glint * 0.6) + (cut * input.SecondColor.a)));
    }
    else if (input.Kinds.y == IsPaper)
    {
        float fiber = FindRoughHills(place / input.Pattern.x * 3.0);
        float worn = smoothstep(0.0, max(input.Form.x, input.Form.y) * 0.35, -toEdge);
        seen = base * (0.80 + (0.13 * fiber) + (0.07 * lit)) * (0.84 + (0.16 * worn));
        surface.Alpha *= input.Color.a;
    }
    else
    {
        float grain = FindGrain(input, place) * 2.0;
        seen = (base * (0.30 + (0.78 * lit)) * (0.72 + (0.5 * grain))) + (glint * lerp(base, 1.0, 0.3) * 0.55) + (room * base * gloss * 0.35);
    }

    if (input.Shine.y > 0.0)
    {
        float turn = (dot(place, float2(0.7, 1.0)) / (input.Form.x + input.Form.y)) + (mirrored.x * 0.9) + (mirrored.y * 0.7);
        float brightness = dot(seen, float3(0.299, 0.587, 0.114));
        seen += (FindFoil(turn) - 0.35) * input.Shine.y * (0.12 + (0.55 * brightness));
    }

    // The band is as bright as in a living picture, and the raised edges catch more of it.
    float band = saturate(1.0 - abs(input.PlaceAndBand.z));
    float caught = input.BandColor.w * band * band * (3.0 - (2.0 * band)) * (0.35 + (0.65 * saturate(dot(seen, float3(0.299, 0.587, 0.114)) * 1.6)));
    float breath = 0.82 + (0.18 * sin((input.Pattern.w * 1.7) + (input.Edge.w * 40.0) + (FindHills(place / input.Pattern.x) * 5.0)));
    surface.Shining = saturate((input.BandColor.rgb * caught) + (input.GlowColor * cut * input.Pattern.z * breath));
    surface.Seen = saturate(seen);
    return surface;
}

#ifdef FINDS_WHAT_SHINES

struct OwnLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

OwnLight main(ReliefCorner input)
{
    ReliefSurface surface = FindSurface(input);
    float alpha = surface.Alpha * (input.Kinds.w / 255.0);
    float strongest = max(surface.Shining.r, max(surface.Shining.g, surface.Shining.b));
    float3 light = ToLinear(surface.Shining) * alpha;
    OwnLight output;
#ifdef HAS_BRIGHT_LIGHT
    output.OwnColor = float4(light * input.Shine.z, alpha);
    output.Halo = float4(light * (max(input.Shine.z, 1.0) * input.Shine.w), alpha);
#else
    float3 lit = surface.Seen + (surface.Shining * (1.0 - surface.Seen));
    output.OwnColor = float4(lit * (strongest * min(input.Shine.z, 1.0) * alpha), alpha);
    output.Halo = float4(light * input.Shine.w, alpha);
#endif
    return output;
}

#else

float4 main(ReliefCorner input) : SV_Target0
{
    ReliefSurface surface = FindSurface(input);
    float alpha = surface.Alpha * (input.Kinds.w / 255.0);
#ifdef HAS_BRIGHT_LIGHT
    return float4((ToLinear(surface.Seen) + (ToLinear(surface.Shining) * max(input.Shine.z, 1.0))) * alpha, alpha);
#else
    return float4((surface.Seen + (surface.Shining * (1.0 - surface.Seen))) * alpha, alpha);
#endif
}

#endif
