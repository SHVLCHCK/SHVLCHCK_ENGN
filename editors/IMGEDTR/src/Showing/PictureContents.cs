// 270101_code
// 270101_documentation
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Everything that is in the files of one picture. Reading it takes a moment, so it happens beside the program.</summary>
/// <param name="Picture">The picture.</param>
internal sealed record PictureContents(LibraryPicture Picture)
{
    private const string MovementsFileName = "movements.json";

    /// <summary>The whole picture, or the sheet with all pieces. What moves has its own sheets.</summary>
    public Image? Sheet { get; private init; }

    public PicturePiecesFile? Pieces { get; private init; }

    public IReadOnlyList<AnimationSheet> Animations { get; private init; } = [];

    public FigureContents? Figure { get; private init; }

    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static PictureContents Read(GameData data, LibraryPicture picture)
    {
        PictureFiles files = new(data);

        switch (files.FindParts(picture))
        {
            case PictureParts.Pieces:
                PicturePiecesFile pieces = files.ReadPieces(picture);
                return new PictureContents(picture) { Pieces = pieces, Sheet = Image.Load(data, pieces.Picture) };

            case PictureParts.Movements:
                IEnumerable<string> sheets = picture.FileNames.Where(name => name.EndsWith(".json", StringComparison.Ordinal));
                return new PictureContents(picture) { Animations = [.. sheets.Select(name => AnimationSheet.Load(data, name))] };

            case PictureParts.Joints:
                return new PictureContents(picture) { Figure = ReadFigure(data, picture) };

            default:
                return new PictureContents(picture) { Sheet = Image.Load(data, LibraryPictures.GetPath(picture.Name, $"{picture.Name}.png")) };
        }
    }

    private static FigureContents ReadFigure(GameData data, LibraryPicture picture)
    {
        JointedFigureFile file = data.Read(LibraryPictures.GetPath(picture.Name, $"{picture.Name}.json"), JointedFigureFile.Format);
        JointedMovementsFile movements = data.Read(LibraryPictures.GetPath(picture.Name, MovementsFileName), JointedMovementsFile.Format);
        return new FigureContents(file, movements, Image.Load(data, file.Picture));
    }
}

/// <summary>The files of a figure with joints.</summary>
/// <param name="File">Its parts.</param>
/// <param name="Movements">Its movements.</param>
/// <param name="Sheet">The picture with all parts.</param>
internal sealed record FigureContents(JointedFigureFile File, JointedMovementsFile Movements, Image Sheet);
