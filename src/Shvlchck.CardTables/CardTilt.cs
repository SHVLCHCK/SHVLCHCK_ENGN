// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Lets the side of a card below the mouse go down a little, as if the mouse pressed on it.</summary>
/// <param name="stepsPerSecond">How many steps make one second.</param>
public sealed class CardTilt(int stepsPerSecond)
{
    /// <summary>How far behind the mouse the tilt is, in seconds.</summary>
    private const float SecondsBehind = 0.06f;

    private readonly SmoothedValue aside = new(SecondsBehind, stepsPerSecond);
    private readonly SmoothedValue ahead = new(SecondsBehind, stepsPerSecond);

    /// <summary>Gets how far the card is tilted, from -1 to 1 to each side.</summary>
    public Vector2 Value => new(aside.Value, ahead.Value);

    /// <summary>Goes on by one step.</summary>
    /// <param name="way">How far the mouse is from the middle of the card, or null when it is on none.</param>
    /// <param name="size">How large the card is.</param>
    public void Step(Vector3? way, CardSize size)
    {
        Vector2 goal = way is Vector3 from
            ? Vector2.Clamp(new Vector2(from.X / size.Width, from.Z / size.Height) * 2f, -Vector2.One, Vector2.One)
            : Vector2.Zero;
        aside.StepTo(goal.X);
        ahead.StepTo(goal.Y);
    }

    /// <summary>Turns a pose by a tilt.</summary>
    /// <param name="pose">The pose of the card.</param>
    /// <param name="tilt">How far it is tilted, from -1 to 1 to each side.</param>
    /// <param name="mostDegrees">How far it tilts at most.</param>
    /// <returns>The tilted pose.</returns>
    public static Pose Apply(Pose pose, Vector2 tilt, float mostDegrees)
    {
        float degrees = float.DegreesToRadians(mostDegrees);
        Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -tilt.X * degrees) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, tilt.Y * degrees);
        return pose with { Rotation = turn * pose.Rotation };
    }
}
