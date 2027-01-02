// 270101_code
// 270101_documentation
using Shvlchck.CardMatches;
using Shvlchck.Core;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about matches with cards.</summary>
public sealed class GardenDuelTests : IDisposable
{
    private readonly GuideGameData folder = new("card-match");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AWholeMatchAgainstTheComputer()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            GardenDuel duel = new(folder.Data, seed);
            duel.LetComputerChoose();
            RandomNumbers random = new(seed);

            while (!duel.View.IsOver)
            {
                Assert.Null(duel.Choose(random.Pick(duel.View.ListChoices())));
            }

            Assert.NotNull(duel.View.Winner);
        }
    }

    [Fact]
    public void ThePlayerReadsWhatHappenedButNotWhatTheComputerDrew()
    {
        GardenDuel duel = new(folder.Data, seed: 2);
        duel.LetComputerChoose();
        Assert.Null(duel.Choose(MatchChoice.KeepHand()));
        string[] lines = [.. duel.Tell(firstEvent: 0)];

        // The computer began, so the player has drawn for a turn too.
        Assert.Equal(5, lines.Count(line => line.StartsWith("You drew ", StringComparison.Ordinal) && line != "You drew a card"));
        Assert.Contains("The computer drew a card", lines);
        Assert.DoesNotContain(lines, line => line.StartsWith("The computer drew ", StringComparison.Ordinal) && line != "The computer drew a card");
    }

    [Fact]
    public void ThePlayerHearsWhySomethingIsNotPossible()
    {
        GardenDuel duel = new(folder.Data, seed: 2);
        duel.LetComputerChoose();
        Assert.Null(duel.Choose(MatchChoice.KeepHand()));
        int card = duel.View.Cards.GetCards(duel.View.Places.GetHand(0))[0]!.Value;

        Assert.Equal("You need more shards of its group.", duel.Choose(MatchChoice.Play(FindInHand(duel.View, "garden"))));
        Assert.Null(duel.Choose(MatchChoice.PutShard(card)));
        int another = duel.View.Cards.GetCards(duel.View.Places.GetHand(0))[0]!.Value;
        Assert.Equal("Only one shard in each turn.", duel.Choose(MatchChoice.PutShard(another)));
    }

    private static int FindInHand(MatchView view, string group)
    {
        return view.Cards.GetCards(view.Places.GetHand(0)).ToArray().First(card => view.GetCard(card!.Value)!.Value.Printed.Group == group)!.Value;
    }
}
