// 270102_code
// 270102_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>Where a thing is in the world, how it is turned and how large it is.</summary>
/// <remarks>
/// It never changes: every method gives a new one. A <c>default</c> pose has no rotation and no size, so give it all three values.
/// </remarks>
/// <param name="Position">The middle of the thing.</param>
/// <param name="Rotation">How it is turned. <see cref="Quaternion.Identity"/> is not turned.</param>
/// <param name="Scale">How large it is, compared with its usual size. 1 is the usual size.</param>
public readonly record struct Pose(Vector3 Position, Quaternion Rotation, float Scale)
{
    /// <summary>Gives the same place with the other side up, for a thing that lies flat, such as a card or a coin.</summary>
    /// <returns>The pose after half a turn around the thing's own Z axis.</returns>
    public Pose TurnOver()
    {
        return this with { Rotation = Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) };
    }

    /// <summary>
    /// Gives the same thing for a table that stands upright before the camera instead of lying on the ground: what was nearer to the player
    /// is further down, and what was above the table is nearer to the camera.
    /// </summary>
    /// <remarks>
    /// Games with a table often think with Y up from it, and effects and flat pictures with Y up in the picture. Turn everything with this,
    /// the camera too, and the picture stays the same.
    /// </remarks>
    /// <returns>The pose after a quarter of a turn of the whole world around its X axis.</returns>
    public Pose StandUp()
    {
        return new Pose(StandUp(Position), Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2f) * Rotation, Scale);
    }

    /// <summary>Finds where a place of a lying table is when the table stands upright, as <see cref="StandUp()"/> does it.</summary>
    /// <param name="place">The place, with Y up from the table and Z toward the player.</param>
    /// <returns>The place, with Y up in the picture and Z toward the camera.</returns>
    public static Vector3 StandUp(Vector3 place)
    {
        return new Vector3(place.X, -place.Z, place.Y);
    }

    /// <summary>Finds a place on the thing, wherever it is and however it is turned.</summary>
    /// <param name="offset">The way from the middle, for a thing that is not turned and has its usual size.</param>
    /// <returns>The place in the world.</returns>
    public Vector3 FindPlace(Vector3 offset)
    {
        return Position + Vector3.Transform(offset * Scale, Rotation);
    }

    /// <summary>Finds numbers that would make a thing vanish without an explanation.</summary>
    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfNotFinite(Position, nameof(Position));
        NumberCheck.ThrowIfNotRotation(Rotation, nameof(Rotation));
        NumberCheck.ThrowIfNotFinite(Scale, nameof(Scale));
    }

    /// <summary>Tilts a flat thing as if the air held it back while it moves: the side that goes first comes up.</summary>
    /// <param name="velocity">How fast it moves, in units each second, such as <see cref="SmoothedPose.Velocity"/>. Up and down does not count.</param>
    /// <param name="degreesOfOne">How far it tilts at a speed of 1.</param>
    /// <param name="mostDegrees">How far it tilts at most.</param>
    /// <returns>The tilted pose at the same place.</returns>
    public Pose LeanBack(Vector3 velocity, float degreesOfOne, float mostDegrees)
    {
        Vector3 along = velocity with { Y = 0f };
        float length = along.Length();
        float degrees = MathF.Min(length * degreesOfOne, mostDegrees);

        if (degrees <= 0f)
        {
            return this;
        }

        Vector3 axis = Vector3.Cross(along / length, Vector3.UnitY);
        return this with { Rotation = Quaternion.CreateFromAxisAngle(axis, float.DegreesToRadians(degrees)) * Rotation };
    }

    /// <summary>Finds a pose between two others.</summary>
    /// <param name="from">The pose at 0.</param>
    /// <param name="to">The pose at 1.</param>
    /// <param name="amount">How far it is on the way, from 0 to 1.</param>
    /// <returns>The pose between them. It turns the shorter way.</returns>
    public static Pose Blend(in Pose from, in Pose to, float amount)
    {
        return new Pose(
            Vector3.Lerp(from.Position, to.Position, amount),
            Quaternion.Slerp(from.Rotation, to.Rotation, amount),
            float.Lerp(from.Scale, to.Scale, amount));
    }
}
