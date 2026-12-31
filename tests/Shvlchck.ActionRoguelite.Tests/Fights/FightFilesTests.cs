// 261231_code
// 261231_documentation
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests.Fights;

/// <summary>A mistake in the files of the fight must be found when the game starts, with a message that says what to do.</summary>
public sealed class FightFilesTests : IDisposable
{
    private readonly TestGameFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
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
    [InlineData("fight/waves/level-3-crowd.json", "\"enemy\": \"rat\"", "\"enemy\": \"cat\"", "cat")]
    [InlineData("heroine.json", "shovel-swing", "spade-swing", "spade-swing")]
    public void AMistakeIsNamed(string fileName, string old, string changed, string named)
    {
        folder.Change(fileName, old, changed);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(Load);

        Assert.Contains($"'{named}'", exception.Message);
    }

    private void Load()
    {
        using GameData data = folder.Open();
        TestRoom.LoadTunnels(data);
    }
}
