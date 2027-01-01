// 270101_code
// 270101_documentation
namespace Shvlchck.PixelArt;

/// <summary>Finds what has to be played before a movement, so that hair and a shovel already swing at its first picture.</summary>
internal static class EarlierMotions
{
    /// <summary>After this many rounds, swinging hair does the same in every round, so the end of a loop fits its start.</summary>
    private const int RoundsBeforeLoop = 5;

    /// <summary>Lists the movements to play first, in their order.</summary>
    /// <param name="name">The movement.</param>
    /// <param name="getFile">Gives what the file of a movement says.</param>
    /// <returns>The names. One that repeats is there several times.</returns>
    public static IReadOnlyList<string> Find(string name, Func<string, IKeyedMotion> getFile)
    {
        IKeyedMotion motion = getFile(name);
        List<string> earlier = [];

        if (motion.After is string before)
        {
            earlier.AddRange(Find(before, getFile));
            earlier.Add(before);
        }

        if (motion.Repeats)
        {
            earlier.AddRange(Enumerable.Repeat(name, RoundsBeforeLoop));
        }

        return earlier;
    }
}
