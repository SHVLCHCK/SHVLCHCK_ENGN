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

    /// <summary>The abilities are only data, and both the player and the computer use them.</summary>
    [Fact]
    public void AbilitiesFromTheFileHappenInAMatch()
    {
        HashSet<string> told = [];
        bool wasAsked = false;

        for (int seed = 1; seed <= 10; seed++)
        {
            GardenDuel duel = new(folder.Data, seed);
            duel.LetComputerChoose();
            RandomNumbers random = new(seed);

            while (!duel.View.IsOver)
            {
                MatchChoice choice = random.Pick(duel.View.ListChoices());

                if (choice is { Kind: MatchChoiceKind.Play, Target: not null })
                {
                    wasAsked = true;
                    Assert.Contains(choice.Target.Value, duel.ListTargets(choice.Card!.Value));
                    Assert.Equal("Choose a target first.", duel.Choose(MatchChoice.Play(choice.Card!.Value)));
                }

                Assert.Null(duel.Choose(choice));
            }

            told.UnionWith(duel.Tell(firstEvent: 0));
        }

        Assert.True(wasAsked);
        Assert.Superset(new HashSet<string> { "Wasp does something", "Ant Queen does something", "Warm Rain does something" }, told);
    }

    [Fact]
    public void ThePlayerCanReadTheCardsInTheHand()
    {
        HashSet<string> texts = [];

        for (int seed = 1; seed <= 10; seed++)
        {
            GardenDuel duel = new(folder.Data, seed);
            texts.UnionWith(duel.View.Cards.GetCards(duel.View.Places.GetHand(0)).ToArray().Select(card => duel.Read(card!.Value)!));
        }

        Assert.Contains("Angry Bee\nSwift, Winged", texts);
        Assert.Contains("Scarecrow\nYour creatures have +0/+1.", texts);
        Assert.Contains("Wasp\nWhen it comes, deal 1 damage to an enemy.", texts);
        Assert.Contains(
            "Ant Queen\nPay 1, exhaust it: Make a Larva.\nWhen your turn begins, if you have 3 or more creatures, draw a card.", texts);
        Assert.Contains("Warm Rain\nHeal you by 2, then draw a card.", texts);
    }

    private static int FindInHand(MatchView view, string group)
    {
        return view.Cards.GetCards(view.Places.GetHand(0)).ToArray().First(card => view.GetCard(card!.Value)!.Value.Printed.Group == group)!.Value;
    }
}
