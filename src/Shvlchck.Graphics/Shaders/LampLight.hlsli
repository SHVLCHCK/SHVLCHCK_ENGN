// One lamp in a world with depth, and how much of its light arrives somewhere.

// These come from LampLight.cs, in the same order.
struct LampLight
{
    float3 Position;
    float PartOfReach; // How much of its reach one unit of the world is.
    float3 Light;
    float ConeScale;
    float3 Direction;
    float ConeOffset;
};

// The light of one lamp at a place, whatever way the surface faces there. A shiny surface will need both parts too.
struct ArrivingLight
{
    float3 Toward; // The way to the lamp, with a length of 1.
    float3 Light;
};

ArrivingLight FindArrivingLight(LampLight lamp, float3 worldPosition)
{
    float3 way = lamp.Position - worldPosition;
    float squaredLength = dot(way, way);

    ArrivingLight result;

    // The small number prevents a division by 0 in the middle of a lamp.
    result.Toward = way / sqrt(max(squaredLength, 0.000001));

    // This is 1 at the lamp. It gets weaker as real light does, and is level where it ends, so that no edge can be seen.
    float squaredShare = squaredLength * lamp.PartOfReach * lamp.PartOfReach;
    float rest = saturate(1.0 - squaredShare);
    float strength = rest * rest / (1.0 + (8.0 * squaredShare));

    // A lamp that shines to all sides has a scale of 0 and an offset of 1.
    float inCone = saturate((dot(lamp.Direction, -result.Toward) * lamp.ConeScale) + lamp.ConeOffset);
    result.Light = lamp.Light * (strength * inCone * inCone * (3.0 - (2.0 * inCone)));
    return result;
}

// Gives how much of the light a surface takes. Facing is 1 when it looks straight at the light, and -1 when it looks away. A softness
// of 0 is right for solid things, and more lets some light reach the back too.
float FindShareOfFacing(float facing, float softness)
{
    return saturate(lerp(facing, 1.0, softness));
}
