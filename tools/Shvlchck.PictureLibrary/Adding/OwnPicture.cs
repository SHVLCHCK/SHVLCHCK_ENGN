// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;
using System.Text.Json;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.PictureLibrary.Adding;

/// <summary>What somebody says about a picture of their own.</summary>
internal sealed record OwnPictureCard
{
    public required string Title { get; init; }

    /// <summary>What can be seen. Without anything, the card says the name.</summary>
    public string About { get; init; } = "";

    public required PictureKind Kind { get; init; }

    public required PictureStyle Style { get; init; }

    public required PictureView View { get; init; }

    /// <summary>The places into which it fits, with the best one first. It needs at least one.</summary>
    public required IReadOnlyList<PictureTheme> Themes { get; init; }
}

/// <summary>Makes a finished picture from outside a picture of the library, without a recipe. It is marked as new.</summary>
internal static class OwnPicture
{
    /// <summary>What the card says where other cards name the game that drew their picture.</summary>
    public const string Source = "IMGEDTR";

    private const string UsualTitle = "My picture";

    /// <summary>Pixel art is no larger than this and has no more colors.</summary>
    private const int LargestPixelArt = 256;

    private const int MostPixelArtColors = 64;

    /// <summary>Words in a file name that say what the picture shows.</summary>
    private static readonly (PictureKind Kind, string[] Words)[] KindWords =
    [
        (PictureKind.House, ["house", "hut", "barn", "cottage", "tower", "shop", "door"]),
        (PictureKind.Plant, ["tree", "flower", "bush", "plant", "mushroom", "grass"]),
        (PictureKind.Animal, ["dog", "cat", "bird", "fish", "horse", "sheep", "cow", "animal"]),
        (PictureKind.Person, ["man", "woman", "boy", "girl", "person", "hero", "knight"]),
        (PictureKind.Fence, ["fence", "hedge"]),
        (PictureKind.Ground, ["ground", "floor", "wall", "road", "path"]),
        (PictureKind.FarAway, ["sky", "mountains", "background", "clouds"]),
    ];

    /// <summary>Fills in what the file and its picture tell, so that little is left to say.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="shelf">All pictures that there are, so that the name is not taken.</param>
    /// <param name="libraryFolder">The data folder with the library.</param>
    public static OwnPictureCard Guess(IncomingPicture picture, LibraryPictures shelf, string libraryFolder)
    {
        PictureStyle style = IsPixelArt(picture.Image) ? PictureStyle.PixelArt : PictureStyle.Cartoon;
        string[] words = ReadWords(picture.FileName);
        PictureKind kind = KindWords.FirstOrDefault(entry => words.Any(word => entry.Words.Contains(word.ToLowerInvariant()))) is { Words: not null } found
            ? found.Kind
            : PictureKind.Thing;

        return new OwnPictureCard
        {
            Title = FindFreeTitle(words, style, shelf, libraryFolder),
            Kind = kind,
            Style = style,
            View = PictureView.FromAbove,
            Themes = [PictureTheme.Village],
        };
    }

    /// <summary>Finds the name of the folder. Only the names of cartoons begin with 'cartoon-'.</summary>
    public static string FindName(string title, PictureStyle style)
    {
        const string CartoonStart = "cartoon-";
        string name = NewPicture.WriteName(title);

        if (name.Length == 0)
        {
            return name;
        }

        bool hasStart = name.StartsWith(CartoonStart, StringComparison.Ordinal);

        if (style == PictureStyle.Cartoon)
        {
            return hasStart ? name : CartoonStart + name;
        }

        return hasStart ? name[CartoonStart.Length..] : name;
    }

    /// <summary>Says what is wrong with a card.</summary>
    /// <returns>What to do, or null when nothing is wrong.</returns>
    public static string? FindMistake(OwnPictureCard card, LibraryPictures shelf, string libraryFolder)
    {
        string? mistake = NewPicture.FindTitleMistake(card.Title, FindName(card.Title.Trim(), card.Style), shelf, libraryFolder);

        if (mistake is not null)
        {
            return mistake;
        }

        return card.Themes.Count == 0 ? "Choose at least one place into which it fits." : null;
    }

    /// <summary>Writes the folder of the picture with its card and the file as it is. After an error, nothing of it is there.</summary>
    /// <param name="libraryFolder">The data folder with the library.</param>
    /// <param name="card">What is said about it, in which <see cref="FindMistake"/> finds no mistake.</param>
    /// <param name="picture">The picture.</param>
    /// <returns>The name of its folder.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written.</exception>
    public static string Save(string libraryFolder, OwnPictureCard card, IncomingPicture picture)
    {
        string name = FindName(card.Title.Trim(), card.Style);
        string folder = Path.Combine(libraryFolder, LibraryPictures.Folder, name);
        FileChanges.Make(changes =>
        {
            changes.Write(Path.Combine(folder, $"{name}.png"), picture.Bytes, canReplace: false);

            // The card comes last, because a folder is a picture from then on.
            changes.Write(
                Path.Combine(folder, PictureCard.FileName), Encoding.UTF8.GetBytes(WriteCard(card, picture.Image)), canReplace: false);
        });
        return name;
    }

    private static string WriteCard(OwnPictureCard card, Image image)
    {
        string title = card.Title.Trim();
        string about = NewPicture.FinishSentence(card.About, $"{title}.");
        string themes = string.Join(", ", card.Themes.Select(theme => JsonTextPatch.Quote(WriteWord(theme))));

        return string.Create(
            CultureInfo.InvariantCulture,
            $$"""
            {
              "$schema": "../../../schemas/picture-card.schema.json",
              "formatVersion": 1,
              "name": {{JsonTextPatch.Quote(title)}},
              "about": {{JsonTextPatch.Quote(about)}},
              "kind": "{{WriteWord(card.Kind)}}",
              "themes": [{{themes}}],
              "style": "{{WriteWord(card.Style)}}",
              "view": "{{WriteWord(card.View)}}",
              "size": { "width": {{image.Width}}, "height": {{image.Height}} },
              "game": "{{Source}}",
              "isNew": true
            }

            """).ReplaceLineEndings("\n");
    }

    private static string WriteWord(Enum value)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }

    private static string[] ReadWords(string fileName)
    {
        return Path.GetFileNameWithoutExtension(fileName).Split([' ', '_', '-', '.', '|'], StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Makes a name out of the name of the file, and counts on when there is a picture like that already.</summary>
    private static string FindFreeTitle(string[] words, PictureStyle style, LibraryPictures shelf, string libraryFolder)
    {
        string title = string.Join(' ', words);

        // A title of letters that no folder can have would only give a message.
        title = NewPicture.WriteName(title).Length == 0 ? UsualTitle : char.ToUpperInvariant(title[0]) + title[1..];
        string shortened = title.Length > NewPicture.LongestTitle - 4 ? title[..(NewPicture.LongestTitle - 4)].TrimEnd() : title;
        string free = shortened;

        for (int count = 2; NewPicture.FindTitleMistake(free, FindName(free, style), shelf, libraryFolder) is not null && count < 100; count++)
        {
            free = string.Create(CultureInfo.InvariantCulture, $"{shortened} {count}");
        }

        return free;
    }

    private static bool IsPixelArt(Image image)
    {
        if (image.Width > LargestPixelArt || image.Height > LargestPixelArt)
        {
            return false;
        }

        HashSet<Color> colors = [];

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image.GetPixel(x, y) is { Alpha: > 0f } color && colors.Add(color) && colors.Count > MostPixelArtColors)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
