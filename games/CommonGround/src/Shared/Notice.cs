// 261230_code
// 261230_documentation
using Shvlchck.Finds;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>What has just happened, in words that stay on the screen for a while.</summary>
internal sealed class Notice(int stepsToStay)
{
    private string words = "";
    private int stepsLeft;

    /// <summary>The words, or null when they have been on the screen long enough.</summary>
    public string? Words => stepsLeft > 0 ? words : null;

    public void Step()
    {
        stepsLeft = Math.Max(0, stepsLeft - 1);
    }

    public void Clear()
    {
        stepsLeft = 0;
    }

    /// <summary>Says something more, after what is on the screen already.</summary>
    public void Add(string more)
    {
        words = stepsLeft > 0 ? $"{words}  {more}" : more;
        stepsLeft = stepsToStay;
    }

    /// <summary>Says which things came or went, or nothing when none did.</summary>
    /// <param name="pattern">The words, where {things} is the list.</param>
    /// <param name="changes">What came or went.</param>
    public void Add(string pattern, IEnumerable<ThingChange> changes)
    {
        string things = string.Join(", ", changes.Select(change => Count(change.Thing.Name, change.Count)));

        if (things.Length > 0)
        {
            Add(pattern.Replace("{things}", things, StringComparison.Ordinal));
        }
    }

    /// <summary>Writes a thing with how many there are.</summary>
    public static string Count(string name, int count)
    {
        return Math.Abs(count) > 1 ? $"{Math.Abs(count)} x {name}" : name;
    }
}
