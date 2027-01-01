// 261231_code
// 261231_documentation
using Shvlchck.Games.Spaces.Art;
using Shvlchck.Graphics;

namespace Shvlchck.Spaces.Tests;

/// <summary>The few pictures of the spaces come from a text file.</summary>
public sealed class PlainPicturesTests
{
    private const string Command = "dotnet run --project games/Spaces/art -- games/Spaces";

    [Fact]
    public void ThePicturesMatchTheTextFile()
    {
        IReadOnlyDictionary<string, Image> pictures = PlainPictures.Draw(Path.GetDirectoryName(SpaceGames.Source)!);

        Assert.All(pictures, picture =>
        {
            string path = Path.Combine(SpaceGames.Source, "data", picture.Key);
            Assert.True(File.Exists(path), $"{picture.Key} is missing. Run:\n{Command}");
            Assert.True(picture.Value.ToPng().AsSpan().SequenceEqual(File.ReadAllBytes(path)), $"{picture.Key} is old. Run:\n{Command}");
        });
    }
}
