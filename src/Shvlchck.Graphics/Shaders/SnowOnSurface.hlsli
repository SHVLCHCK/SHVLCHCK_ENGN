// Lays snow on the surface of a material. It needs MaterialSurface.hlsli.

void CoverWithSnow(inout Surface surface, Weathered weathered, float3 normal)
{
    float snow = weathered.Snow;

    // Snow is dull and round, and hides the bumps below it.
#ifdef HAS_MARKS
    surface.Dull = lerp(surface.Dull, FindSnowColor(weathered, MarkHere), snow);
#else
    surface.Dull = lerp(surface.Dull, Weather.SnowColor * weathered.SnowShade, snow);
#endif
    surface.Mirrored = lerp(surface.Mirrored, 0.02, snow);
    surface.Normal = normalize(lerp(surface.Normal, normalize(normal - weathered.SnowSlope), snow));
    surface.SpreadAlong = lerp(surface.SpreadAlong, 0.8, snow);
    surface.SpreadAcross = lerp(surface.SpreadAcross, 0.8, snow);
    surface.Along = normalize(surface.Along - (surface.Normal * dot(surface.Normal, surface.Along)));
    surface.Across = cross(surface.Normal, surface.Along);
    surface.Coat *= 1.0 - snow;
#ifdef HAS_MARKS
    surface.Open = lerp(surface.Open, MarkHere.Open, snow);
#else
    surface.Open = lerp(surface.Open, 1.0, snow);
#endif
}
