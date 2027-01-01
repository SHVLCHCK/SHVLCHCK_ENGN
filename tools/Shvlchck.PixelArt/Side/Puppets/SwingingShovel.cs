// 270101_code
// 261226_documentation
using System.Numerics;
using Shvlchck.PixelArt.Side.Files;

namespace Shvlchck.PixelArt.Side.Puppets;

/// <summary>Lets the shovel swing around the hand, because it is heavy.</summary>
/// <param name="part">How it swings.</param>
/// <param name="angle">Its angle at the start, in degrees.</param>
/// <param name="hand">The place of the hand at the start.</param>
internal sealed class SwingingShovel(ShovelPart part, float angle, Vector2 hand)
{
    private readonly SwingingAngle swinging = new(part.SwingsPerSecond, part.SwingDamping, angle);
    private float handSpeedUp;

    /// <summary>Gets the angle, in degrees.</summary>
    public float Angle => swinging.Angle;

    /// <summary>Moves on by one picture.</summary>
    /// <param name="wantedAngle">The angle that the pose gives it.</param>
    /// <param name="newHand">Where the hand is now.</param>
    /// <param name="seconds">How long the picture is shown.</param>
    public void Move(float wantedAngle, Vector2 newHand, float seconds)
    {
        float newHandSpeedUp = (newHand.Y - hand.Y) / seconds;

        // The blade stays where it is when the hand is pulled up, so it turns down around the hand.
        swinging.Push(-(newHandSpeedUp - handSpeedUp) * part.Weight * Skeleton.Cos(Angle));
        handSpeedUp = newHandSpeedUp;
        hand = newHand;
        swinging.Move(wantedAngle, seconds);
    }

    /// <summary>Turns left and right around, for a picture that is mirrored from now on.</summary>
    public void Mirror()
    {
        swinging.Mirror();
        hand.X = -hand.X;
    }
}
