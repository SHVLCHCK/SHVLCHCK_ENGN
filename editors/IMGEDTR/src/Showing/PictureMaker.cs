// 270101_code
// 270101_documentation
using Shvlchck.Animation;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Drawing;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>Finishes a picture that was prepared beside the program. Only the thread of the program may use the graphics card.</summary>
/// <param name="graphics">The graphics card.</param>
internal delegate ShownPicture PictureFinish(GraphicsDevice graphics);

/// <summary>Makes what can be drawn out of the files of a picture. All the slow work is done before the result is given.</summary>
/// <param name="file">The colors of the backgrounds.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class PictureMaker(EditorFile file, int stepsPerSecond)
{
    /// <summary>How many pixels a drawn figure has on a card. It is enough for the largest cards.</summary>
    private const int FigureWidthOnCard = 480;

    private const int ChosenFigureWidth = 900;

    /// <summary>The tiles of pieces that do not say it.</summary>
    private const int UsualPixelsPerTile = 32;

    /// <summary>Gives the names of everything that can be chosen in a picture: its movements or its pieces. A picture of one piece has none.</summary>
    public static IReadOnlyList<string> FindParts(PictureContents contents)
    {
        return contents switch
        {
            { Figure: FigureContents figure } => [.. figure.Movements.Movements.Keys],
            { Pieces: PicturePiecesFile { Pieces.Count: > 1 } file } => [.. file.Pieces.Keys],
            _ => [.. contents.Animations.SelectMany(sheet => sheet.Names).Distinct()],
        };
    }

    /// <summary>Finds the movement that says most about somebody: a walk, or else anything in which something moves. Without movements, it is null.</summary>
    public static string? FindMovement(PictureContents contents)
    {
        if (contents.Figure is FigureContents figure)
        {
            return figure.Movements.Movements.Where(movement => movement.Value.RoundLength is not null).Select(movement => movement.Key).FirstOrDefault()
                ?? (figure.Movements.Movements.ContainsKey(FigurePicture.Stand) ? FigurePicture.Stand : figure.Movements.Movements.Keys.First());
        }

        if (contents.Animations.Count == 0)
        {
            return null;
        }

        AnimationSheet sheet = FindSheet(contents, contents.Picture.Card.Shows);
        string shows = FindStill(contents, sheet);
        string side = MovementName.Read(shows).Side;
        SpriteAnimation[] sameSide = [.. sheet.Names.Where(name => MovementName.Read(name).Side == side).Select(name => sheet[name])];
        SpriteAnimation? walk = sameSide.Where(movement => movement is { FramesPerUnit: not null, Repeats: true }).MinBy(movement => movement.UsualUnitsPerSecond);
        return (walk ?? sameSide.Where(HasSeveralFrames).OrderBy(movement => movement.Name != shows).FirstOrDefault())?.Name ?? shows;
    }

    /// <summary>Prepares what a card shows: the picture that stands for it, and the movement for the time when the mouse is on it.</summary>
    public PictureFinish PrepareCard(PictureContents contents)
    {
        return Prepare(contents, FindMovement(contents), FigureWidthOnCard, file.CardPictureShape, isTrimmed: true);
    }

    /// <summary>Prepares the large picture.</summary>
    /// <param name="contents">The files of the picture.</param>
    /// <param name="part">The movement or the piece, or null for all pieces together.</param>
    public PictureFinish PrepareChosen(PictureContents contents, string? part)
    {
        return Prepare(contents, part, ChosenFigureWidth, file.ChosenPictureShape, isTrimmed: false);
    }

    /// <summary>Gives only the image of a large picture, for one that shows already and gets other colors.</summary>
    /// <param name="contents">The files of the picture.</param>
    /// <param name="part">The movement or the piece, or null for all pieces together.</param>
    public static Image CutImage(PictureContents contents, string? part)
    {
        if (contents.Figure is FigureContents figure)
        {
            return figure.Sheet;
        }

        return contents.Animations.Count > 0
            ? MovementFrames.Cut(FindSheet(contents, part), part!, part!, isTrimmed: false).Strip
            : Images.Trim(CutPiece(contents, part));
    }

    /// <summary>Prepares somebody who only stands beside another picture.</summary>
    public PictureFinish PreparePerson(PictureContents contents, string movement)
    {
        MovementFrames frames = MovementFrames.Cut(FindSheet(contents, movement), movement, movement, isTrimmed: true);
        return graphics => new MovingPicture(graphics, frames, isPixelArt: true, stepsPerSecond);
    }

    private PictureFinish Prepare(PictureContents contents, string? part, int figureWidth, float shape, bool isTrimmed)
    {
        PictureCard card = contents.Picture.Card;
        bool isPixelArt = card.Style == PictureStyle.PixelArt;

        if (contents.Figure is FigureContents figure)
        {
            PixelSize size = new(figureWidth, Math.Max(1, (int)(figureWidth * shape)));
            return graphics => new FigurePicture(graphics, figure, card.ShowsWith ?? [], part!, size, file.FindBackground(card), stepsPerSecond);
        }

        if (contents.Animations.Count > 0)
        {
            AnimationSheet sheet = FindSheet(contents, part);
            MovementFrames frames = MovementFrames.Cut(sheet, part!, isTrimmed ? FindStill(contents, sheet) : part!, isTrimmed);
            return graphics => new MovingPicture(graphics, frames, isPixelArt, stepsPerSecond);
        }

        // The empty space beside a house with a long shadow would move it out of the middle.
        Image image = Images.Trim(CutPiece(contents, part));
        return graphics => new StillPicture(graphics, image, isPixelArt, contents.Pieces?.PixelsPerTile);
    }

    private static Image CutPiece(PictureContents contents, string? role)
    {
        Image sheet = contents.Sheet!;

        if (contents.Pieces is not PicturePiecesFile file)
        {
            return sheet;
        }

        if (role is null)
        {
            return PieceShow.Show(sheet, file.Pieces, contents.Picture.Card.Kind, contents.Picture.Card.View, file.PixelsPerTile ?? UsualPixelsPerTile);
        }

        PicturePiece piece = file.Pieces[role];
        return Images.Cut(sheet, new ImageArea(piece.X, piece.Y, piece.Width, piece.Height));
    }

    /// <summary>Somebody can have several sheets with movements. Each movement is in one of them.</summary>
    private static AnimationSheet FindSheet(PictureContents contents, string? movement)
    {
        return contents.Animations.FirstOrDefault(sheet => movement is not null && sheet.Contains(movement)) ?? contents.Animations[0];
    }

    private static string FindStill(PictureContents contents, AnimationSheet sheet)
    {
        return contents.Picture.Card.Shows is string shows && sheet.Contains(shows) ? shows : sheet.Names[0];
    }

    private static bool HasSeveralFrames(SpriteAnimation movement)
    {
        return Enumerable.Range(0, movement.FrameCount).Select(movement.GetCell).Distinct().Count() > 1;
    }
}
