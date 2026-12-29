// How a surface gives light back to the viewer. All of it is worked out on the linear scale, and no surface gives back more than it gets.
// A surface is seen as many tiny mirrors that are tilted by chance. How far they are tilted is their spread.

// What a surface that is not metal mirrors when one looks straight at it.
static const float LeastMirrored = 0.04;
static const float LeastMirroredByWater = 0.02;

// Lamps are points and the sun is one too. Narrower than this, their light would be a hard dot that jumps from pixel to pixel.
static const float LeastSpread = 0.022;

// Brighter light would only make one pixel jump out of the glare.
static const float BrightestShine = 80.0;

struct Surface
{
    float3 Normal;
    float3 Smooth; // The way the surface faces without its bumps.
    float3 ToViewer;
    float3 Dull; // What it gives back in all directions.
    float3 Mirrored; // What it mirrors when one looks straight at it.
    float SpreadAlong;
    float SpreadAcross;
    float3 Along;
    float3 Across;
    float Coat;
    float CoatMirrored;
    float CoatSpread;
    float3 CoatNormal;
    float Open; // How much of the surroundings a place sees.
};

float FindFifthPower(float value)
{
    float square = value * value;
    return square * square * value;
}

// Gives how much more a surface mirrors when one looks along it.
float3 FindMirroredShare(float3 straight, float facing)
{
    return straight + ((1.0 - straight) * FindFifthPower(1.0 - saturate(facing)));
}

// How much of the light from everywhere a rough surface mirrors. X is a factor for what it mirrors straight on, and Y comes on top. The
// numbers are a polynomial that was fitted to the sum over all tiny mirrors.
float2 FindMirroredFromEverywhere(float roughness, float facing)
{
    float rest = 1.0 - saturate(facing);
    float square = rest * rest;
    float3 rests = float3(1.0, rest, square);
    float squaredRoughness = roughness * roughness;
    float3 lost = float3(
        dot(float3(-1.031, 1.699, 1.251), rests),
        dot(float3(3.619, -1.237, -6.723), rests),
        dot(float3(-1.913, -0.434, 4.909), rests));
    float sum = 1.0 - (squaredRoughness * dot(lost, float3(1.0, roughness, squaredRoughness)));
    float3 odd = float3(rest, rest * square, rest * square * square);
    float3 grazing = float3(
        dot(float3(-0.043, 0.262, 0.845), odd),
        dot(float3(0.020, 0.598, -3.068), odd),
        dot(float3(0.044, -1.033, 2.455), odd));
    float extra = saturate(dot(grazing, float3(1.0, roughness, squaredRoughness)));
    sum = clamp(sum, extra, 1.0);
    return float2(sum - extra, extra);
}

// Gives how much of the light of a lamp the tiny mirrors send to the viewer. The spread may differ along the surface and across it.
float FindShine(float3 normal, float3 along, float3 across, float2 spread, float3 toViewer, float3 toLight, float facingLight)
{
    float3 between = normalize(toLight + toViewer);
    spread = max(spread, LeastSpread);
    float3 tilt = float3(dot(between, along) / spread.x, dot(between, across) / spread.y, dot(between, normal));
    float squared = dot(tilt, tilt);
    float mirrors = 1.0 / (spread.x * spread.y * squared * squared);

    // Tiny mirrors also stand in each other's way.
    float facingViewer = max(dot(normal, toViewer), 0.01);
    float hiddenFromLight = facingViewer * length(float3(spread.x * dot(along, toLight), spread.y * dot(across, toLight), facingLight));
    float hiddenFromViewer = facingLight * length(float3(spread.x * dot(along, toViewer), spread.y * dot(across, toViewer), facingViewer));
    return mirrors * 0.5 / (hiddenFromLight + hiddenFromViewer);
}

// Gives what a surface sends to the viewer of the light from one direction.
float3 FindLightFrom(Surface surface, float3 toLight, float3 light, float3 moreForRough, float dullShare)
{
    // Bumps must not catch light from behind the surface.
    float inFront = saturate(dot(surface.Smooth, toLight) * 6.0);
    float facing = saturate(dot(surface.Normal, toLight));
    float3 sum = 0.0;
    float3 between = normalize(toLight + surface.ToViewer);
    float facingBetween = saturate(dot(surface.ToViewer, between));

    if (facing > 0.0)
    {
        float dullFromLight = 1.0 - FindMirroredShare(LeastMirrored, facing).x;
        float shine = FindShine(
            surface.Normal, surface.Along, surface.Across, float2(surface.SpreadAlong, surface.SpreadAcross), surface.ToViewer, toLight, facing);
        float3 mirrored = FindMirroredShare(surface.Mirrored, facingBetween) * moreForRough;
        sum = ((surface.Dull * (dullShare * dullFromLight)) + min(mirrored * shine, BrightestShine)) * facing;
    }

    if (surface.Coat > 0.0)
    {
        // What the coat mirrors does not get to what is below it.
        float facingCoat = saturate(dot(surface.CoatNormal, toLight));
        sum *= 1.0 - (surface.Coat * FindMirroredShare(surface.CoatMirrored, facingCoat).x);

        if (facingCoat > 0.0)
        {
            float shine = FindShine(
                surface.CoatNormal, surface.Along, surface.Across, surface.CoatSpread, surface.ToViewer, toLight, facingCoat);
            sum += min(surface.Coat * FindMirroredShare(surface.CoatMirrored, facingBetween).x * shine, BrightestShine) * facingCoat;
        }
    }

    return sum * light * inFront;
}

