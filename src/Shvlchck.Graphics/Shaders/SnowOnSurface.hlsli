// Lays snow on the surface of a material. It needs MaterialSurface.hlsli.

void CoverWithSnow(inout Surface surface, Weathered weathered, float3 normal)
{
    float snow = weathered.Snow;

    // Snow is dull and round, and hides the bumps below it.
    surface.Dull = lerp(surface.Dull, Weather.SnowColor * weathered.SnowShade, snow);
    surface.Mirrored = lerp(surface.Mirrored, 0.02, snow);
    surface.Normal = normalize(lerp(surface.Normal, normalize(normal - weathered.SnowSlope), snow));
    surface.SpreadAlong = lerp(surface.SpreadAlong, 0.8, snow);
    surface.SpreadAcross = lerp(surface.SpreadAcross, 0.8, snow);
    surface.Along = normalize(surface.Along - (surface.Normal * dot(surface.Normal, surface.Along)));
    surface.Across = cross(surface.Normal, surface.Along);
    surface.Coat *= 1.0 - snow;
    surface.Open = lerp(surface.Open, 1.0, snow);
}
