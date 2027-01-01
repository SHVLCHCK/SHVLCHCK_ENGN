// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The right side of the library: the chosen picture, large, with everything that is known about it, and how it gets into a game.</summary>
/// <param name="chosen">The picture.</param>
/// <param name="painter">Draws it.</param>
/// <param name="file">The sizes.</param>
/// <param name="dataFolder">The folder with the data of the editor, or null when it is packed into the program.</param>
internal sealed class ChosenPanel(ChosenPicture chosen, PicturePainter painter, EditorFile file, string? dataFolder)
{
    private const string AllPieces = "all together";
    private const float LineHeight = 26f;
    private const float ListPadding = 8f;
    private const int MostLines = 5;

    private (LibraryPicture Picture, PictureContents? Contents, string? Part)? described;
    private PictureContents? listed;
    private string tagsText = "";
    private string sizeText = "";
    private string partsHeading = "";
    private string partsText = "";
    private string[] partNames = [];
    private string[] sideNames = [];
    private int part;
    private int side;

    /// <summary>The command that copies the picture into a game.</summary>
    public string Command { get; private set; } = "";

    /// <summary>The command, in the step in which somebody wants to copy it, and otherwise null.</summary>
    public string? CopiedText { get; private set; }

    /// <summary>Describes the whole side.</summary>
    public void Show(ToolScreen screen, GameWindow window)
    {
        CopiedText = null;
        screen.BeginArea("chosen", AreaSide.Right, file.ChosenWidth, file.LeastAreaWidth);

        if (chosen.Picture is LibraryPicture picture)
        {
            Describe(picture);
            ShowCommand(screen, window, picture);
            screen.BeginArea("about", AreaSide.Rest, options: AreaOptions.NoPadding);
            ShowPicture(screen, picture);
            ShowWords(screen, picture);
            ShowParts(screen);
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

    private void ShowWords(ToolScreen screen, LibraryPicture picture)
    {
        screen.Heading(picture.Card.Name);
        screen.Text(picture.Card.About);
        screen.Note(tagsText);
        screen.Note(sizeText);

        if (chosen.Problem is string problem)
        {
            screen.Heading("It cannot be shown");
            screen.Text(problem);
        }
    }

    private void ShowParts(ToolScreen screen)
    {
        if (chosen.Contents is not PictureContents contents || chosen.Parts.Count < 2)
        {
            return;
        }

        if (!ReferenceEquals(contents, listed))
        {
            ListParts(contents);
        }

        screen.Heading(partsHeading);
        screen.Note(partsText);
        bool isChanged = screen.List("parts", partNames, ref part, (Math.Min(MostLines, partNames.Length) * LineHeight) + ListPadding);

        if (sideNames.Length > 1)
        {
            isChanged |= screen.Choice("Side", sideNames, ref side);
            screen.Hint("Where somebody looks, as the files name it. The sides with a number are between two others.");
        }

        if (isChanged)
        {
            chosen.ShowPart(FindPart());
        }
    }

    private void ShowCommand(ToolScreen screen, GameWindow window, LibraryPicture picture)
    {
        screen.BeginArea("command", AreaSide.Bottom, file.CommandHeight, options: AreaOptions.NoPadding);
        screen.Space(screen.Style.Sizes.Spacing);
        screen.Heading("Use it in a game");
        screen.Text(Command);

        if (screen.Button("Copy the command"))
        {
            CopiedText = Command;
        }

        screen.Hint("Paste it into the Command Prompt in the folder of the engine, and write the folder of your game at its end.");
        screen.SameLine();
        screen.BeginDisabled(dataFolder is null);

        if (screen.Button("Open its folder") && dataFolder is not null)
        {
            window.ShowFolder(Path.Combine(dataFolder, LibraryPictures.Folder, picture.Name));
        }

        screen.EndDisabled();
        screen.Hint("The folder with the picture, its card and its recipe.");
        screen.EndArea();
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
        Command = $"dotnet run --project tools/Shvlchck.Cli -- pictures {picture.Name} games/MyGame{(picture.IsReserved ? " --reserved" : "")}";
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
            return $"All pieces are in one file of {size}. A tile of a map has {pixelsPerTile}.";
        }

        PicturePiece piece = chosen.Part is string role ? file.Pieces[role] : file.Pieces.Values.First();
        float tiles = piece.Width / (float)pixelsPerTile;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{piece.Width} x {piece.Height} pixels. A tile of a map has {pixelsPerTile}, so it is {tiles:0.#} {(tiles == 1f ? "tile" : "tiles")} wide.");
    }

    private void ListParts(PictureContents contents)
    {
        listed = contents;

        if (contents.Pieces is not null)
        {
            partNames = [AllPieces, .. chosen.Parts];
            sideNames = [];
            partsHeading = "Pieces";
            partsText = $"{chosen.Parts.Count} pieces.";
            part = 0;
            side = 0;
            return;
        }

        MovementName[] names = [.. chosen.Parts.Select(MovementName.Read)];
        partNames = [.. names.Select(name => name.Movement).Distinct()];
        sideNames = [.. names.Select(name => name.Side).Distinct().OrderBy(FindOrder)];
        partsHeading = "Movements";
        partsText = sideNames.Length > 1 ? $"{partNames.Length} movements from {sideNames.Length} sides." : $"{partNames.Length} movements.";
        MovementName shown = MovementName.Read(chosen.Part ?? chosen.Parts[0]);
        part = Math.Max(0, Array.IndexOf(partNames, shown.Movement));
        side = Math.Max(0, Array.IndexOf(sideNames, shown.Side));
    }

    /// <summary>The sides in the order of a clock that runs backwards, as in the files.</summary>
    private static int FindOrder(string side)
    {
        string[] order = ["down", "right", "up", "left"];
        string[] words = side.Split('-');
        return (Array.IndexOf(order, words[0]) * order.Length) + (words.Length > 1 ? int.Parse(words[1], CultureInfo.InvariantCulture) : 0);
    }

    /// <summary>Finds the chosen movement. Somebody can have a movement from fewer sides than the others.</summary>
    private string? FindPart()
    {
        if (listed!.Pieces is not null)
        {
            return part == 0 ? null : partNames[part];
        }

        string wanted = new MovementName(partNames[part], sideNames[side]).Write();
        return chosen.Parts.Contains(wanted)
            ? wanted
            : chosen.Parts.First(name => MovementName.Read(name).Movement == partNames[part]);
    }
}
