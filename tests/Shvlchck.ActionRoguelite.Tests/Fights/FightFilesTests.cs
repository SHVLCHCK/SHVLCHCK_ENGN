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
    [InlineData("fight/upgrades.json", "\"tools\": [ \"shovel\", \"pickaxe\" ]", "\"tools\": [ \"spoon\" ]", "spoon")]
    [InlineData("fight/upgrades.json", "\"jars\": [ \"honey\" ]", "\"jars\": [ \"jam\" ]", "jam")]
    [InlineData("fight/upgrades.json", "\"number\": \"roll\", \"times\": 1.2", "\"number\": \"tumble\", \"times\": 1.2", "tumble")]
    [InlineData("fight/upgrades.json", "\"number\": \"roll\", \"times\": 1.2", "\"number\": \"roll\", \"times\": 1", "roll")]
    [InlineData("fight/upgrades.json", "\"tea\": { \"start\": 0, \"least\": 0, \"most\": 2", "\"tea\": { \"start\": 0, \"least\": 0, \"most\": 0", "most")]
    [InlineData("hall.json", "\"begins\": \"bell-dazed\"", "\"begins\": \"bell-dizzy\"", "bell-dizzy")]
    [InlineData("fight/enemies.json", "\"landlord\": {", "\"lord\": {", "landlord")]
    [InlineData("fight/moves.json", "\"isHidden\": true, ", "", "under-ground")]
    [InlineData("rooms/landlords-hall.json", "\"empty\", \"mark\": \"bell\"", "\"empty\"", "bell")]
    [InlineData("rooms/landlords-hall.json", "\"empty\", \"mark\": \"landlord\"", "\"empty\"", "landlord")]
    public void AMistakeIsNamed(string fileName, string old, string changed, string named)
    {
        folder.Change(fileName, old, changed);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(Load);

        Assert.Contains($"'{named}'", exception.Message);
    }

    [Fact]
    public void AHallWithSomethingInTheWayOfItsWallsIsNamed()
    {
        folder.Change("rooms/landlords-hall.json", "\"#.....................#\"", "\"#..P..................#\"");

        ShvlchckException exception = Assert.Throws<ShvlchckException>(Load);

        Assert.Contains("because a wall comes there", exception.Message);
    }

    private void Load()
    {
        using GameData data = folder.Open();
        TestRoom.LoadTunnels(data);
    }
}
