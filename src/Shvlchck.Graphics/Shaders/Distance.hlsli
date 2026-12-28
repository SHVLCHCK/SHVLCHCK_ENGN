// Turns the depth of a pixel into how far away it is, straight along the view and in units of the world.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

cbuffer Distances : register(b0, space3)
{
    // These come from DistanceUniforms.cs, in the same order.
    float NearestDistance; // For a perspective view, and 0 for a flat one.
    float FlatReach; // How far a flat view reaches in front of its target and behind it.
    float2 Unused;
};

// CameraPose.cs explains why the depth is 1 near the camera and 0 far away. A flat view measures from its target.
float FindDistance(float depth)
{
    return NearestDistance > 0.0 ? NearestDistance / max(depth, 1e-12) : (1.0 - (2.0 * depth)) * FlatReach;
}
