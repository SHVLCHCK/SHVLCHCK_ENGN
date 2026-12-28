// 261228_code
// 261228_documentation
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Showing;

/// <summary>
/// Chooses the picture of each part of a person from numbers. In one step it goes at most one picture further, so no change ever skips a
/// picture, however suddenly the numbers change.
/// </summary>
internal sealed class PictureChoice
{
    /// <summary>How far a number has to be from the shown picture before another one shows, in pictures. So nobody trembles between two.</summary>
    private const float Patience = 0.6f;

    private readonly FigureRange?[] ranges = new FigureRange?[Enum.GetValues<FigureValue>().Length];
    private readonly int[] steps;

    public PictureChoice(FigureFile file)
    {
        steps = new int[ranges.Length];

        foreach (FigureRange range in file.Values)
        {
            ranges[(int)range.Value] = range;
        }
    }

    /// <summary>Goes to the picture for a number, or one picture nearer to it.</summary>
    public void MoveTo(FigureValue value, float number, bool isAtOnce)
    {
        if (ranges[(int)value] is not FigureRange range)
        {
            return;
        }

        float goal = Math.Clamp((number - range.From) / (range.To - range.From), 0f, 1f) * (range.Count - 1);
        ref int step = ref steps[(int)value];

        if (isAtOnce)
        {
            step = (int)MathF.Round(goal);
        }
        else if (MathF.Abs(goal - step) > Patience)
        {
            step += MathF.Sign(goal - step);
        }
    }

    /// <summary>Gets which picture shows for a number, from 0. Parts can combine several numbers.</summary>
    public int GetStep(FigureValue value)
    {
        return steps[(int)value];
    }

    /// <summary>Gets how many pictures there are for a number.</summary>
    public int GetCount(FigureValue value)
    {
        return ranges[(int)value]?.Count ?? 1;
    }

    /// <summary>Finds the place of a part's picture in its list of cells.</summary>
    public int FindCombination(FigurePart part)
    {
        int combination = 0;

        for (int index = 0; index < part.Values.Count; index++)
        {
            combination = (combination * GetCount(part.Values[index])) + GetStep(part.Values[index]);
        }

        return combination;
    }
}
