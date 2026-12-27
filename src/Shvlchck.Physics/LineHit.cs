// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Physics;

/// <summary>The first place where a line meets a surface. <see cref="PhysicsWorld.LookAlong"/> finds it.</summary>
/// <param name="Position">The place, in the world.</param>
/// <param name="Normal">The direction that points straight away from the surface there. Its length is 1.</param>
/// <param name="Distance">How far the place is from the start of the line.</param>
/// <param name="Material">What the surface is made of there.</param>
/// <param name="Surface">The surface.</param>
/// <param name="MovingSurface">What moves the surface, or null when it is a fixed one.</param>
public readonly record struct LineHit(
    Vector3 Position, Vector3 Normal, float Distance, SurfaceMaterial Material, Surface Surface, MovingSurface? MovingSurface);
