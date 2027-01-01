// 270101_code
// 270101_documentation
namespace Shvlchck.PixelArt;

/// <summary>An angle that swings around the wanted one, such as that of a heavy shovel.</summary>
/// <param name="swingsPerSecond">How often it swings in a second when nothing slows it down.</param>
/// <param name="damping">How fast it comes to rest. At 1 it no longer swings past the wanted angle.</param>
/// <param name="angle">The angle at the start, in degrees.</param>
internal sealed class SwingingAngle(float swingsPerSecond, float damping, float angle)
{
    private const int MovesPerPicture = 6;

    private float turnSpeed;

    /// <summary>Gets the angle, in degrees.</summary>
    public float Angle { get; private set; } = angle;

    /// <summary>Gives it a sudden push.</summary>
    /// <param name="degreesPerSecond">How much faster it turns from now on.</param>
    public void Push(float degreesPerSecond)
    {
        turnSpeed += degreesPerSecond;
    }

    /// <summary>Moves on by one picture.</summary>
    /// <param name="wantedAngle">The angle that the pose gives it.</param>
    /// <param name="seconds">How long the picture is shown.</param>
    public void Move(float wantedAngle, float seconds)
    {
        float strength = MathF.Tau * swingsPerSecond;
        float moveSeconds = seconds / MovesPerPicture;

        for (int move = 0; move < MovesPerPicture; move++)
        {
            float push = ((wantedAngle - Angle) * strength * strength) - (turnSpeed * 2f * damping * strength);
            turnSpeed += push * moveSeconds;
            Angle += turnSpeed * moveSeconds;
        }
    }

    /// <summary>Turns left and right around, for a picture that is mirrored from now on.</summary>
    public void Mirror()
    {
        Angle = 180f - Angle;
        turnSpeed = -turnSpeed;
    }
}
