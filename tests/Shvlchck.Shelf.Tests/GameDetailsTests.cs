// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Editors.Shelf;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Shelf.Tests;

public sealed class GameDetailsTests : IDisposable
{
    private readonly TemporaryFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("My Great Game!", "MyGreatGame")]
    [InlineData("star catch", "StarCatch")]
    [InlineData("Rob's Run", "RobsRun")]
    [InlineData("Käse-Straße 2", "KaseStrasse2")]
    [InlineData("2048", "My2048")]
    [InlineData("  ", "")]
    [InlineData("星", "")]
    public void TheNameIsMadeFromTheTitle(string title, string name)
    {
        Assert.Equal(name, GameFileName.FromTitle(title));
    }

    [Theory]
    [InlineData("Robin's Games", true)]
    [InlineData("Zoë", true)]
    [InlineData("Robin Inc.", false)]
    [InlineData("", false)]
    public void AnAuthorIsWhatGameJsonTakes(string author, bool isFine)
    {
        Assert.Equal(isFine, GameDetails.IsAuthor(author));
    }

    [Theory]
    [InlineData("1.0.0.0", true)]
    [InlineData("0.1.0", true)]
    [InlineData("1.0", false)]
    [InlineData("1.0.0.65535", false)]
    [InlineData("1.0.0-beta", false)]
    public void AVersionIsWhatGameJsonAndAnExportTake(string version, bool isFine)
    {
        Assert.Equal(isFine, GameDetails.IsVersion(version));
    }

    [Fact]
    public void TheWrittenFilesAreStillRead()
    {
        PretendGame.Make(folder.FullPath);

        string missing = new GameDetails("Say \"2\" \\ more", "", "Zoë", "1.2.3.4").WriteInto(folder.FullPath);

        using GameData data = GameData.OpenFolder(folder.PathTo("src", "data"));
        GameFile game = data.ReadGameFile();
        Assert.Equal(("Say \"2\" \\ more", "Zoë", "1.2.3.4"), (game.Title, game.Publisher, game.Version));
        Assert.Equal("", missing);
    }

    [Fact]
    public void ATitleWithLettersThatTheGameLacksStaysOffTheTitleScreen()
    {
        PretendGame.Make(folder.FullPath);
        string menus = File.ReadAllText(folder.PathTo("src", "data", "menus.json"));

        string missing = new GameDetails("星を取る", "", "Zoe", "1.0.0").WriteInto(folder.FullPath);

        Assert.Contains("cannot show", missing);
        Assert.Equal(menus, File.ReadAllText(folder.PathTo("src", "data", "menus.json")));
        Assert.Contains("星を取る", File.ReadAllText(folder.PathTo("src", "data", "game.json")));
    }

    [Theory]
    [InlineData("""{ "a": "x", "b": { "a": "y" } }""", """{ "a": "new", "b": { "a": "y" } }""", "a")]
    [InlineData("""{ "a": "x", "b": { "a": "y" } }""", """{ "a": "x", "b": { "a": "new" } }""", "b", "a")]
    [InlineData("""{ "b": { "a": "y" } }""", """{ "b": { "a": "y" } }""", "a")]
    [InlineData("""{ "a": 1, "b": "a" }""", """{ "a": 1, "b": "a" }""", "a")]
    public void OnlyTheTextThatIsAskedForChanges(string json, string expected, params string[] path)
    {
        Assert.Equal(expected, GameDetails.SetText(json, "new", path));
    }
}
