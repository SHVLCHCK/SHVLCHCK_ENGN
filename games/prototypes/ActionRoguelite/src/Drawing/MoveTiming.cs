// 261230_code
// 261230_documentation
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Figures;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>
/// Fits a movement to the times in <c>moves.json</c>. The movement names the moments in which the parts of the move begin, such as <c>strike</c>. So a blade is
/// down in the step in which the blow counts, whatever the times are.
/// </summary>
internal static class MoveTiming
{
    /// <summary>Finds how much of a movement is over.</summary>
    /// <param name="movement">The movement.</param>
    /// <param name="parts">The parts of the move that it shows.</param>
    /// <param name="partIndex">Which part goes on.</param>
    /// <param name="partProgress">How much of that part is over, from 0 to 1.</param>
    /// <returns>A number from 0 to 1.</returns>
    /// <exception cref="ArgumentException">Thrown when the movement does not name the moment in which a part begins.</exception>
    public static float Find(FigureMovement movement, IReadOnlyList<MovePart> parts, int partIndex, float partProgress)
    {
        return float.Lerp(FindBeginning(movement, parts, partIndex), FindBeginning(movement, parts, partIndex + 1), partProgress);
    }

    private static float FindBeginning(FigureMovement movement, IReadOnlyList<MovePart> parts, int partIndex)
    {
        if (partIndex == 0)
        {
            return 0f;
        }

        if (partIndex == parts.Count)
        {
            return 1f;
        }

        string name = GetName(parts[partIndex]);

        for (int index = 0; index < movement.Moments.Count; index++)
        {
            if (movement.Moments[index].Name == name)
            {
                return movement.Moments[index].At;
            }
        }

        throw new ArgumentException($"The movement '{movement.Name}' needs a moment '{name}', because its move has such a part.", nameof(movement));
    }

    private static string GetName(MovePart part)
    {
        return part switch
        {
            WindUpPart => "windUp",
            WarnPart => "warn",
            StrikePart => "strike",
            DashPart => "dash",
            RestPart => "rest",
            OwnPart own => own.Name,
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "No figure of this game shows such a part yet."),
        };
    }
}
