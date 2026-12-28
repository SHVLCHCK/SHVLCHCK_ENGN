// 261228_code
// 261228_documentation
namespace Shvlchck.Games.WellSpoken.Files;

/// <summary>Finds what does not fit together in a figure file. That happens when somebody changes it by hand.</summary>
internal static class FigureCheck
{
    private const string HowToCorrect = "Do not change this file by hand. Run the art program of the game again.";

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
            int lastRow = part.Cells.Max() / cell.Columns;

            if (part.Cells.Min() < 0 || cell.Columns * cell.Width > pictureWidth || cell.FirstRow + ((lastRow + 1) * cell.Height) > pictureHeight)
            {
                yield return $"parts: '{part.Name}' is partly outside {file.Picture}. {HowToCorrect}";
            }
        }
    }
}
