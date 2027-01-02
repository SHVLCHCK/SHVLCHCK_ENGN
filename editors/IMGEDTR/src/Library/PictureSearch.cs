// 270101_code
// 270101_documentation
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What somebody looks for in the library: words, together with a kind and the other filters.</summary>
internal sealed record PictureSearch
{
    public string Words { get; init; } = "";

    public PictureFilter Filter { get; init; } = new();

    /// <summary>Whether it finds less than all pictures of its tab.</summary>
    public bool IsNarrow => !string.IsNullOrWhiteSpace(Words) || Filter != new PictureFilter { IsForReserved = Filter.IsForReserved };

    /// <summary>
    /// Finds the pictures in the order of their kinds. When there are words, those come first that have them in their name, because "fence" means the
    /// fence more than a post that fits beside it.
    /// </summary>
    public IReadOnlyList<LibraryPicture> Find(LibraryPictures library)
    {
        string[] words = Words.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return
        [
            .. library.Find(Filter)
                .Where(picture => Array.TrueForAll(words, word => DescribeAll(picture).Contains(word, StringComparison.CurrentCultureIgnoreCase)))
                .OrderBy(picture => !Array.TrueForAll(words, word => DescribeName(picture).Contains(word, StringComparison.CurrentCultureIgnoreCase)))
                .ThenBy(picture => picture.Card.Kind)
                .ThenBy(picture => picture.Card.Style)
                .ThenBy(picture => picture.Card.View)
                .ThenBy(picture => picture.Card.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    /// <summary>Gives the tags of a picture as people read them.</summary>
    public static string DescribeTags(PictureCard card)
    {
        return string.Join(", ", [
            PictureWords.DescribeAll(card.Kind).ToLowerInvariant(),
            PictureWords.Describe(card.Style),
            PictureWords.Describe(card.View),
            .. card.Themes.Select(theme => PictureWords.GetCommandWord(theme))]);
    }

    private static string DescribeName(LibraryPicture picture)
    {
        return $"{picture.Card.Name}\n{picture.Name}";
    }

    private static string DescribeAll(LibraryPicture picture)
    {
        return $"{DescribeName(picture)}\n{picture.Card.About}\n{DescribeTags(picture.Card)}\n{PictureWords.GetCommandWord(picture.Card.Kind)}";
    }
}
