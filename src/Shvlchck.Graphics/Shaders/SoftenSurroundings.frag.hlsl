// Makes the picture of the surroundings as soft as a surface of one roughness mirrors it, for one of its six sides.
// SDL's rules for Direct3D 12: the textures and samplers of a fragment shader are in space2, and its uniform buffers in space3.

TextureCube<float4> Surroundings : register(t0, space2);
SamplerState SurroundingsSampler : register(s0, space2);

cbuffer Numbers : register(b0, space3)
{
    // These come from SurroundingsRenderer.cs, in the same order.
    float Side;
    float Roughness;
    float Size; // The width of a side in pixels.
    float Unused;
};

static const uint PlaceCount = 96;
static const float FullTurn = 6.2831853;

// Gives the direction of a place on one side, as every graphics card arranges them. Both parts of the place go from -1 to 1.
float3 FindDirection(int side, float2 place)
{
    switch (side)
    {
        case 0:
            return float3(1.0, -place.y, -place.x);
        case 1:
            return float3(-1.0, -place.y, place.x);
        case 2:
            return float3(place.x, 1.0, place.y);
        case 3:
            return float3(place.x, -1.0, -place.y);
        case 4:
            return float3(place.x, -place.y, 1.0);
        default:
            return float3(-place.x, -place.y, -1.0);
    }
}

float4 main(float2 place : TEXCOORD0) : SV_Target0
{
    float3 middle = normalize(FindDirection(int(Side), (place * 2.0) - 1.0));

    if (Roughness <= 0.0)
    {
        return Surroundings.SampleLevel(SurroundingsSampler, middle, 0.0);
    }

    float3 other = abs(middle.y) < 0.9 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
    float3 right = normalize(cross(other, middle));
    float3 up = cross(middle, right);
    float spread = Roughness * Roughness;
    float pixel = FullTurn * 2.0 / (6.0 * Size * Size);
    float3 sum = 0.0;
    float weights = 0.0;

    // Each place stands for equally many of the tiny mirrors. The next one is a golden angle further and a little more tilted.
    for (uint index = 0; index < PlaceCount; index++)
    {
        float share = (index + 0.5) / PlaceCount;
        float angle = index * 2.3999632;
        float squaredUpright = (1.0 - share) / (1.0 + (((spread * spread) - 1.0) * share));
        float upright = sqrt(squaredUpright);
        float tilted = sqrt(1.0 - squaredUpright);
        float3 tinyMirror = (((right * cos(angle)) + (up * sin(angle))) * tilted) + (middle * upright);
        float3 direction = (2.0 * upright * tinyMirror) - middle;
        float facing = dot(direction, middle);

        if (facing > 0.0)
        {
            // Where the places are far apart, each of them needs a smaller copy that shows everything between them.
            float denominator = (squaredUpright * ((spread * spread) - 1.0)) + 1.0;
            float density = spread * spread / (FullTurn * 0.5 * denominator * denominator) * 0.25;
            float copy = 0.5 * log2(1.0 / (PlaceCount * density * pixel)) + 1.0;
            sum += Surroundings.SampleLevel(SurroundingsSampler, direction, max(copy, 0.0)).rgb * facing;
            weights += facing;
        }
    }

    return float4(sum / weights, 1.0);
}