// Gives the direction from which most of what a rough surface mirrors comes. It is a little nearer to straight up than for a mirror.
float3 FindMirroredWay(float3 normal, float3 toViewer, float spread)
{
    return normalize(lerp(reflect(-toViewer, normal), normal, spread * spread * 0.6));
}

// Brushed metal mirrors a thin line of the surroundings across its brush marks, so several places on it are needed.
float3 FindStretchedSurroundings(Surface surface, float3 position)
{
    static const int Places = 4;
    float3 sum = 0.0;
    float weights = 0.0;

    for (int index = -Places; index <= Places; index++)
    {
        float part = float(index) / Places;
        float weight = 1.0 / ((1.0 + (part * part * 3.0)) * (1.0 + (part * part * 3.0)));
        float3 normal = normalize(surface.Normal + (surface.Across * (part * 1.7 * surface.SpreadAcross)));
        float3 way = reflect(-surface.ToViewer, normal);
        float under = saturate((dot(way, surface.Smooth) * 4.0) + 1.0);
        sum += FindSurroundings(position, normalize(way), sqrt(max(surface.SpreadAlong, surface.SpreadAcross * 0.25))) * weight * under;
        weights += weight * max(under, 0.05);
    }

    return sum / weights;
}

struct MirroredBySurface
{
    float3 Straight; // How much of the light from everywhere the surface mirrors.
    float3 MoreForRough; // Light that hits several tiny mirrors is not lost. A rough metal would be too dark without this.
    float Dull; // How much of the light gets to the dull color.
};

MirroredBySurface FindMirroredParts(Surface surface)
{
    float facing = max(dot(surface.Normal, surface.ToViewer), 0.0);
    float roughness = sqrt(sqrt(surface.SpreadAlong * surface.SpreadAcross));
    float2 fromEverywhere = FindMirroredFromEverywhere(roughness, facing);
    float sum = max(fromEverywhere.x + fromEverywhere.y, 0.05);

    MirroredBySurface result;
    result.MoreForRough = 1.0 + (surface.Mirrored * ((1.0 / sum) - 1.0));
    result.Straight = min(((surface.Mirrored * fromEverywhere.x) + fromEverywhere.y) * result.MoreForRough, 1.0);
    result.Dull = 1.0 - max(result.Straight.r, max(result.Straight.g, result.Straight.b));
    return result;
}

// Adds up all light that a surface sends to the viewer, without what it gives off by itself.
float3 FindLightOfSurface(Surface surface, float3 position)
{
    MirroredBySurface parts = FindMirroredParts(surface);
    bool isLit = HasLight > 0.0 && IsLit > 0.0;
    float3 everywhere = isLit ? AmbientLight : 1.0;

    float spread = max(surface.SpreadAlong, surface.SpreadAcross);
    float3 mirrored = surface.SpreadAcross > surface.SpreadAlong * 1.5
        ? FindStretchedSurroundings(surface, position)
        : FindSurroundings(position, FindMirroredWay(surface.Normal, surface.ToViewer, spread), sqrt(spread));
    float3 sum = ((surface.Dull * parts.Dull * everywhere) + (mirrored * parts.Straight)) * surface.Open;

    if (surface.Coat > 0.0)
    {
        float facing = saturate(dot(surface.CoatNormal, surface.ToViewer));
        float share = surface.Coat * dot(FindMirroredFromEverywhere(sqrt(surface.CoatSpread), facing), float2(surface.CoatMirrored, 1.0));
        float3 way = FindMirroredWay(surface.CoatNormal, surface.ToViewer, surface.CoatSpread);
#ifdef HAS_WEATHER
        float3 found = FindMirroredByWater(position, way, surface.CoatNormal, surface.CoatSpread);
#else
        float3 found = FindSurroundings(position, way, sqrt(surface.CoatSpread));
#endif
        sum = (sum * (1.0 - share)) + (found * share * lerp(surface.Open, 1.0, 0.7));
    }

    if (isLit)
    {
        float facing = saturate(dot(surface.Smooth, TowardLight));
        float arriving = facing > 0.0 ? FindLightThatArrives(position, surface.Smooth, facing) : 0.0;
#ifdef HAS_MARKS
        arriving *= MarkHere.Sun;
#endif

        if (arriving > 0.0)
        {
            sum += FindLightFrom(surface, TowardLight, DirectLight * arriving, parts.MoreForRough, parts.Dull);
        }

        for (int index = 0; index < int(LampCount); index++)
        {
            ArrivingLight lamp = FindArrivingLight(Lamps[index], position);

            if (max(lamp.Light.r, max(lamp.Light.g, lamp.Light.b)) > 0.0)
            {
                sum += FindLightFrom(surface, lamp.Toward, lamp.Light, parts.MoreForRough, parts.Dull);
            }
        }
    }

    return sum;
}
