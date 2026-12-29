// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Figures;

/// <summary>Finds what does not fit together in a figure file.</summary>
internal static class FigureCheck
{
    private const string HowToCorrect = "When a program of the game writes this file, run it again. Otherwise correct it here.";

    /// <exception cref="ShvlchckException">Thrown when there is a mistake.</exception>
    public static void ThrowIfWrong(string fileName, IEnumerable<string> mistakes)
    {
        string[] all = [.. mistakes.Select(mistake => $"{fileName}: {mistake}")];

        if (all.Length > 0)
        {
            throw new ShvlchckException(FigureErrorCodes.WrongFigure, string.Join(Environment.NewLine, all));
        }
    }

    public static IEnumerable<string> FindMistakes(FigureFile file)
    {
        if (file.ShouldersY <= file.HipsY)
        {
            yield return $"shouldersY: The shoulders have to be above the hips. {HowToCorrect}";
        }

        foreach (IGrouping<FigureValue, FigureRange> twice in file.Values.GroupBy(range => range.Value).Where(ranges => ranges.Count() > 1))
        {
            yield return $"values: The number '{twice.Key}' is there more than once. {HowToCorrect}";
        }

        foreach (FigureRange range in file.Values.Where(range => range.From == range.To))
        {
            yield return $"values: '{range.Value}' needs two different numbers in 'from' and 'to', but both are "
                + FormattableString.Invariant($"{range.From}. {HowToCorrect}");
        }

        Dictionary<FigureValue, int> counts = file.Values.DistinctBy(range => range.Value).ToDictionary(range => range.Value, range => range.Count);

        foreach (FigurePart part in file.Parts)
        {
            if (part.Values.Count == 0 || !part.Values.All(counts.ContainsKey))
            {
                yield return $"parts: '{part.Name}' needs numbers, and all of them have to be in the list 'values' of the file. {HowToCorrect}";
                continue;
            }

            int combinations = part.Values.Aggregate(1, (count, value) => count * counts[value]);

            if (part.Cells.Count != combinations || part.Lefts.Count != counts[part.Values[0]])
            {
                yield return $"parts: '{part.Name}' needs {combinations} numbers in 'cells' and {counts[part.Values[0]]} in 'lefts', but has "
                    + $"{part.Cells.Count} and {part.Lefts.Count}. {HowToCorrect}";
            }
        }
    }

    /// <summary>Finds parts that are not on the picture.</summary>
    public static IEnumerable<string> FindMistakes(FigureFile file, int pictureWidth, int pictureHeight)
    {
        foreach (FigurePart part in file.Parts)
        {
            FigureCell cell = part.Cell;

            // Without these, there is no place of a picture to work out.
            if (part.Cells.Count == 0 || cell.Columns < 1)
            {
                yield return $"parts: '{part.Name}' needs at least one number in 'cells' and 1 or more in 'columns'. {HowToCorrect}";
                continue;
            }

            // A number in 'cells' has no limit, so the place of its picture can be too large for an int.
            long rowCount = (part.Cells.Max() / cell.Columns) + 1L;
            long rightEdge = (long)cell.Columns * cell.Width;
            long lowerEdge = cell.FirstRow + (rowCount * cell.Height);

            if (part.Cells.Min() < 0 || rightEdge > pictureWidth || lowerEdge > pictureHeight)
            {
                yield return $"parts: '{part.Name}' is partly outside {file.Picture}. {HowToCorrect}";
            }
        }
    }
}
