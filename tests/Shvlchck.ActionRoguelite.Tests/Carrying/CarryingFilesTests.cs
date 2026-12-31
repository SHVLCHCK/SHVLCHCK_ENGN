// 261231_code
// 261231_documentation
using Shvlchck.ActionRoguelite.Tests.Fights;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;

namespace Shvlchck.ActionRoguelite.Tests.Carrying;

/// <summary>Mistakes in finds.json, items.json, inventory.json and bag-look.json are found when the game starts, with a message that names the place.</summary>
public sealed class CarryingFilesTests : IDisposable
{
    private readonly TestGameFolder folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Theory]
    [InlineData("items.json", "\"changes\": [ { \"number\": \"pull\", \"times\": 2 } ]", "\"changes\": [ { \"number\": \"pull\", \"times\": 1 } ]", "'pull' does nothing")]
    [InlineData("items.json", ", \"changes\": [ { \"number\": \"pull\", \"times\": 2 } ]", "", "items.horseshoe: It does nothing")]
    [InlineData("items.json", "\"number\": \"pull\"", "\"number\": \"magnet\"", "There is no number 'magnet'")]
    [InlineData("items.json", "\"tool\": \"trowels\"", "\"tool\": \"shovel\"", "The tool 'shovel'")]
    [InlineData("items.json", "\"jar\": \"honey\"", "\"jar\": \"jam\"", "The jar 'honey'")]
    [InlineData("items.json", "\"horseshoe\": {", "\"horse\": {", "'horseshoe'")]
    [InlineData("items.json", ", \"mostInSquare\": 20", "", "items.brick")]
    [InlineData("items.json", "\"kind\": \"charm\", \"picture\": \"things/item-clover.png\"", "\"kind\": \"leaf\", \"picture\": \"things/item-clover.png\"", "'leaf'")]
    [InlineData("inventory.json", "\"accepts\": [\"boots\"]", "\"accepts\": [\"socks\"]", "accepts the kind 'boots'")]
    [InlineData("inventory.json", "\"startsWearing\": [\"shovel\", \"jar-of-bees\"]", "\"startsWearing\": [\"shovel\"]", "'Jar'")]
    [InlineData("inventory.json", "\"bagSquares\": 12", "\"bagSquares\": 7", "no room in the bag")]
    [InlineData("inventory.json", "\"clover\": 1", "\"shovel\": 1", "'shovel' twice")]
    [InlineData("inventory.json", "\"accepts\": [\"tool\"], \"isNeeded\": true", "\"accepts\": [\"tool\"]", "'tool'")]
    [InlineData("bag-look.json", "\"isNeeded\":", "\"isWanted\":", "'isNeeded'")]
    [InlineData("bag-look.json", "\"notHungry\":", "\"full\":", "'notHungry'")]
    [InlineData("bag-look.json", "\"command\": \"halve\"", "\"command\": \"sort\"", "'buttons'")]
    public void AMistakeIsNamed(string fileName, string old, string changed, string named)
    {
        folder.Change(fileName, old, changed);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() =>
        {
            using GameData data = folder.Open();
            FightFiles.Load(data);
            BagLookFile.Load(data);
        });

        Assert.Contains(named, exception.Message);
        Assert.Contains(fileName, exception.Message);
    }

    /// <summary>A name or a sentence can change without the rules, and every picture is there.</summary>
    [Fact]
    public void EveryThingHasItsPicture()
    {
        using GameData data = TestRoom.OpenGame();
        Assert.All(FightFiles.Load(data).Carrying.Items.Values, item => Assert.NotEmpty(data.ReadBytes(item.Picture)));
    }
}
