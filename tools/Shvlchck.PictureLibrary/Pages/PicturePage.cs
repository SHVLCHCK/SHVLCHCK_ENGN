// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;

namespace Shvlchck.PictureLibrary.Pages;

/// <summary>Writes the page of the engine's manual that shows every picture of the library.</summary>
internal static class PicturePage
{
    /// <summary>The page, as a path from the folder of the engine.</summary>
    public const string Path = "docs/man/Pictures.md";

    /// <summary>The folder with the small images, as a path from the folder of the engine.</summary>
    public const string ImageFolder = "docs/man/img/pictures";

    private const int Columns = 4;

    private const string ReservedHeading = "Reserved: our main characters";

    /// <summary>Writes the whole page.</summary>
    public static string Write(LibraryPictures shelf)
    {
        IReadOnlyList<LibraryPicture> usual = shelf.Find(new PictureFilter());
        IReadOnlyList<LibraryPicture> reserved = shelf.Find(new PictureFilter { IsForReserved = true });
        (string Heading, LibraryPicture[] Pictures)[] parts =
        [
            .. usual.GroupBy(picture => picture.Card.Kind).OrderBy(kind => kind.Key).Select(kind => (PictureWords.DescribeAll(kind.Key), Sort(kind))),
            .. reserved.Count > 0 ? [(ReservedHeading, Sort(reserved))] : Array.Empty<(string, LibraryPicture[])>(),
        ];

        StringBuilder text = new();
        text.Append("❰ [Back to the manual](README.md)\n\n# Pictures\n\n");
        text.Append(CultureInfo.InvariantCulture, $"All {shelf.Pictures.Count} pictures of the library. They come from our games, and a game gets a copy of its own.\n\n");
        text.Append(CultureInfo.InvariantCulture, $"The command `pictures` lists {usual.Count} of them, and can look for a kind, a theme, a style or a view. With `--reserved` it lists [the other {reserved.Count}](#{GetId(ReservedHeading)}):\n\n");
        text.Append("```sh\ndotnet run --project tools/Shvlchck.Cli -- pictures\n```\n\n");
        text.Append("To copy one into a game, give its name and the folder of the game. Then the command says how the game shows it, and [the guide](AI-Guide.md#pictures-from-the-library) has examples:\n\n");
        text.Append("```sh\ndotnet run --project tools/Shvlchck.Cli -- pictures red-house games/StarCatch\n```\n\n");
        text.Append("- Each name belongs to a folder in `editors/IMGEDTR/src/data/pictures`, with the picture, its card and mostly the recipe from which it is drawn.\n");
        text.Append("- The images here are not in their real size, which is below each of them in pixels. Something that moves shows one of its pictures.\n");
        text.Append("- Two styles do not fit into one game: choose **pixel art** or **cartoon** first.\n");
        text.Append("- To get one in other colors, open `editors/IMGEDTR`, choose it and press **Change colors**. It becomes a new picture, and this one stays. [Change the colors](../../editors/IMGEDTR/docs/man/Change-Colors.md) says for which pictures this works, and that only the editor from the source can save them.\n");
        text.Append("- A program makes this page from the cards, so please do not write in it. [The guide for developers](../dev/DEVELOPMENT.md#the-library-of-pictures) says how.\n\n");
        text.Append("| Part | Pictures |\n|---|---|\n");

        foreach ((string heading, LibraryPicture[] pictures) in parts)
        {
            text.Append(CultureInfo.InvariantCulture, $"| [{heading}](#{GetId(heading)}) | {pictures.Length} |\n");
        }

        foreach ((string heading, LibraryPicture[] pictures) in parts)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n## {heading}\n\n");

            if (heading == ReservedHeading)
            {
                text.Append("They belong to our stories. Use one only when somebody asks for it. The command lists them with `pictures --reserved`, and copies one only with `--reserved` at the end.\n\n");
            }

            WriteTable(text, pictures);
        }

        return text.Append("\n***\n\n❰ [Back to the manual](README.md)\n").ToString();
    }

    /// <summary>Gives the path of the small image of a picture, from the folder of the engine.</summary>
    public static string GetImagePath(string picture)
    {
        return $"{ImageFolder}/{picture}.png";
    }

    private static LibraryPicture[] Sort(IEnumerable<LibraryPicture> pictures)
    {
        return [.. pictures.OrderBy(picture => picture.Card.Style).ThenBy(picture => picture.Card.View).ThenBy(picture => picture.Name, StringComparer.Ordinal)];
    }

    private static void WriteTable(StringBuilder text, LibraryPicture[] pictures)
    {
        int columns = Math.Min(Columns, pictures.Length);
        text.Append(string.Concat(Enumerable.Repeat("| ", columns))).Append("|\n");
        text.Append(string.Concat(Enumerable.Repeat("|---", columns))).Append("|\n");

        foreach (LibraryPicture[] row in pictures.Chunk(columns))
        {
            WriteRow(text, row, columns, picture => $"![{picture.Card.Name}](img/pictures/{picture.Name}.png)");
            WriteRow(text, row, columns, Describe);
        }
    }

    private static void WriteRow(StringBuilder text, LibraryPicture[] row, int columns, Func<LibraryPicture, string> write)
    {
        IEnumerable<string> cells = row.Select(write).Concat(Enumerable.Repeat(string.Empty, columns - row.Length));
        text.Append("| ").AppendJoin(" | ", cells).Append(" |\n");
    }

    private static string Describe(LibraryPicture picture)
    {
        PictureCard card = picture.Card;
        return $"**{picture.Name}**: {card.About} *{PictureWords.Describe(card.Style)}, {PictureWords.Describe(card.View)}, {PictureWords.Describe(card.Size)}*";
    }

    private static string GetId(string heading)
    {
        return heading.Replace(":", string.Empty).Replace(' ', '-').ToLowerInvariant();
    }
}
