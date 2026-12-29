// 261229_code
// 261229_documentation
namespace Shvlchck.SoundMaking;

/// <summary>A number from 0 to 1 that wanders softly from one value to the next, and never in the same way again.</summary>
internal struct Wander
{
    private float from;
    private float to;
    private float progress;
    private float pace;

    public Wander(ref Chance chance)
    {
        from = chance.Next();
        to = chance.Next();
        progress = chance.Next();
        pace = chance.Between(0.6f, 1.6f);
        Value = from;
    }

    public float Value { get; private set; }

    /// <summary>Goes on by one block.</summary>
    /// <param name="chance">Says where it goes.</param>
    /// <param name="seconds">About how long it takes from one value to the next.</param>
    public void MoveOn(ref Chance chance, float seconds)
    {
        progress += SoundGenerator.BlockSeconds * pace / seconds;

        if (progress >= 1f)
        {
            from = to;
            to = chance.Next();
            progress = 0f;
            pace = chance.Between(0.6f, 1.6f);
        }

        Value = from + ((to - from) * progress * progress * (3f - (2f * progress)));
    }
}
