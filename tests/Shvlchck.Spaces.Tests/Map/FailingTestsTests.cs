// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;

namespace Shvlchck.Spaces.Tests.Map;

/// <summary>The way from a test that fails to a red place on the map.</summary>
public sealed class FailingTestsTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-spaces-").FullName;

    private string DataFolder => Path.Combine(folder, "games/Spaces/src/data");

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void ASpaceIsRedWhenTheFileNamesIt()
    {
        string path = FailingTests.FindPath(DataFolder);
        Assert.Equal(Path.GetFullPath(Path.Combine(folder, FailingTests.FileName)), path);
        FailingTests.Write(path, new Dictionary<string, string[]> { ["One"] = ["effects"], ["Two"] = ["effects", "sound/music"] });
        IReadOnlySet<string> failing = FailingTests.FindSpaces(DataFolder);

        Assert.Equal(["effects", "sound/music"], failing.Order());

        using HeadlessGame<SpacesGame> game = HeadlessGame.Start(start => new SpacesGame(start, failing: failing));
        SpaceMap map = game.Game.Flow.Map.Map;
        Assert.Equal(
            ["effects", "sound", "sound/music"],
            map.Places.Where(place => place.State == MapState.Failing).Select(place => place.Entry!.Name).Order());
    }

    [Fact]
    public void WithoutAFileThatCanBeReadNothingIsRed()
    {
        Assert.Empty(FailingTests.FindSpaces(null));
        Assert.Empty(FailingTests.FindSpaces(DataFolder));

        string path = FailingTests.FindPath(DataFolder);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ broken");
        Assert.Empty(FailingTests.FindSpaces(DataFolder));
    }

    [Fact]
    public void OnlyTestsThatRanAgainChangeTheFile()
    {
        Dictionary<string, string[]> before = new() { ["Good now"] = ["effects"], ["Did not run"] = ["the-crowd"], ["Is gone"] = ["cards"] };
        Dictionary<string, bool> results = new() { ["Good now"] = false, ["Bad now"] = true, ["Uses no space"] = true };

        Dictionary<string, string[]> after = RedPlaces.Combine(
            before, results, test => test == "Bad now" ? ["sound/music"] : [], test => test != "Is gone");

        Assert.Equal(["Bad now", "Did not run"], after.Keys.Order());
        Assert.Equal(["sound/music"], after["Bad now"]);
    }
}
