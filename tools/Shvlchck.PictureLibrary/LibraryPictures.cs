// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.PictureLibrary;

/// <summary>One picture of the library.</summary>
/// <param name="Name">The name of its folder, such as <c>apple-tree</c>.</param>
/// <param name="Card">What is known about it.</param>
/// <param name="FileNames">What a game gets of it, as paths from the data folder: the picture, and the files that say what is where in it.</param>
public sealed record LibraryPicture(string Name, PictureCard Card, IReadOnlyList<string> FileNames)
{
    /// <summary>Gets whether it is one of our main characters.</summary>
    public bool IsReserved => Card.IsReserved == true;
}

/// <summary>Which pictures somebody looks for. What is null does not matter.</summary>
public sealed record PictureFilter
{
    /// <summary>Gets the kind.</summary>
    public PictureKind? Kind { get; init; }

    /// <summary>Gets the place where it has to fit.</summary>
    public PictureTheme? Theme { get; init; }

    /// <summary>Gets the style.</summary>
    public PictureStyle? Style { get; init; }

    /// <summary>Gets the view.</summary>
    public PictureView? View { get; init; }

    /// <summary>Gets whether only our main characters are looked for. Otherwise they are left out.</summary>
    public bool IsForReserved { get; init; }

    /// <summary>Gets whether only pictures are looked for that somebody still has to look at.</summary>
    public bool IsForNew { get; init; }

    /// <summary>Says whether a picture is one of those.</summary>
    public bool Fits(LibraryPicture picture)
    {
        PictureCard card = picture.Card;
        return picture.IsReserved == IsForReserved
            && (!IsForNew || card.IsNew == true)
            && (Kind is null || card.Kind == Kind)
            && (Theme is not PictureTheme theme || card.Themes.Contains(theme))
            && (Style is null || card.Style == Style)
            && (View is null || card.View == View);
    }
}

/// <summary>All pictures of the library.</summary>
public sealed class LibraryPictures
{
    /// <summary>The code of the error for a mistake in the library.</summary>
    public const string ErrorCode = "PICTURES1";

    /// <summary>Where the library is, as a path from the folder of the engine.</summary>
    public const string DataFolder = "editors/IMGEDTR/src/data";

    /// <summary>The folder in the data that has a folder for each picture.</summary>
    public const string Folder = "pictures";

    /// <summary>The folder of a picture with what it is drawn from. A game does not get it.</summary>
    public const string RecipeFolder = "recipe";

    private const int MostSimilarNames = 5;

    private readonly IReadOnlyList<string> foldersWithoutCard;

    private LibraryPictures(IReadOnlyList<LibraryPicture> pictures, IReadOnlyList<string> foldersWithoutCard)
    {
        Pictures = pictures;
        this.foldersWithoutCard = foldersWithoutCard;
    }

    /// <summary>Gets all pictures in the order of their names, also the reserved ones.</summary>
    public IReadOnlyList<LibraryPicture> Pictures { get; }

    /// <summary>Reads all cards.</summary>
    /// <param name="data">The data folder with the library.</param>
    /// <exception cref="ShvlchckException">Thrown when a card has a mistake.</exception>
    public static LibraryPictures Load(GameData data)
    {
        ILookup<string, string> filesByPicture = data.FileNames
            .Where(name => name.StartsWith(Folder + '/', StringComparison.Ordinal) && name.Count(letter => letter == '/') > 1)
            .ToLookup(name => name.Split('/')[1]);
        IGrouping<string, string>[] complete = [.. filesByPicture.Where(files => files.Contains(GetPath(files.Key, PictureCard.FileName)))];

        return new LibraryPictures(
            [.. complete.OrderBy(files => files.Key, StringComparer.Ordinal).Select(files => ReadPicture(data, files.Key, files))],
            [.. filesByPicture.Except(complete).Select(files => files.Key).Order(StringComparer.Ordinal)]);
    }

    /// <summary>Gives the path of a file that belongs to a picture, from the data folder.</summary>
    /// <param name="picture">The name of the picture.</param>
    /// <param name="fileName">The name of the file.</param>
    public static string GetPath(string picture, string fileName)
    {
        return $"{Folder}/{picture}/{fileName}";
    }

