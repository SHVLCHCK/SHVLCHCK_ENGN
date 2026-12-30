// The net of light on the ground below water that lies in the sun. Water.frag.hlsl includes it.

static float2 PerPixelX;
static float2 PerPixelY;

struct Lens
{
    float2 Slope;
    float3 Curve; // How much the water is curved: along X, along Z, and across.
    float Rough; // The average of the squared curve.
};

// Adds up the ripples as the light on the ground sees them.
Lens FindLens(float2 place, float focus)
{
    Lens lens;
    lens.Slope = 0.0;
    lens.Curve = 0.0;
    lens.Rough = 0.0;

    for (int index = 0; index < RippleCount; index++)
    {
        float2 direction = Ripples[index].xy;
        float radiansPerUnit = length(direction);
        float2 way = direction / radiansPerUnit;
        float turn = max(abs(dot(direction, PerPixelX)), abs(dot(direction, PerPixelY)));

        // The sun is not a point, so the light of the smallest ripples runs together.
        float blurred = radiansPerUnit * (0.02 + (focus * 0.035));
        float kept = (1.0 - smoothstep(0.7, 2.4, turn)) / (1.0 + (blurred * blurred * blurred * blurred));
        float steepness = Ripples[index].w * kept;
        float sine;
        float cosine;
        sincos(dot(direction, place) + Ripples[index].z, sine, cosine);
        lens.Slope += way * (steepness * cosine);
        lens.Curve -= (steepness * radiansPerUnit * sine) * float3(way.x * way.x, way.y * way.y, way.x * way.y);
        lens.Rough += 0.5 * steepness * steepness * radiansPerUnit * radiansPerUnit;
    }

    return lens;
}

float3 FindCurveOfRings(float2 place)
{
    float2 onRings = (place - RingsCorner) * RingsPerUnit;

    if (HasRings == 0.0 || any(onRings <= 0.0) || any(onRings >= 1.0))
    {
        return 0.0;
    }

    float2 cell = RingsPerUnit * RingCellSize;
    float2 alongX = RingSlopes.SampleLevel(RingSampler, onRings + float2(cell.x, 0.0), 0.0)
        - RingSlopes.SampleLevel(RingSampler, onRings - float2(cell.x, 0.0), 0.0);
    float2 alongZ = RingSlopes.SampleLevel(RingSampler, onRings + float2(0.0, cell.y), 0.0)
        - RingSlopes.SampleLevel(RingSampler, onRings - float2(0.0, cell.y), 0.0);
    return float3(alongX.x, alongZ.y, (alongX.y + alongZ.x) * 0.5) / (2.0 * RingCellSize);
}

// Gives how much brighter or darker the light of the sun is on the ground than it would be below still water.
float FindGathered(float2 place, float depth)
{
    // The light goes the way that it takes below still water. That says where it came through the surface.
    float3 sunk = refract(-TowardLight, float3(0.0, 1.0, 0.0), AirInWater);
    float2 above = place - (sunk.xz / max(-sunk.y, 0.2) * depth);

    // So far a slope of 1 moves the light on the ground.
    float focus = depth * (1.0 - AirInWater);
    Lens lens = FindLens(above, focus);

    // The net is always about as sharp as where the light of these ripples meets. Real water has some depth where it does.
    float gathers = focus * sqrt(lens.Rough);
    focus *= 1.15 / (gathers + 0.12);

    // The light here came through the surface a little aside. Without that, there would be spots and no lines.
    lens = FindLens(above - (lens.Slope * focus), focus);
    float3 curve = (lens.Curve + FindCurveOfRings(above)) * focus;
    float area = ((1.0 + curve.x) * (1.0 + curve.y)) - (curve.z * curve.z);
    return min(1.0 / max(abs(area), 0.2), 4.0) / 1.25;
}

// Gives by how much the ground gets brighter or darker. Only the part of its light that comes from the sun changes.
float3 FindLightOnGround(float2 pixel)
{
    float depth = FindDepth(pixel);

    if (LightPatterns <= 0.0 || HasLight == 0.0 || TowardLight.y <= 0.05 || depth <= 0.0)
    {
        return 1.0;
    }

    // Little light gets that far down, and what is left comes from everywhere.
    float strength = LightPatterns * exp2(-depth * 0.7 * min(LightHalvings.x, min(LightHalvings.y, LightHalvings.z)))
        * smoothstep(0.0, 0.12, depth);

    if (strength < 0.01)
    {
        return 1.0;
    }

    float3 place = Viewer + (FindWay(pixel) * FindSolidDistance(pixel));
    float3 up = float3(0.0, 1.0, 0.0);
    float3 direct = DirectLight * (FindLightThatArrives(place, up, TowardLight.y) * TowardLight.y);
    float gathered = max(1.0 + (strength * (FindGathered(place.xz, depth) - 1.0)), 0.0);
    return (AmbientLight + (direct * gathered)) / max(AmbientLight + direct, 0.0001);
}
