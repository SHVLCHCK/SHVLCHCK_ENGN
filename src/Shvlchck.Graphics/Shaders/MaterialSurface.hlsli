// Puts the surface of a thing together from its material, its pattern and how wet it is.

// A steeper bump would show its back.
static const float SteepestBump = 2.5;

// How much a wet surface keeps of its color. Water lets the light bounce around in a rough surface until more of it is lost.
static const float ColorOfWet = 0.42;

float3 BendNormal(float3 normal, float3 slope, float3 toViewer)
{
    float3 along = slope - (normal * dot(normal, slope));
    float steepness = length(along);
    along *= min(steepness, SteepestBump) / max(steepness, 0.00001);
    float3 bent = normalize(normal - along);

    // What one sees cannot face away.
    float facing = dot(bent, toViewer);
    return facing < 0.02 ? normalize(bent + (toViewer * (0.02 - facing))) : bent;
}

// Gives how much more a surface spreads light because of what is too small for a pixel. Both numbers are the average of a squared slope.
float AddSpread(float spread, float lost)
{
    return min(sqrt((spread * spread) + (2.0 * lost)), 1.0);
}

float3 FindWayToViewer(float3 position)
{
    return IsFlat > 0.0 ? Viewer : normalize(Viewer - position);
}

Surface CreateSurface(Covering covering, float3 textureColor, float3 position, float3 normal)
{
    PatternPoint found = covering.Average;
    float3 color = FindPatternColor(found) * textureColor;
    Surface surface;
    surface.ToViewer = FindWayToViewer(position);
    surface.Smooth = normal;

    // Where a round thing turns away fast from pixel to pixel, its shine would flicker. It gets softer there.
    float3 perPixelX = ddx(normal);
    float3 perPixelY = ddy(normal);
    float turning = min(0.25 * (dot(perPixelX, perPixelX) + dot(perPixelY, perPixelY)), 0.1);

#ifdef HAS_MARKS
    // What was pressed is smoother than before, a little darker, and the place where water gathers.
    float troddenBumps = 1.0 - (0.65 * MarkHere.Pressed);
    color *= 1.0 - (0.14 * MarkHere.Pressed);
    found.Low = saturate(max(found.Low * troddenBumps, MarkHere.Deep * 1.4));
    found.Lost *= troddenBumps * troddenBumps;
    covering.Slope *= troddenBumps;
#endif
    float lost = found.Lost * Bumps * Bumps;
    float roughness = saturate(Roughness + (found.Rougher * PatternStrength));
#ifdef HAS_WEATHER
    float Wetness = WetnessHere; // The wetter one of the material and the weather.
#endif
    float porous = saturate((roughness * 1.8) - 0.25) * (1.0 - Metalness);
    float filled = max(saturate(Wetness * ((found.Low * 1.2) + 0.1)), found.Puddle * Wetness * Wetness);
#ifdef HAS_WEATHER
    filled = max(filled, PuddleHere);
#endif
    float dryBumps = 1.0 - (0.35 * Wetness) - (0.45 * filled);
    color *= lerp(1.0, ColorOfWet, porous * Wetness);
    roughness = lerp(roughness, min(roughness, 0.45), Wetness);
#ifdef HAS_WEATHER
    // The ground below standing water is dim, and looks flat.
    color *= lerp(1.0, ColorBelowPuddle, PuddleHere);
    dryBumps *= 1.0 - (0.8 * PuddleHere);
#endif

#ifdef HAS_MARKS
    surface.Normal = BendNormal(normal, (covering.Slope * (Bumps * dryBumps)) + MarkHere.Slope, surface.ToViewer);
#else
    surface.Normal = BendNormal(normal, covering.Slope * (Bumps * dryBumps), surface.ToViewer);
#endif
    float spread = AddSpread(roughness * roughness, lost + turning);
    surface.SpreadAlong = spread;
    surface.SpreadAcross = spread;
    surface.Dull = color * (1.0 - Metalness);
    surface.Mirrored = lerp(LeastMirrored, color, Metalness);

    // The brush marks go along X of the pattern, and along Z where X points out of the surface.
    float3 marks = abs(dot(normal, ToPatternX.xyz)) * PatternSize < 0.9 ? ToPatternX.xyz : ToPatternZ.xyz;
    surface.Along = normalize(marks - (surface.Normal * dot(surface.Normal, marks)));
    surface.Across = cross(surface.Normal, surface.Along);

    if (int(PatternNumber) == PatternBrushed)
    {
        surface.SpreadAlong = AddSpread(spread * 0.4, turning);
        surface.SpreadAcross = AddSpread(spread, 0.045 * PatternStrength);
    }

    // Water is a coat too. It lies flat in the low places, and thinly over the bumps between them.
    float film = saturate(Wetness * 1.5) * lerp(0.6, 1.0, filled);
    float bumpsInCoat = Wetness > 0.0 ? lerp(0.5, 0.03, filled) : 0.12;
    surface.Coat = max(Coat, film);
    surface.CoatMirrored = film > Coat ? LeastMirroredByWater : LeastMirrored;
#ifdef HAS_WEATHER
    surface.CoatMirrored = max(surface.CoatMirrored, MirroredByPuddle * PuddleHere);
#endif
    float3 slopeOfCoat = covering.Slope * (Bumps * bumpsInCoat);
    float lostInCoat = (lost * bumpsInCoat * bumpsInCoat) + turning;
#ifdef HAS_WEATHER
    slopeOfCoat += RingsHere * filled;
    lostInCoat += LostRingsHere * filled;
#endif
#ifdef HAS_MARKS
    // The water in a mark lies flat, and that beside it follows the ground.
    slopeOfCoat += MarkHere.Slope * (1.0 - filled);
#endif
    surface.CoatNormal = BendNormal(normal, slopeOfCoat, surface.ToViewer);
    surface.CoatSpread = AddSpread(0.003, lostInCoat);

    // Low places see less of the surroundings, but water in them mirrors those as well as elsewhere.
    surface.Open = 1.0 - (0.45 * found.Low * saturate(Bumps) * (int(PatternNumber) == PatternScratches ? 0.0 : 1.0));
#ifdef HAS_MARKS
    surface.Open *= MarkHere.Open;
#endif
    return surface;
}
