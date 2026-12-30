// 261229_code
// 261229_documentation
namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Remembers that a key just changed something. A key that is held, or pressed again soon, is then one change for undo.</summary>
internal sealed class KeyChange
{
    /// <summary>Half a second, as for a slider.</summary>
    private const int StepsUntilSettled = 30;

    private int stepsLeft;

    public bool IsGoingOn => stepsLeft > 0;

    /// <summary>Says that a key changed something in this step.</summary>
    public void Begin()
    {
        stepsLeft = StepsUntilSettled;
    }

    /// <summary>Lets the time go on. Call it once in each step, before the keys are read.</summary>
    public void Step()
    {
        stepsLeft = Math.Max(0, stepsLeft - 1);
    }

    /// <summary>Forgets it, such as when somebody chooses something else.</summary>
    public void Settle()
    {
        stepsLeft = 0;
    }
}
