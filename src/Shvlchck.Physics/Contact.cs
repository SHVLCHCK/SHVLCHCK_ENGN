// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>A push that a surface or another ball gave a ball, or that a surface or another body gave a body.</summary>
/// <param name="Position">Where they touched, in the world.</param>
/// <param name="Normal">The direction of the push, toward what was pushed. Its length is 1.</param>
/// <param name="Strength">
/// How much the push changed the speed of the ball or of the body in this direction. It is large for a hard hit, and small while the ball only
/// lies or rolls on the surface.
/// </param>
/// <param name="Surface">The surface that pushed, or null for a ball or a body.</param>
/// <param name="MovingSurface">What moves the surface, or null when it is a fixed one, a ball or a body.</param>
/// <param name="OtherBall">The ball that pushed, or null for anything else.</param>
/// <param name="OtherBody">The body that pushed, or null for anything else.</param>
public readonly record struct Contact(
    Vector3 Position,
    Vector3 Normal,
    float Strength,
    Surface? Surface,
    MovingSurface? MovingSurface,
    Ball? OtherBall,
    Body? OtherBody = null);
