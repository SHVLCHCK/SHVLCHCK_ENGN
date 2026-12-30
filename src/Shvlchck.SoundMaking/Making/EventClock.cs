// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>
/// Says when the next of many small sounds comes. Like real drops, they do not wait for each other: sometimes two come at once, and
/// sometimes none for a while.
/// </summary>
internal struct EventClock
{
    /// <summary>How many more are expected on average until the next one comes.</summary>
    private float untilNext;
    private float expected;
    private float passed;

    public EventClock(ref Chance chance)
    {
        untilNext = Wait(ref chance);
    }

    /// <summary>Begins the next block.</summary>
    /// <param name="perSecond">How many come in a second on average. It can be different in each block.</param>
    public void BeginBlock(float perSecond)
    {
        expected = perSecond * SoundGenerator.BlockSeconds;
        passed = 0f;
    }

    /// <summary>Finds the next one in this block.</summary>
    /// <param name="chance">Says when the one after it comes.</param>
    /// <param name="sample">Gets the sample in the block where it begins.</param>
    /// <returns>Whether there is another one in this block.</returns>
    public bool TryNext(ref Chance chance, out int sample)
    {
        sample = 0;

        if (untilNext > expected - passed)
        {
            untilNext -= expected - passed;
            passed = expected;
            return false;
        }

        passed += untilNext;
        sample = Math.Min((int)(passed / expected * SoundGenerator.BlockLength), SoundGenerator.BlockLength - 1);
        untilNext = Wait(ref chance);
        return true;
    }

    private static float Wait(ref Chance chance)
    {
        return -MathF.Log(1f - chance.Next());
    }
}
