// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Effects;

/// <summary>Says where something is that makes a sound and moves, such as a bee or a car that goes by.</summary>
/// <remarks>The same time always gives the same place, so a game only has to count seconds.</remarks>
public sealed class SoundMovement
{
    /// <summary>A little beyond the reach, where nobody hears that something goes back to its beginning.</summary>
    private const float BeyondReach = 1.02f;

    /// <summary>
    /// How often each of the waves that a wandering thing follows comes, compared to each other. No two fit into each other, so that the
    /// way does not repeat.
    /// </summary>
    private static readonly Vector2 slowWaves = new(1f, 1.236f);
    private static readonly Vector2 quickWaves = new(2.718f, 3.317f);

    private readonly MovementValues values;

    internal SoundMovement(MovementValues values)
    {
        this.values = values;
    }

    /// <summary>Gets how far away it is still heard, in meters.</summary>
    public float Reach => values.Reach;

    /// <summary>Finds where it is.</summary>
    /// <param name="seconds">The time since its beginning.</param>
    /// <returns>How many meters it is to the right of the listener, and how many ahead.</returns>
    public Vector2 Find(float seconds)
    {
        return values.Kind switch
        {
            MovementKind.Pass => FindOnLine(seconds),
            MovementKind.Circle => FindOnCircle(seconds),
            MovementKind.Wander => FindWandering(seconds),
            _ => new Vector2(0f, values.Distance),
        };
    }

    private float Speed => values.Speed ?? 0f;

    private Vector2 FindOnLine(float seconds)
    {
        float half = MathF.Sqrt((values.Reach * values.Reach) - (values.Distance * values.Distance)) * BeyondReach;
        float way = (seconds * Speed) % (2f * half);
        return new Vector2(way - half, values.Distance);
    }

    private Vector2 FindOnCircle(float seconds)
    {
        (float sine, float cosine) = MathF.SinCos(seconds * Speed / values.Distance);
        return new Vector2(sine, cosine) * values.Distance;
    }

    private Vector2 FindWandering(float seconds)
    {
        const float SlowShare = 0.65f;
        const float QuickShare = 0.35f;

        // With these waves, something is about 1.5 times as fast as the slowest one alone would be.
        float turn = seconds * Speed / (values.Distance * 1.5f);
        return new Vector2(
            (SlowShare * MathF.Sin(turn * slowWaves.X)) + (QuickShare * MathF.Sin((turn * quickWaves.X) + 1f)),
            (SlowShare * MathF.Cos(turn * slowWaves.Y)) + (QuickShare * MathF.Sin((turn * quickWaves.Y) + 2f))) * values.Distance;
    }
}
