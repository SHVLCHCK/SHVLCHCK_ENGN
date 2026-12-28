// How blurred each pixel is, for the passes of the background blur.
// SDL's rules for Direct3D 12: the uniform buffers of a fragment shader are in space3.

cbuffer BackgroundBlur : register(b0, space3)
{
    // These come from BlurredBackgroundUniforms.cs, in the same order.
    float SharpUntil; // The distance at which the blur begins.
    float MostRadius; // How far an infinitely distant point spreads, in pixels of the whole picture.
    float RadiusShare; // How much of its blur a pass uses.
    float IsLinear; // 1 when the world is on the linear scale already.
};

// A lens does the same: a point twice as far away as the sharp things spreads half as much as one that is infinitely far away.
float FindRadius(float distance)
{
    return MostRadius * saturate(1.0 - (SharpUntil / max(distance, SharpUntil)));
}