    /// <summary>Finds the pictures that somebody looks for.</summary>
    public IReadOnlyList<LibraryPicture> Find(PictureFilter filter)
    {
        return [.. Pictures.Where(filter.Fits)];
    }

    /// <summary>Finds a picture by the name of its folder, or by the name that people read. Gives null when there is none.</summary>
    public LibraryPicture? FindByName(string name)
    {
        return Pictures.FirstOrDefault(picture => string.Equals(picture.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? Pictures.FirstOrDefault(picture => string.Equals(picture.Card.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Finds the names that somebody could have meant with one that does not exist. Our main characters are left out.</summary>
    /// <returns>A few names, with the closest one first.</returns>
    public IReadOnlyList<string> FindSimilarNames(string name)
    {
        string[] words = name.ToLowerInvariant().Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries);
        string[] names = [.. Pictures.Where(picture => !picture.IsReserved).Select(picture => picture.Name)];
        IEnumerable<string> withSameWords = names
            .Select(candidate => (Name: candidate, Shared: candidate.Split('-').Count(words.Contains)))
            .Where(candidate => candidate.Shared > 0)
            .OrderByDescending(candidate => candidate.Shared)
            .Select(candidate => candidate.Name);
        string? close = CloseName.Find(name, names);
        return [.. (close is null ? withSameWords : withSameWords.Prepend(close)).Distinct().Take(MostSimilarNames)];
    }

    /// <summary>Says what is wrong with the library and how to correct it. Each mistake is a sentence of its own.</summary>
    public IReadOnlyList<string> DescribeProblems()
    {
        return
        [
            .. foldersWithoutCard.Select(name => $"{Folder}/{name} has no {PictureCard.FileName}. Write one, or remove the folder."),
            .. Pictures
                .GroupBy(picture => picture.Card.Name, StringComparer.OrdinalIgnoreCase)
                .Where(same => same.Count() > 1)
                .Select(same => $"{string.Join(" and ", same.Select(picture => picture.Name))} are both called '{same.Key}'. Give each a name of its own."),
            .. Pictures.SelectMany(picture => DescribeProblems(picture).Concat(DescribeOrigin(picture)).Select(problem => $"{GetPath(picture.Name, PictureCard.FileName)}: {problem}")),
        ];
    }

    private static LibraryPicture ReadPicture(GameData data, string name, IEnumerable<string> files)
    {
        string recipeStart = GetPath(name, RecipeFolder) + '/';
        string cardPath = GetPath(name, PictureCard.FileName);
        return new LibraryPicture(
            name,
            data.Read(cardPath, PictureCard.Format),
            [.. files.Where(file => file != cardPath && !file.StartsWith(recipeStart, StringComparison.Ordinal))]);
    }

    /// <summary>A main character stays one in other colors. The first picture can be gone later, so a name that is not there is no mistake.</summary>
    private IEnumerable<string> DescribeOrigin(LibraryPicture picture)
    {
        LibraryPicture? origin = Pictures.FirstOrDefault(other => other.Name == picture.Card.RecoloredFrom);

        if (origin is not null && origin.IsReserved != picture.IsReserved)
        {
            yield return origin.IsReserved
                ? $"It is '{origin.Name}' in other colors, which is reserved. So 'isReserved' must be true here too."
                : $"It is '{origin.Name}' in other colors, which everybody may use. So 'isReserved' must be left out here too.";
        }
    }

    private static IEnumerable<string> DescribeProblems(LibraryPicture picture)
    {
        PictureCard card = picture.Card;

        if (!picture.FileNames.Contains(GetPath(picture.Name, $"{picture.Name}.png")))
        {
            yield return $"There is no picture {picture.Name}.png beside it. Draw it, or remove the folder.";
        }

        if (!card.About.EndsWith('.') || card.About.Contains('|'))
        {
            yield return "'about' must be whole sentences that end with a full stop, without the character |.";
        }

        if (card.Themes.Count == 0 || card.Themes.Distinct().Count() != card.Themes.Count)
        {
            yield return "'themes' needs at least one theme, and each only once.";
        }
    }
}
