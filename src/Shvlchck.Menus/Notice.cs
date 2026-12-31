// 261230_code
// 261230_documentation
namespace Shvlchck.Menus;

/// <summary>What has just happened, in words that stay on the screen for a while.</summary>
/// <param name="stepsToStay">How many steps the words stay.</param>
public sealed class Notice(int stepsToStay)
{
    private string words = "";
    private int stepsLeft;

    /// <summary>Gets the words, or null when they have been on the screen long enough.</summary>
    public string? Words => stepsLeft > 0 ? words : null;

    /// <summary>Goes on by one step. A game can wait with it while something else is read.</summary>
    public void Step()
    {
        stepsLeft = Math.Max(0, stepsLeft - 1);
    }

    /// <summary>Takes the words away at once.</summary>
    public void Clear()
    {
        stepsLeft = 0;
    }

    /// <summary>Says something more, after what is on the screen already.</summary>
    /// <param name="more">The words.</param>
    public void Add(string more)
    {
        words = stepsLeft > 0 ? $"{words}  {more}" : more;
        stepsLeft = stepsToStay;
    }
}
