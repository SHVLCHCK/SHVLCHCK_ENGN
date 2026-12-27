// 261227_code
// 261227_documentation
using System.Numerics;

namespace Shvlchck.Graphics;

/// <summary>A view that shakes for a moment and calms down, such as when something heavy hits the ground.</summary>
/// <remarks>
/// Call <see cref="Step"/> in every step, and give <see cref="GetOffset"/> to <see cref="Frame.ShakeView"/> in every picture. It uses no
/// random numbers of the game. Let players turn shaking off, because it makes some people feel sick.
/// </remarks>
public sealed class ViewShake
{
    /// <summary>How often the view heads for another side in one second.</summary>
    private const float ChangesPerSecond = 20f;

    /// <summary>How far a push can be away from straight back, in radians. Without it, the view would only swing along a line.</summary>
    private const float MostAside = 1f;

    private float strength;
    private float length;
    private float seconds;
    private float previousSeconds;

    /// <summary>Changes with each shake, so that they do not all look the same.</summary>
    private int number;

    /// <summary>Gets whether the view still shakes.</summary>
    public bool IsShaking => seconds < length;

    /// <summary>Begins to shake. A stronger shake that is still going on just goes on.</summary>
    /// <param name="strength">How far the view moves to a side at most, in units of the world.</param>
    /// <param name="seconds">After how long it is calm again.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the strength is below 0 or the time is not above 0.
    /// </exception>
    public void Begin(float strength, float seconds)
    {
        NumberCheck.ThrowIfBelowZero(strength, nameof(strength));
        NumberCheck.ThrowIfNotAboveZero(seconds, nameof(seconds));

        if (strength <= GetStrength(this.seconds))
        {
            return;
        }

        this.strength = strength;
        length = seconds;
        this.seconds = 0f;
        previousSeconds = 0f;
        number++;
    }

    /// <summary>Plays one step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    public void Step(float stepSeconds)
    {
        previousSeconds = seconds;
        seconds = MathF.Min(seconds + stepSeconds, length);
    }

    /// <summary>Makes the view calm at once.</summary>
    public void Stop()
    {
        strength = 0f;
        length = 0f;
        seconds = 0f;
        previousSeconds = 0f;
    }

    /// <summary>Finds out how far the view is from where it belongs.</summary>
    /// <param name="blend">How far the drawn moment is between the last two steps, such as <see cref="Frame.Blend"/>.</param>
    /// <returns>The way in units of the world, never longer than the strength.</returns>
    public Vector2 GetOffset(float blend)
    {
        float moment = float.Lerp(previousSeconds, seconds, blend);
        float strengthNow = GetStrength(moment);

        if (strengthNow == 0f)
        {
            return Vector2.Zero;
        }

        float time = moment * ChangesPerSecond;
        int change = (int)time;
        float way = time - change;
        float smoothWay = way * way * (3f - (2f * way));
        return Vector2.Lerp(FindSide(change), FindSide(change + 1), smoothWay) * strengthNow;
    }

    /// <summary>It gets weaker fast at first and then slowly, like something heavy that comes to rest.</summary>
    private float GetStrength(float moment)
    {
        float left = length > 0f ? 1f - (moment / length) : 0f;
        return strength * left * left;
    }

    /// <summary>Gives where the view heads for, as a way with a length of 1. It begins in the middle.</summary>
    private Vector2 FindSide(int change)
    {
        if (change == 0)
        {
            return Vector2.Zero;
        }

        float aside = ((2f * SteadyNoise.FindNumber(number, change)) - 1f) * MostAside;
        (float sine, float cosine) = MathF.SinCos((change * MathF.PI) + (number * 2.4f) + aside);
        return new Vector2(cosine, sine);
    }
}
