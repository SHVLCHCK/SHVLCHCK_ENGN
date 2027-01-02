// 270101_code
// 270101_documentation
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary;

/// <summary>How a game shows a picture that it just got. The pictures command and IMGEDTR say it.</summary>
/// <param name="Lines">What the game has now and how to use it, as sentences and lines for a data file.</param>
/// <param name="Section">The section of the guide with an example.</param>
/// <param name="Library">The library of the engine that it takes, or null when every game has it.</param>
internal sealed record PictureAdvice(IReadOnlyList<string> Lines, string Section, string? Library)
{
    private const string Maps = "Shvlchck.MapViews";
    private const string LibrarySection = "Pictures from the library";

    /// <summary>Finds the advice for a picture.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="files">The files of the library that it comes from.</param>
    public static PictureAdvice Create(LibraryPicture picture, PictureFiles files)
    {
        string path = LibraryPictures.GetPath(picture.Name, picture.Name);
        return files.FindParts(picture) switch
        {
            PictureParts.Pieces => CreateForPieces(picture, files.ReadPieces(picture), $"{path}.json"),
            PictureParts.Movements => CreateForMovements(picture),
            PictureParts.Joints => new(
                [$"{path}.json has its joints, and {LibraryPictures.GetPath(picture.Name, "movements.json")} its movements. JointedFigure loads both."],
                "Somebody with joints",
                "Shvlchck.JointedFigures"),
            _ => CreateForWhole(picture, $"{path}.png"),
        };
    }

    private static PictureAdvice CreateForPieces(LibraryPicture picture, PicturePiecesFile file, string path)
    {
        bool isFromSide = picture.Card.View == PictureView.FromTheSide;
        string mapClass = isFromSide ? "SideGround" : "MapGround";

        if (file.PixelsPerTile is null)
        {
            return new([$"{path} has these pieces: {ListPieces(file)}. PicturePieces draws each by its name."], LibrarySection, Library: null);
        }

        // Cartoons are drawn smooth, and their tiles are larger than those of pixel art.
        string size = $"\"pixelsPerTile\": {file.PixelsPerTile}{(picture.Card.Style == PictureStyle.Cartoon ? ", \"isSmooth\": true" : string.Empty)}";

        if (picture.Card.Kind == PictureKind.Ground)
        {
            return new(
                [$"For a map with {mapClass}, name it in the map's ground.json:", $"  {size}, \"groundPieces\": \"{path}\"", .. DescribeMarks(file, isFromSide)],
                LibrarySection,
                Maps);
        }

        bool isFence = picture.Card.Kind == PictureKind.Fence;
        bool isWhole = isFence || file.Pieces.Count == 1;
        string mark = isFence ? "fence" : picture.Name;
        string rest = isFence ? ", \"joins\": []" : isWhole ? string.Empty : $", \"piece\": \"{file.Pieces.Keys.First()}\"";
        List<string> lines =
        [
            $"For a map with {mapClass}, give it a mark in the map's ground.json, such as '{mark}':",
            $"  \"pieces\": {{ \"{mark}\": {{ \"file\": \"{path}\"{rest} }} }}",
        ];

        if (picture.Card.Style == PictureStyle.Cartoon)
        {
            lines.Add($"The same file needs {size}, as for all cartoons from above. Use a cartoon ground with it, because pixel art has other tiles.");
        }

        if (file.Pieces.Count > 1)
        {
            lines.Add($"It has these pieces: {ListPieces(file)}.");
        }

        if (file.Pieces.Values.Max(piece => (piece.TilesWide ?? 1) * (piece.TilesDeep ?? 1)) > 1)
        {
            PicturePiece largest = file.Pieces.Values.MaxBy(piece => (piece.TilesWide ?? 1) * (piece.TilesDeep ?? 1))!;
            lines.Add(
                $"It covers {largest.TilesWide ?? 1} x {largest.TilesDeep ?? 1} tiles. The mark is on the lower left one, and the others need a solid tile with a mark of "
                    + "their own, such as 'covered'.");
        }

        return new(lines, LibrarySection, Maps);
    }

    private static IEnumerable<string> DescribeMarks(PicturePiecesFile file, bool isFromSide)
    {
        string[] usual = ["ground", "wall-top", "wall-front"];
        return isFromSide ? [] : [$"Its other grounds are marks of the map: {string.Join(", ", file.Pieces.Keys.Except(usual))}."];
    }

    private static PictureAdvice CreateForMovements(LibraryPicture picture)
    {
        string[] files = [.. picture.FileNames.Where(name => name.EndsWith(".json", StringComparison.Ordinal))];
        List<string> lines =
            [$"{string.Join(" and ", files)} {(files.Length == 1 ? "has" : "have")} its movements. AnimationSheet loads them, and AnimationPicture draws them."];

        if (picture.Card is { Kind: PictureKind.Person, View: PictureView.FromAbove })
        {
            lines.Add("For somebody who stands and walks, WalkingPicture is shorter, as \"A picture instead of a block\" in the guide shows.");
        }

        if (picture.Card.Style == PictureStyle.Cartoon)
        {
            lines.Add("Give AnimationPicture TextureFilter.Smooth as its last value, or the lines of the cartoon become jagged.");
        }

        return new(lines, "An animation", "Shvlchck.Animation");
    }

    private static PictureAdvice CreateForWhole(LibraryPicture picture, string path)
    {
        return (picture.Card.Kind, picture.Card.View) switch
        {
            (PictureKind.FarAway, _) => new([$"{path} is for behind a level. FarPicture repeats it and moves it slowly."], LibrarySection, Maps),
            (_, PictureView.In3D) => new([$"{path} covers surfaces of a 3D world, such as the floor of a room."], "A room from a map", Library: null),
            _ => new([$"{path} is one whole picture. Image.Load reads it, and a Sprite draws it."], "Draw", Library: null),
        };
    }

    private static string ListPieces(PicturePiecesFile file)
    {
        return string.Join(", ", file.Pieces.Keys);
    }
}
