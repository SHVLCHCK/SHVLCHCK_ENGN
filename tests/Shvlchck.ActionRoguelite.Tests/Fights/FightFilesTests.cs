// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>A mistake in the files of the fight must be found when the game starts, with a message that says what to do.</summary>
public sealed class FightFilesTests : IDisposable
{
    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("shvlchck-tests-");

    public FightFilesTests()
    {
        using GameData data = TestRoom.OpenGame();

        foreach (string name in data.FileNames)
        {
            string path = Path.Combine(folder.FullName, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data.ReadBytes(name));
        }
    }

    public void Dispose()
    {
        folder.Delete(recursive: true);
    }

    [Fact]
    public void TheFilesOfTheGameFitTogether()
    {
        Load();
    }

    [Theory]
    [InlineData("fight/moves.json", "\"roll\": [", "\"tumble\": [", "roll")]
    [InlineData("fight/moves.json", "\"name\": \"open-hole\"", "\"name\": \"open\"", "open-hole")]
    [InlineData("fight/enemies.json", "\"gameBegins\": [\"climb-out\", \"in-hole\"]", "\"gameBegins\": [\"in-hole\"]", "climb-out")]
    [InlineData("fight/fight.json", "\"begins\": \"in-hole\"", "\"begins\": \"in-a-hole\"", "in-a-hole")]
    [InlineData("fight/waves.json", "\"enemy\": \"rat\"", "\"enemy\": \"cat\"", "cat")]
    [InlineData("heroine.json", "shovel-swing", "spade-swing", "spade-swing")]
    public void AMistakeIsNamed(string fileName, string old, string changed, string named)
    {
        string path = Path.Combine(folder.FullName, fileName);
        string text = File.ReadAllText(path);
        Assert.Contains(old, text);
        File.WriteAllText(path, text.Replace(old, changed, StringComparison.Ordinal));

        ShvlchckException exception = Assert.Throws<ShvlchckException>(Load);

        Assert.Contains($"'{named}'", exception.Message);
    }

    private void Load()
    {
        using GameData data = GameData.OpenFolder(folder.FullName);
        FightFiles.Load(data, TestRoom.Load(data));
    }
}
