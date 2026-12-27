// 261227_code
// 261227_documentation
namespace Shvlchck.Graphics;

/// <summary>How a flame changes its brightness: slowly and unevenly. Multiply the <see cref="Lamp.Strength"/> by it.</summary>
/// <remarks>
/// The time decides how bright it is, and nothing is remembered. So it needs no random numbers of the game, and the same moment
/// always looks the same.
/// </remarks>
public readonly record struct LampFlicker
{
    /// <summary>The most changes in one second. Two of them make one flash, so that there are always fewer than three in a second. More than three can make people ill.</summary>
    public const float MostChangesPerSecond = 5f;

    /// <summary>Describes a flame.</summary>
    /// <param name="amount">How much of the light can go away, from 0 for a steady light to 1.</param>
    /// <param name="changesPerSecond">
    /// How often the light heads for another brightness in one second, above 0 and at most <see cref="MostChangesPerSecond"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    public LampFlicker(float amount, float changesPerSecond)
    {
        NumberCheck.ThrowIfNotPart(amount, nameof(amount));
        NumberCheck.ThrowIfNotAboveZero(changesPerSecond, nameof(changesPerSecond));

        if (changesPerSecond > MostChangesPerSecond)
        {
            throw new ArgumentOutOfRangeException(
                nameof(changesPerSecond),
                changesPerSecond,
                $"A light can change at most {MostChangesPerSecond} times in one second, because faster flashes can make people ill.");
        }

        Amount = amount;
        ChangesPerSecond = changesPerSecond;
    }

    /// <summary>Gets how much of the light can go away, from 0 for a steady light to 1.</summary>
    public float Amount { get; }

    /// <summary>Gets how often the light heads for another brightness in one second.</summary>
    public float ChangesPerSecond { get; }

    /// <summary>Finds out how bright the flame is at one moment.</summary>
    /// <param name="seconds">The time, such as the seconds since the game started.</param>
    /// <param name="lampNumber">Any number. Lamps with different numbers do not flicker together.</param>
    /// <returns>A number from 1 - <see cref="Amount"/> to 1.</returns>
    public float GetBrightness(double seconds, int lampNumber)
    {
        // Each lamp begins at another moment, so that they do not all turn at the same time.
        double time = (seconds * ChangesPerSecond) + FindNumber(lampNumber, 0);
        long change = (long)Math.Floor(time);
        float way = (float)(time - change);
        float smoothWay = way * way * (3f - (2f * way));
        float missing = float.Lerp(FindNumber(lampNumber, change), FindNumber(lampNumber, change + 1), smoothWay);
        return 1f - (Amount * missing);
    }

    /// <summary>Gives a number from 0 to 1 that looks random, but is always the same for the same lamp and change.</summary>
    private static float FindNumber(int lampNumber, long change)
    {
        // Multiplying by large odd numbers and folding the upper bits down spreads neighbors far apart.
        ulong bits = ((ulong)change * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)lampNumber * 0xD6E8FEB86659FD93UL);
        bits = (bits ^ (bits >> 32)) * 0xD6E8FEB86659FD93UL;
        bits ^= bits >> 32;
        return (uint)bits / (float)uint.MaxValue;
    }
}
