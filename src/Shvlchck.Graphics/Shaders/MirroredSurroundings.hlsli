// What a thing mirrors: the picture of its surroundings, or the sky when there is none.

TextureCube<float4> SurroundingsPicture : register(t2, space2);
SamplerState SurroundingsSampler : register(s2, space2);

float3 FindSky(float3 direction)
{
    float height = degrees(asin(clamp(direction.y, -1.0, 1.0)));
    return ToLinear(lerp(height >= 0.0 ? SkyTop : SkyGround, SkyHorizon, exp2(-abs(height) * HalvingsPerDegree)));
}

// The picture was taken at one place. In a room, the way from another place ends at another point of the wall. This finds the direction in
// which the picture shows that point.
float3 FindDirectionInRoom(float3 position, float3 direction)
{
    float3 safe = (step(0.0, direction) * 2.0 - 1.0) * max(abs(direction), 0.00001);
    float3 toWalls = (lerp(RoomFrom, RoomTo, step(0.0, direction)) - position) / safe;
    float way = max(min(toWalls.x, min(toWalls.y, toWalls.z)), 0.0);
    return position + (direction * way) - PlaceOfSurroundings;
}

// Gives the light that comes to a place from a direction, and from around it when the surface is rough.
float3 FindSurroundings(float3 position, float3 direction, float roughness)
{
    if (HasSurroundings == 0.0)
    {
        // The horizon is softer for rough things. Three places around it are enough, because the sky has no other edges.
        float3 aside = float3(0.0, roughness * 0.6, 0.0);
        return (FindSky(direction) + FindSky(normalize(direction + aside)) + FindSky(normalize(direction - aside))) / 3.0;
    }

    float3 found = HasRoom > 0.0 ? FindDirectionInRoom(position, direction) : direction;
    return SurroundingsPicture.SampleLevel(SurroundingsSampler, found, roughness * SoftestCopy).rgb;
}
