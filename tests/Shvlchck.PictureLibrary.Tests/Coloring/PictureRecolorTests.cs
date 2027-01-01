// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Coloring;

namespace Shvlchck.PictureLibrary.Tests.Coloring;

public sealed class PictureRecolorTests
{
    /// <summary>One picture of each kind of recipe that has colors. Most are small ones, so that nobody waits long.</summary>
    public static TheoryData<string> OneOfEachKind { get; } =
    [
        .. RealLibrary.Shelf.Pictures
            .Where(picture => RecipeColors.FindReasonAgainst(picture) is null)
            .GroupBy(picture => picture.Card.Recipe)
            .Select(kind => kind.MinBy(FindWork)!.Name),
    ];

    [Fact]
    public void EachKindOfRecipeIsTried()
    {
        Assert.Equal(Enum.GetValues<PictureRecipe>().Length - 1, OneOfEachKind.Count);
    }

    [Theory]
    [MemberData(nameof(OneOfEachKind))]
    public void TheFirstColorsGiveThePictureOfTheLibraryAndOthersAnotherOne(string name)
    {
        using GameData data = GameData.OpenFolder(RealLibrary.Folder);
        LibraryPicture picture = RealLibrary.Shelf.FindByName(name)!;
        PictureRecolor recolor = PictureRecolor.Read(data, picture);
        RecipeColors first = recolor.ReadColors().SortBy([ReadSheet(data, picture)]);
        RecipeColors other = first.With(first.Groups[0].WithColor(new Color(0.9f, 0.1f, 0.8f)));

        IReadOnlyDictionary<string, byte[]> same = recolor.Draw(first, name);
        IReadOnlyDictionary<string, byte[]> changed = recolor.Draw(other, name);

        Assert.Equal(picture.FileNames.Select(path => path.Split('/')[^1]).Order(StringComparer.Ordinal), same.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(ReadSheet(data, picture).ToPng(), Image.FromPng(same[$"{name}.png"], name).ToPng());
        Assert.NotEqual(same[$"{name}.png"], changed[$"{name}.png"]);
        Assert.All(same.Keys.Where(file => file.EndsWith(".json", StringComparison.Ordinal)), file => Assert.Equal(same[file], changed[file]));
    }

    [Fact]
    public void TheNewPictureCanBeReadLikeTheLibrary()
    {
        using GameData data = GameData.OpenFolder(RealLibrary.Folder);
        LibraryPicture picture = RealLibrary.Shelf.FindByName("red-house")!;
        PictureRecolor recolor = PictureRecolor.Read(data, picture);

        using GameData drawn = recolor.DrawData(recolor.ReadColors());

        Assert.Equal(picture.FileNames, drawn.FileNames);
        Assert.NotEmpty(new PictureFiles(drawn).ReadPieces(picture).Pieces);
    }

    private static Image ReadSheet(GameData data, LibraryPicture picture)
    {
        return Image.Load(data, LibraryPictures.GetPath(picture.Name, $"{picture.Name}.png"));
    }

    private static long FindWork(LibraryPicture picture)
    {
        return new FileInfo(Path.Combine(RealLibrary.Folder, LibraryPictures.GetPath(picture.Name, $"{picture.Name}.png"))).Length;
    }
}
