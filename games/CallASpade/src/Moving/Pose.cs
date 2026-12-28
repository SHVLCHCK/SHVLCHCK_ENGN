// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Games.CallASpade.Moving;

/// <summary>Where a thing is in the 3D space. Without a rotation it lies flat, with its front up and its upper edge to the back.</summary>
/// <param name="Position">The middle of the thing.</param>
/// <param name="Rotation">How it is turned.</param>
/// <param name="Scale">How large it is, compared with its usual size.</param>
internal readonly record struct Pose(Vector3 Position, Quaternion Rotation, float Scale)
{
    /// <summary>The same place with the back of the thing up.</summary>
    public Pose TurnOver()
    {
        return this with { Rotation = Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) };
    }

    /// <summary>Finds a place on the thing, wherever it is and however it is turned.</summary>
    /// <param name="offset">The way from the middle, for a thing that lies flat in its usual size.</param>
    public Vector3 FindPlace(Vector3 offset)
    {
        return Position + Vector3.Transform(offset * Scale, Rotation);
    }

    /// <summary>Tilts the thing as if the air held it back while it moves: the side that goes first comes up.</summary>
    /// <param name="speed">How fast it moves, in units each second.</param>
    /// <param name="degreesOfOne">How far it tilts at a speed of 1.</param>
    /// <param name="mostDegrees">How far it tilts at most.</param>
    public Pose LeanBack(Vector3 speed, float degreesOfOne, float mostDegrees)
    {
        Vector3 along = speed with { Y = 0f };
        float length = along.Length();
        float degrees = MathF.Min(length * degreesOfOne, mostDegrees);

        if (degrees <= 0f)
        {
            return this;
        }

        Vector3 axis = Vector3.Cross(along / length, Vector3.UnitY);
        return this with { Rotation = Quaternion.CreateFromAxisAngle(axis, float.DegreesToRadians(degrees)) * Rotation };
    }

    /// <summary>Finds a place between two others.</summary>
    /// <param name="from">The place at 0.</param>
    /// <param name="to">The place at 1.</param>
    /// <param name="amount">How far it is on the way, from 0 to 1.</param>
    public static Pose Blend(in Pose from, in Pose to, float amount)
    {
        return new Pose(
            Vector3.Lerp(from.Position, to.Position, amount),
            Quaternion.Slerp(from.Rotation, to.Rotation, amount),
            float.Lerp(from.Scale, to.Scale, amount));
    }
}
