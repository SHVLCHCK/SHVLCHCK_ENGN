// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.Games.ActionRoguelite.Story;

/// <summary>Pages that are being read, one after the other. Any press turns the page, and one press can leave them all.</summary>
internal sealed class StoryReading
{
    /// <summary>A button that was held when the page came must not turn it at once.</summary>
    private const int StepsBeforeTurning = 20;

    private readonly IReadOnlyList<StoryPage> pages;
    private int stepsShown;

    /// <param name="pages">The pages, which are not empty.</param>
    public StoryReading(IReadOnlyList<StoryPage> pages)
    {
        this.pages = pages;
    }

    /// <summary>Which page shows, counted from 0.</summary>
    public int Number { get; private set; }

    public StoryPage Page => pages[Number];

    public bool IsOver { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <param name="isTurning">Whether a key or button was pressed that turns the page.</param>
    /// <param name="isLeaving">Whether the player wants to skip all pages.</param>
    public void Step(bool isTurning, bool isLeaving)
    {
        stepsShown++;

        if (isLeaving)
        {
            IsOver = true;
        }
        else if (isTurning && stepsShown > StepsBeforeTurning)
        {
            stepsShown = 0;
            IsOver = Number + 1 >= pages.Count;
            Number = Math.Min(Number + 1, pages.Count - 1);
        }
    }
}
