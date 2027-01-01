// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.PixelArt.Side.Files;
using Shvlchck.PixelArt.Side.Puppets;
using Shvlchck.Graphics;

namespace Shvlchck.PixelArt.Side.Figures;

/// <summary>All pictures of a figure, and what they were made from.</summary>
/// <param name="Name">The name of its file.</param>
/// <param name="Sheet">The pictures.</param>
/// <param name="Figure">The figure.</param>
internal sealed record FigureSheet(string Name, MotionSheet Sheet, Figure Figure)
{
    private const string FileExtension = ".json";

    /// <summary>So many pictures are beside each other in a game, also when no movement has as many.</summary>
    private const int UsualColumns = 16;

    /// <summary>Draws the figures of all files in a folder.</summary>
    /// <param name="data">The folder.</param>
    /// <param name="isNarrow">Whether a sheet is only as wide as its longest movement, so that one picture has nothing empty beside it.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake.</exception>
    public static IReadOnlyList<FigureSheet> DrawAll(GameData data, bool isNarrow = false)
    {
        ColorsFile colors = data.Read(ColorsFile.FileName, ColorsFile.Format);
        return
        [
            .. data.FileNames
                .Where(name => name.EndsWith(FileExtension, StringComparison.Ordinal) && name != ColorsFile.FileName)
                .Order(StringComparer.Ordinal)
                .Select(name => Draw(data, name, colors, isNarrow)),
        ];
    }

    private static FigureSheet Draw(GameData data, string fileName, ColorsFile colors, bool isNarrow)
    {
        FigureFile file = data.Read(fileName, FigureFile.Format);

        if (new FigureCheck(file, colors).FindMistake() is string mistake)
        {
            throw new ShvlchckException(MotionLibrary.ErrorCode, $"{fileName}: {mistake}");
        }

        Figure figure = new(file);
        FigurePainter painter = new(figure, colors);
        int longestMotion = file.Motions.Values.Max(motion => motion.Frames);
        CellCollector cells = new(file.Frame, isNarrow ? Math.Min(longestMotion, UsualColumns) : UsualColumns);
        List<SheetMotion> motions = [];

        foreach ((string name, FigureMotion motion) in file.Motions.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            IEnumerable<Image> pictures = Enumerable.Range(0, motion.Frames).Select(frame => painter.Draw(name, frame));
            motions.Add(new SheetMotion(name, motion, cells.Add(pictures)));
        }

        return new FigureSheet(fileName[..^FileExtension.Length], new MotionSheet(cells.Join(), file.Frame, motions), figure);
    }
}
