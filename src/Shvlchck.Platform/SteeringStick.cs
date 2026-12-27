// 261226_code
// 261226_documentation
using System.Numerics;

namespace Shvlchck.Platform;

/// <summary>One stick of a gamepad that steers in every direction and keeps its exact direction.</summary>
/// <remarks>
/// Its two axes report their movements one after the other. A short push is remembered until the next step as a whole place, and not
/// for each axis, because parts of two places would make a direction in which the stick never was.
/// </remarks>
internal sealed class SteeringStick
{
    /// <summary>Where the stick is, from -1 to 1. X points right and Y points down, as in SDL.</summary>
    private Vector2 place;

    /// <summary>The farthest place that the stick moved out to since the last step, or zero when it did not move out.</summary>
    private Vector2 farthestReached;

    private void MoveTo(Vector2 newPlace)
    {
        float newDistance = newPlace.LengthSquared();

        if (newDistance > place.LengthSquared() && newDistance >= farthestReached.LengthSquared())
        {
            farthestReached = newPlace;
        }

        place = newPlace;
    }

    public void MoveSideways(float x)
    {
        MoveTo(place with { X = x });
    }

    public void MoveUpOrDown(float y)
    {
        MoveTo(place with { Y = y });
    }

    /// <summary>Gives the direction, with a length from 0 to 1. A short push counts until <see cref="EndStep"/>.</summary>
    /// <remarks>
    /// Small movements are ignored by how far the stick is from the middle in all. In the corners, where some sticks go farther than
    /// 1, it is as strong as straight ahead.
    /// </remarks>
    public Vector2 GetSteering()
    {
        Vector2 steered = farthestReached.LengthSquared() > place.LengthSquared() ? farthestReached : place;
        float strength = StickRange.ToStrength(steered.Length());
        return strength == 0f ? Vector2.Zero : Vector2.Normalize(steered) * strength;
    }

    /// <summary>Forgets the short pushes that the step has seen.</summary>
    public void EndStep()
    {
        farthestReached = Vector2.Zero;
    }
}
