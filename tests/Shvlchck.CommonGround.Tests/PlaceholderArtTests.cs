// 261231_code
// 261231_documentation
// Only in Common Ground.
using Shvlchck.Games.CommonGround.Art;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CommonGround.Tests;

/// <summary>The plain pictures of the cellar come from a text file.</summary>
public sealed class PlaceholderArtTests
{
    private const string Command = "dotnet run --project games/CommonGround/art -- games/CommonGround";

    [Fact]
    public void ThePicturesMatchTheTextFile()
    {
        IReadOnlyDictionary<string, Image> pictures = PlaceholderArt.Draw(Path.GetDirectoryName(GameFolder.Source)!);
        string folder = Path.Combine(GameFolder.Source, "data", PlaceholderArt.Folder);

        Assert.Equal(Directory.GetFiles(folder, "*.png").Select(Path.GetFileName).Order(), pictures.Keys.Order());
        Assert.All(pictures, picture =>
        {
            byte[] saved = File.ReadAllBytes(Path.Combine(folder, picture.Key));
            Assert.True(picture.Value.ToPng().AsSpan().SequenceEqual(saved), $"{picture.Key} is old. Run:\n{Command}");
        });
    }

    [Fact]
    public void TheSavedSchemaIsCurrent()
    {
        SavedSchema.AssertAreCurrent((PlaceholdersFile.Format.CreateSchema(), "games/CommonGround/art/schemas/placeholders.schema.json"));
    }
}
