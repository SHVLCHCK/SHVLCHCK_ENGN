// How far a place is from the edge of a shape. Inside, the distance is below 0. ReliefShape in ReliefLook.cs has the same numbers.

static const uint IsBox = 0;
static const uint IsCutBox = 1;
static const uint IsOval = 2;
static const uint IsHexagon = 3;
static const uint IsDiamond = 4;
static const uint IsShield = 5;
static const uint IsBanner = 6;
static const uint IsSign = 7;

// Gives how far a place is beyond the straight line through two points. The shape is to the right of the way from the first to the second.
float FindBeyond(float2 place, float2 from, float2 to)
{
    float2 way = normalize(to - from);
    return dot(place - from, float2(-way.y, way.x));
}

// The left and right sides are the same in all these shapes, so only the right half is worked out.
float FindShapeDistance(float2 place, uint shape, float4 form, float4 signArea)
{
    float2 side = form.xy;
    float2 right = float2(abs(place.x), place.y);
    float2 quarter = abs(place);
    float box = max(quarter.x - side.x, quarter.y - side.y);

    if (shape == IsCutBox)
    {
        return max(box, FindBeyond(quarter, float2(side.x - form.z, side.y), float2(side.x, side.y - form.z)));
    }

    if (shape == IsOval)
    {
        // It is exact for a circle, and close enough for an oval near its edge.
        float2 scaled = quarter / side;
        float2 slope = scaled / side;
        float away = length(scaled);
        return away < 0.0001 ? -min(side.x, side.y) : away * (away - 1.0) / max(length(slope), 0.0001);
    }

    if (shape == IsHexagon)
    {
        return max(box, FindBeyond(quarter, float2(0.0, side.y), float2(side.x, side.y * 0.5)));
    }

    if (shape == IsDiamond)
    {
        return FindBeyond(quarter, float2(0.0, side.y), float2(side.x, 0.0));
    }

    if (shape == IsShield)
    {
        float lower = FindBeyond(right, float2(side.x, side.y * -0.1), float2(side.x * 0.72, side.y * -0.6));
        float lowest = FindBeyond(right, float2(side.x * 0.72, side.y * -0.6), float2(0.0, -side.y));
        return max(box, max(lower, lowest));
    }

    if (shape == IsBanner)
    {
        float tip = side.y * 0.7;
        return max(box, FindBeyond(quarter, float2(side.x - tip, side.y), float2(side.x, 0.0)));
    }

    if (shape == IsSign)
    {
        float2 inSquare = float2(0.5, 0.5) + (float2(place.x, -place.y) / (2.0 * side));
        float value = SheetTexture.SampleLevel(SheetSampler, signArea.xy + (clamp(inSquare, -0.1, 1.1) * signArea.zw), 0.0).a;
        return (0.5 - value) * 2.0 * form.z;
    }

    float2 beyond = quarter - side + form.z;
    return length(max(beyond, 0.0)) + min(max(beyond.x, beyond.y), 0.0) - form.z;
}
