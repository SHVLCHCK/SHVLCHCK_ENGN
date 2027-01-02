// 270101_code
// 270101_documentation
using System.Globalization;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>Saves a picture with new colors as a picture of its own. The one that it began as never changes.</summary>
/// <param name="library">The data with the library, which must be in a folder.</param>
/// <param name="first">The picture that it began as.</param>
internal sealed class NewPicture(GameData library, LibraryPicture first)
{
    /// <summary>A longer name does not fit onto a card.</summary>
    public const int LongestTitle = 40;

    private const string CartoonStart = "cartoon-";
    private const string SideStart = "side-";
    private const string SideEnd = "-from-the-side";

    /// <summary>Finds the name of the folder for a title, such as <c>blue-house</c> for 'Blue house'.</summary>
    /// <param name="title">The name that people read.</param>
    /// <returns>The name. It is empty when nothing of the title can be in the name of a folder.</returns>
    public string FindName(string title)
    {
        string name = WriteName(title);

        if (name.Length == 0)
        {
            return name;
        }

        if (first.Card.Style == PictureStyle.Cartoon)
        {
            return StartWith(CartoonStart, name);
        }

        if (!first.Name.StartsWith(SideStart, StringComparison.Ordinal))
        {
            // Only cartoons begin like that.
            return name.StartsWith(CartoonStart, StringComparison.Ordinal) ? name[CartoonStart.Length..] : name;
        }

        bool hasEnd = name.EndsWith(SideEnd, StringComparison.Ordinal) && name.Length > SideEnd.Length;
        return StartWith(SideStart, hasEnd ? name[..^SideEnd.Length] : name);
    }

    /// <summary>Says what is wrong with a title.</summary>
    /// <param name="title">The name that people read.</param>
    /// <param name="shelf">All pictures that there are.</param>
    /// <returns>What to do, or null when nothing is wrong.</returns>
    public string? FindMistake(string title, LibraryPictures shelf)
    {
        string folder = library.Folder ?? throw new InvalidOperationException("The library is packed into a program, so nothing can be added to it.");
        return FindTitleMistake(title, FindName(title.Trim()), shelf, folder);
    }

    /// <summary>Says what is wrong with the title of a picture that is not in the library yet.</summary>
    /// <param name="title">The name that people read.</param>
    /// <param name="name">The name that its folder would have.</param>
    /// <param name="shelf">All pictures that there are.</param>
    /// <param name="libraryFolder">The data folder with the library.</param>
    /// <returns>What to do, or null when nothing is wrong.</returns>
    public static string? FindTitleMistake(string title, string name, LibraryPictures shelf, string libraryFolder)
    {
        string trimmed = title.Trim();

        if (trimmed.Length == 0)
        {
            return "Write a name for the new picture first.";
        }

        if (trimmed.Length > LongestTitle)
        {
            return $"This name has {trimmed.Length} letters. Make it {LongestTitle} or shorter.";
        }

        if (name.Length == 0 || trimmed.Contains('|') || DataNames.FindMistake(name) is not null)
        {
            return "This name cannot be a folder. Use the letters a to z, digits and spaces, such as Blue house.";
        }

        LibraryPicture? taken = shelf.Pictures.FirstOrDefault(
            picture => picture.Name == name || string.Equals(picture.Card.Name, trimmed, StringComparison.OrdinalIgnoreCase));

        if (taken is not null)
        {
            return $"There is a picture called {taken.Card.Name} already. Choose another name.";
        }

        return Path.Exists(Path.Combine(libraryFolder, LibraryPictures.Folder, name)) ? $"The library has a folder {name} already. Choose another name." : null;
    }

    /// <summary>Draws the picture and adds it to the library: a folder with its card, its recipe and its files. After an error, nothing of it is there.</summary>
    /// <param name="recolor">Draws it.</param>
    /// <param name="colors">Its colors.</param>
    /// <param name="title">The name that people read, in which <see cref="FindMistake"/> finds no mistake.</param>
    /// <param name="about">What can be seen, in whole sentences.</param>
    /// <returns>The name of its folder.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file cannot be written, or a file of the recipe has a mistake.</exception>
    public string Save(PictureRecolor recolor, RecipeColors colors, string title, string about)
    {
        string name = FindName(title);
        string folder = GetFolder(name);
        IReadOnlyDictionary<string, byte[]> drawn = recolor.Draw(colors, name);
        FileChanges.Make(changes =>
        {
            foreach ((string fileName, byte[] contents) in recolor.WriteRecipe(colors))
            {
                changes.Write(GetPath(folder, $"{LibraryPictures.RecipeFolder}/{fileName}"), contents, canReplace: false);
            }

            foreach ((string fileName, byte[] contents) in drawn)
            {
                changes.Write(GetPath(folder, fileName), contents, canReplace: false);
            }

            // The card comes last, because a folder is a picture from then on.
            changes.Write(GetPath(folder, PictureCard.FileName), Encoding.UTF8.GetBytes(WriteCard(title.Trim(), about)), canReplace: false);
        });
        return name;
    }

    /// <summary>Makes whole sentences of what somebody wrote, as a card needs them.</summary>
    /// <param name="about">What somebody wrote.</param>
    /// <param name="otherwise">What is taken when nothing was written.</param>
    public static string FinishSentence(string about, string otherwise)
    {
        string text = string.Join(' ', about.Replace('|', ' ').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        if (text.Length == 0)
        {
            return otherwise;
        }

        return text.EndsWith('.') ? text : $"{text.TrimEnd('!', '?', ',', ';', ':')}.";
    }

    /// <summary>Everything else on the card stays, so a main character in other colors is still one. A picture that was just made is new.</summary>
    private string WriteCard(string title, string about)
    {
        string card = Encoding.UTF8.GetString(library.ReadBytes(LibraryPictures.GetPath(first.Name, PictureCard.FileName)));
        card = JsonTextPatch.Set(card, ["name"], JsonTextPatch.Quote(title));
        card = JsonTextPatch.Set(card, ["about"], JsonTextPatch.Quote(FinishSentence(about, first.Card.About)));
        card = JsonTextPatch.Set(card, ["recoloredFrom"], JsonTextPatch.Quote(first.Name));

        // Words about drawing the first one again do not count for this one.
        card = JsonTextPatch.Remove(card, "redo");
        return JsonTextPatch.Set(card, ["isNew"], "true");
    }

    private string GetFolder(string name)
    {
        string folder = library.Folder ?? throw new InvalidOperationException("The library is packed into a program, so nothing can be added to it.");
        return Path.Combine(folder, LibraryPictures.Folder, name);
    }

    private static string GetPath(string folder, string fileName)
    {
        return Path.Combine(folder, fileName.Replace('/', Path.DirectorySeparatorChar));
    }

    private static string StartWith(string start, string name)
    {
        return name.StartsWith(start, StringComparison.Ordinal) ? name : start + name;
    }

    /// <summary>Takes the accents away, and puts a hyphen wherever something else than a letter or a digit is.</summary>
    public static string WriteName(string title)
    {
        StringBuilder name = new();

        foreach (char letter in title.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (char.IsAsciiLetterOrDigit(letter))
            {
                name.Append(letter);
            }
            else if (CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark && letter != '\'' && name.Length > 0 && name[^1] != '-')
            {
                name.Append('-');
            }
        }

        return name.ToString().TrimEnd('-');
    }
}
