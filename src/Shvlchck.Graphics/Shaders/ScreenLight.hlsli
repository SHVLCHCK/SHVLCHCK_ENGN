// Turns light of any brightness into what a screen can show.

// Up to this brightness, a color looks exactly as it is. In a file, it is a gray of 203 out of 255.
static const float ExactUpTo = 0.6;

// How fast a color gets whiter above white, as a flame does in a photo.
static const float WhiteningPerBrightness = 0.12;

// The trace of red, green and blue in light that has none.
static const float LeastPart = 0.002;

// Above the exact part, the curve starts just as steep and is level where it arrives at white. When white begins at 1, it is a straight
// line, so that every color stays exact and only the light above white is cut off.
float ShowBrightness(float brightness, float whiteFrom)
{
    float share = saturate((brightness - ExactUpTo) / (whiteFrom - ExactUpTo));
    float steepness = (whiteFrom - ExactUpTo) / (1.0 - ExactUpTo);
    return ExactUpTo + ((1.0 - ExactUpTo) * (1.0 - pow(max(1.0 - share, 0.0), steepness)));
}

// The weaker parts of a color catch up with the strongest one while it gets brighter. So red light turns orange, then yellow and then white,
// as hot metal does. Adding the same white to all three would make it pink.
float3 ShowOnScreen(float3 light, float whiteFrom)
{
    float brightest = max(light.r, max(light.g, light.b));

    if (brightest <= ExactUpTo)
    {
        return light;
    }

    float shown = ShowBrightness(brightest, whiteFrom);
    float whiteShare = 1.0 - exp2(-max(brightest - 1.0, 0.0) * WhiteningPerBrightness);

    // A part that is missing would never catch up, so it gets a trace that nobody sees.
    float3 parts = max(light / brightest, LeastPart * whiteShare);
    return shown * pow(parts, 1.0 - whiteShare);
}
