// How the height of a pattern becomes a color, for everything that shows one.

// Gives how wide a hard edge is, so that it does not look like stairs. In pixel art, it should.
float FindSmoothing(float height, bool hasPixels)
{
    // Between two pieces of a pattern, the height jumps, which must not look like a slope.
    return hasPixels ? 0.0 : min(fwidth(height), 0.12);
}

// Gives how much of the color is seen, and how much of the hot color is in it. A style with hard edges has only a few steps.
float2 FindSteps(float height, bool hasHardEdges, float smoothing)
{
    if (!hasHardEdges)
    {
        return float2(smoothstep(0.02, 0.85, height), smoothstep(0.68, 1.0, height));
    }

    float half_ = max(smoothing, 0.0001);
    float weak = 0.38 * saturate(((height - 0.28) / half_) + 0.5);
    float strong = saturate(((height - 0.5) / half_) + 0.5);
    return float2(max(weak, strong), saturate(((height - 0.8) / half_) + 0.5));
}
