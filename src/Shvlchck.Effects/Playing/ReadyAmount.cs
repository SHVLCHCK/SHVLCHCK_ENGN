// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>An <see cref="Amount"/> whose curve is found already.</summary>
/// <param name="From">The smallest number.</param>
/// <param name="To">The largest number.</param>
/// <param name="Curve">The curve by which the number is multiplied, or null for none.</param>
internal readonly record struct ReadyAmount(float From, float To, EffectCurve? Curve)
{
    /// <summary>Chooses a number of the range. It always takes one random number, so that a range changes nothing for what comes later.</summary>
    public float Choose(RandomNumbers random)
    {
        return float.Lerp(From, To, random.NextFloat());
    }

    /// <summary>Gives by how much the chosen number is multiplied at a moment.</summary>
    /// <param name="share">How much of the time is over, from 0 to 1.</param>
    public float GetFactor(float share)
    {
        return Curve?.GetValue(share) ?? 1f;
    }
}
