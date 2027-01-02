// 270101_code
// 270101_documentation
using System.Globalization;
using Shvlchck.Panels;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The movements or the pieces of a large picture, of which somebody chooses one.</summary>
/// <param name="chosen">The picture.</param>
internal sealed class PartsList(ChosenPicture chosen)
{
    private const string AllPieces = "all together";
    private const float LineHeight = 26f;
    private const float ListPadding = 8f;

    private PictureContents? listed;
    private string? shownPart;
    private string heading = "";
    private string text = "";
    private string[] partNames = [];
    private string[] sideNames = [];
    private int part;
    private int side;

    /// <summary>Shows the list. A picture of one piece that does not move has none.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="mostLines">How many lines can be seen at once.</param>
    public void Show(ToolScreen screen, int mostLines)
    {
        if (chosen.Contents is not PictureContents contents || chosen.Parts.Count < 2)
        {
            return;
        }

        if (!ReferenceEquals(contents, listed) || chosen.Part != shownPart)
        {
            ListParts(contents);
        }

        screen.Heading(heading);
        screen.Note(text);
        bool isChanged = screen.List("parts", partNames, ref part, (Math.Min(mostLines, partNames.Length) * LineHeight) + ListPadding);

        if (sideNames.Length > 1)
        {
            isChanged |= screen.Choice("Side", sideNames, ref side);
            screen.Hint("Where somebody looks, as the files name it. The sides with a number are between two others.");
        }

        if (isChanged)
        {
            shownPart = FindPart();
            chosen.ShowPart(shownPart);
        }
    }

    private void ListParts(PictureContents contents)
    {
        listed = contents;
        shownPart = chosen.Part;

        if (contents.Pieces is not null)
        {
            partNames = [AllPieces, .. chosen.Parts];
            sideNames = [];
            heading = "Pieces";
            text = $"{chosen.Parts.Count} pieces.";
            part = chosen.Part is null ? 0 : Math.Max(0, Array.IndexOf(partNames, chosen.Part, 1));
            side = 0;
            return;
        }

        MovementName[] names = [.. chosen.Parts.Select(MovementName.Read)];
        partNames = [.. names.Select(name => name.Movement).Distinct()];
        sideNames = [.. names.Select(name => name.Side).Distinct().OrderBy(FindOrder)];
        heading = "Movements";
        text = sideNames.Length > 1 ? $"{partNames.Length} movements from {sideNames.Length} sides." : $"{partNames.Length} movements.";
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
