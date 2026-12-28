// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.CallASpade.Tests.Files;

public sealed class GameFilesTests
{
    [Fact]
    public void TheRealGameHasTheDeckOfThePlan()
    {
        GameFiles files = TestFiles.Game;
        CardKind[] expectedKinds = [CardKind.HoneyCake, CardKind.Bees, CardKind.Hammer, CardKind.Spectacles, CardKind.Claw];

        Assert.Equal(expectedKinds, files.Guests.Select(guest => (CardKind)guest.Card));

        foreach ((DuelSetup setup, CardKind kind) in files.Setups.Zip(expectedKinds))
        {
            Assert.Equal((42, 16, 4), (setup.Cards.Count, setup.Treasures.Count, setup.HandSize));
            Assert.Equal(3, setup.Cards.Count(card => card.Kind == kind));
            Assert.Equal(3, setup.Cards.Count(card => card.Kind == CardKind.Heap));
            Assert.All(
                setup.Cards.Where(card => card.Kind == CardKind.Digging).GroupBy(card => card),
                copies => Assert.Equal(2, copies.Count()));
            Assert.Equal(18, setup.Cards.Where(card => card.Kind == CardKind.Digging).Distinct().Count());
        }

        Assert.All(files.Setups[0].Treasures, treasure =>
        {
            Assert.InRange(treasure.Depth, 7, 13);
            Assert.InRange(treasure.Worth, 2, 5);
        });
    }

    [Theory]
    [InlineData("deck.json", "\"handSize\": 4", "\"handSize\": 8", null)]
    [InlineData("deck.json", "\"clawLeast\": 1", "\"clawLeast\": 7", "claw")]
    [InlineData("look.json", "[\"#7d5a3b\", \"#694a30\", \"#7d5a3b\", \"#694a30\", \"#c79a63\"]", "[]", "holeWalls")]
    public void AMistakeInAFileIsExplained(string file, string oldText, string newText, string? expectedText)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace(file, oldText, newText);

        if (expectedText is null)
        {
            Assert.Equal(8, GameFiles.Read(folder.Data).Setups[0].HandSize);
            return;
        }

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data));
        Assert.Equal(DataMistake.ErrorCode, exception.Code);
        Assert.Contains(expectedText, exception.Message);
    }

    [Theory]
    [InlineData("\"calmShare\": 0.4", "\"calmShare\": 4", "calmShare")]
    [InlineData("\"flySeconds\": 0.1", "\"flySeconds\": -1", "flySeconds")]
    public void AMovementThatMakesNoSenseIsExplained(string oldText, string newText, string expectedText)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("motion.json", oldText, newText);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => GameFiles.Read(folder.Data));

        Assert.Contains(expectedText, exception.Message);
    }
}
