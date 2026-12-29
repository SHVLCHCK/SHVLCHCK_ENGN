// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>The waves that ripples are made of, for Water.hlsli. They have the same order there.</summary>
/// <remarks>Each has a direction whose length says how many radians of the wave one unit has, then where it starts, and how steep it is.</remarks>
[InlineArray(Count)]
internal struct WaterRipples
{
    /// <summary>How many waves there are. The shader has the same number.</summary>
    public const int Count = 24;

    /// <summary>How many times the length of the waves halves from the first to the last.</summary>
    private const float Halvings = 4.6f;

    /// <summary>How steep all waves are together at most, as the average of the squares.</summary>
    private const float MostSteepness = 0.2f;

    private const double Gravity = 9.81;

    /// <summary>How much the skin of the water pulls. It makes the smallest waves faster.</summary>
    private const double SkinPull = 0.000074;

    /// <summary>Most waves run with the wind, and a few against it, so that the ripples look alive.</summary>
    private const float WidestAngle = 2.3f;

    /// <summary>Where the wind blows to when the game gave none, in radians from +X to +Z.</summary>
    public const float UsualWindAngle = 0.6f;

    private Vector4 first;

    /// <summary>Works out the waves at one moment.</summary>
    /// <param name="look">How large, steep and fast they are.</param>
    /// <param name="seconds">How much time went by.</param>
    /// <param name="windAngle">Where the wind blows to, in radians from +X to +Z.</param>
    public static WaterRipples At(in WaterLookPose look, double seconds, float windAngle = UsualWindAngle)
    {
        WaterRipples ripples = default;

        // All waves together have the squares of their steepness added up, and a sine has half of its square on average.
        float steepness = MostSteepness * look.RippleStrength * MathF.Sqrt(2f / Count);

        for (int index = 0; index < Count; index++)
        {
            float place = (index + (FindChance(index, 1) * 0.8f)) / Count;
            double length = look.RippleSize * Math.Pow(2.0, -Halvings * place);
            double radiansPerUnit = Math.Tau / length;

            // Two chances together are more often near the middle.
            float angle = windAngle + ((FindChance(index, 2) + FindChance(index, 3) - 1f) * WidestAngle);
            double speed = Math.Sqrt((Gravity * radiansPerUnit) + (SkinPull * radiansPerUnit * radiansPerUnit * radiansPerUnit));
            double start = (FindChance(index, 4) * Math.Tau) - (speed * look.RippleSpeed * seconds);
            Vector2 direction = new(MathF.Cos(angle), MathF.Sin(angle));

            ripples[index] = new Vector4(
                direction * (float)radiansPerUnit, (float)Math.IEEERemainder(start, Math.Tau), steepness);
        }

        return ripples;
    }

    /// <summary>Gives a number from 0 to 1 that looks like chance, but is always the same.</summary>
    private static float FindChance(int index, int kind)
    {
        uint number = ((uint)index * 374761393u) + ((uint)kind * 668265263u);
        number = (number ^ (number >> 15)) * 2246822519u;
        number = (number ^ (number >> 13)) * 3266489917u;
        return ((number ^ (number >> 16)) & 0xFFFFFF) / 16777216f;
    }
}
