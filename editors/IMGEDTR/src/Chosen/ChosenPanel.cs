// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The right side of the library: the chosen picture, large, with everything that is known about it, and how it gets into a game.</summary>
/// <param name="chosen">The picture.</param>
/// <param name="painter">Draws it.</param>
/// <param name="file">The sizes.</param>
/// <param name="shelf">The library.</param>
/// <param name="copying">Copies the picture into a game.</param>
/// <param name="swapping">Puts the picture in the place of a stand-in.</param>
/// <param name="sorting">Says whether a new picture stays.</param>
/// <param name="engineFolder">The engine's repository, or an empty text when the editor does not run from it.</param>
internal sealed class ChosenPanel(
    ChosenPicture chosen,
    PicturePainter painter,
    EditorFile file,
    PictureShelf shelf,
    PictureCopying copying,
    StandInSwapping swapping,
    SortingBox sorting,
    string engineFolder)
{
    private const string AnyGame = "games/MyGame";
    private const int MostParts = 5;

    private readonly PartsList parts = new(chosen);

    private (LibraryPicture Picture, PictureContents? Contents, string? Part)? described;
    private (LibraryPicture Picture, GameFolder? Game)? written;
    private string tagsText = "";
    private string sizeText = "";

    /// <summary>The command that copies the picture into a game, or an empty text while the library is packed.</summary>
    public string Command { get; private set; } = "";

    /// <summary>The command or the line of code, in the step in which somebody wants to copy it, and otherwise null.</summary>
    public string? CopiedText { get; private set; }

    /// <summary>The name of the picture that was saved last, or null.</summary>
    public string? SavedName { get; set; }

    /// <summary>What is said below the name of that picture.</summary>
    public string SavedWords { get; set; } = "";

    /// <summary>Whether somebody wants to change the colors of the picture. It is true in one step.</summary>
    public bool WantsColors { get; private set; }

    /// <summary>Whether somebody wants to try the picture on a map. It is true in one step.</summary>
    public bool WantsMap { get; private set; }

    public PictureCopying Copying => copying;

    public StandInSwapping Swapping => swapping;

    /// <summary>Describes the whole side.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="window">The window.</param>
    /// <param name="canSort">Whether a new picture can be kept or removed in this tab.</param>
    public void Show(ToolScreen screen, GameWindow window, bool canSort)
    {
        CopiedText = null;
        WantsColors = false;
        WantsMap = false;
        screen.BeginArea("chosen", AreaSide.Right, file.ChosenWidth, file.LeastAreaWidth);

        if (chosen.Picture is LibraryPicture picture)
        {
            Describe(picture);
            screen.BeginArea("about", AreaSide.Rest, options: AreaOptions.NoPadding);
            ShowPicture(screen, picture);
            screen.Heading(picture.Card.Name);

            if (picture.Name == SavedName)
            {
                screen.Note(SavedWords);
            }

            if (picture.Card.IsNew == true)
            {
                ShowNewness(screen, picture, canSort);
            }

            copying.Show(screen, window, picture);
            swapping.Show(screen, copying.Game, picture);
            CopiedText ??= copying.CopiedText;
            ShowMap(screen, picture);
            ShowColoring(screen, picture);
            ShowWords(screen, picture);
            parts.Show(screen, MostParts);
            ShowCommand(screen, window, picture);
            screen.EndArea();
        }
        else
        {
            screen.Heading("No picture is chosen");
            screen.Note("Click a card, and its picture is here, large and with everything that is known about it.");
        }

        screen.EndArea();
    }

    public void ReportState(GameState state)
    {
        state.Add("picture", chosen.Picture?.Name);
        state.Add("part", chosen.Part);
        state.Add("isReading", chosen.IsReading);
        state.Add("problem", chosen.Problem);
        state.Add("size", sizeText);
        state.Add("command", Command);
        state.Add("hasPerson", chosen.Person is not null);
        copying.ReportState(state.AddGroup("copying"));
        swapping.ReportState(state.AddGroup("swapping"));
    }

    private void ShowPicture(ToolScreen screen, LibraryPicture picture)
    {
        float width = screen.GetFreeWidth();

        if (width > 0f)
        {
            OwnControl place = screen.AddOwnControl("large picture", 0f, width * file.ChosenPictureShape);
            painter.PaintLarge(screen, picture.Card, chosen.Shown, chosen.Person, place.Area);
        }
    }

    private void ShowNewness(ToolScreen screen, LibraryPicture picture, bool canSort)
    {
        if (canSort)
        {
            sorting.Show(screen, picture);
        }
        else
        {
            screen.Note("It is new. In the tab New you say whether it stays.");
        }
    }

    /// <summary>Shows the button for the map. Only sets and grounds have it.</summary>
    private void ShowMap(ToolScreen screen, LibraryPicture picture)
    {
        if (!MapPage.IsFor(picture, chosen.Contents))
        {
            return;
        }

        screen.Separator();
        WantsMap = screen.Button("Try it on a map");
        screen.Hint("Opens a small map on which you draw with it, such as a yard with a gate. Nothing of it is saved.");
    }

    /// <summary>Shows the button for other colors, or says in one line why this picture cannot have them.</summary>
    private void ShowColoring(ToolScreen screen, LibraryPicture picture)
    {
        screen.Separator();

        if (RecipeColors.FindReasonAgainst(picture) is string reason)
        {
            screen.Note(reason);
            return;
        }

        WantsColors = screen.Button("Change colors");
        screen.Hint(shelf.IsPacked
            ? "Shows it in other colors. This one stays as it is."
            : "Gives it other colors, and saves it as a new picture. This one stays as it is.");
    }

    private void ShowWords(ToolScreen screen, LibraryPicture picture)
    {
        screen.Separator();
        screen.Text(picture.Card.About);
        screen.Note(tagsText);
        screen.Note(sizeText);

        if (chosen.Problem is string problem)
        {
            screen.Heading("It cannot be shown");
            screen.Text(problem);
        }
    }

    private void ShowCommand(ToolScreen screen, GameWindow window, LibraryPicture picture)
    {
        screen.Separator();
        screen.Heading("For an AI, or by hand");

        if (shelf.Data.Folder is not string dataFolder)
        {
            screen.Note(shelf.Refuse("copy pictures with a command, or to open the folder of this one"));
            return;
        }

        WriteCommand(picture);
        screen.Text(Command);

        if (screen.Button("Copy the command"))
        {
            CopiedText = Command;
        }

        screen.Hint($"Paste it into the Command Prompt in the folder of the engine. Without a chosen game, write the folder of yours in the place of {AnyGame}.");
        screen.SameLine();

        if (screen.Button("Open its folder"))
        {
            window.ShowFolder(Path.Combine(dataFolder, LibraryPictures.Folder, picture.Name));
        }

        screen.Hint("The folder with the picture, its card and its recipe.");
    }

    /// <summary>Writes the texts once, because they show in every step.</summary>
    private void Describe(LibraryPicture picture)
    {
        if ((picture, chosen.Contents, chosen.Part) == described)
        {
            return;
        }

        described = (picture, chosen.Contents, chosen.Part);
        tagsText = $"Tags: {PictureSearch.DescribeTags(picture.Card)}";
        sizeText = DescribeSize(picture.Card);
    }

    /// <summary>The command names the chosen game: from the engine's folder when it is in it, and otherwise with its whole path.</summary>
    private void WriteCommand(LibraryPicture picture)
    {
        GameFolder? game = copying.Game;

        if ((picture, game) == written)
        {
            return;
        }

        written = (picture, game);
        string path = AnyGame;

        if (game is not null)
        {
            path = CopyTarget.Describe(CopyTarget.FindRoot(game), engineFolder);
            path = path.Contains(' ') ? $"\"{path}\"" : path;
        }

        Command = $"dotnet run --project tools/Shvlchck.Cli -- pictures {picture.Name} {path}{(picture.IsReserved ? " --reserved" : "")}";
    }

    private string DescribeSize(PictureCard card)
    {
        string size = $"{PictureWords.Describe(card.Size)} pixels";

        if (card.Shows is not null)
        {
            return $"Each frame has {size}, with room for every movement.";
        }

        // Only the files with pieces know how large a tile is.
        if (chosen.Contents?.Pieces is not { PixelsPerTile: int pixelsPerTile } file)
        {
            return $"{size}. A game decides how large that is.";
        }

        if (file.Pieces.Count > 1 && chosen.Part is null)
        {
            return $"All pieces are in one file. The largest one has {size}, and a tile of a map has {pixelsPerTile}.";
        }

        PicturePiece piece = chosen.Part is string role ? file.Pieces[role] : file.Pieces.Values.First();
        float tiles = piece.Width / (float)pixelsPerTile;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{piece.Width} x {piece.Height} pixels. A tile of a map has {pixelsPerTile}, so it is {tiles:0.#} {(tiles == 1f ? "tile" : "tiles")} wide.");
    }
}
