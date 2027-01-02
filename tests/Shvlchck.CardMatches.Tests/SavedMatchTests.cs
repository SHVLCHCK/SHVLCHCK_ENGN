// 270102_code
// 270102_documentation
using System.Text.Json;
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

public sealed partial class SavedMatchTests
{
    private static readonly MatchStart Start = new() { Deck = Repeat("hound"), OtherDeck = Repeat("wolf"), Seed = 4, FirstSide = 0 };

    [Fact]
    public void AMatchGoesOnFromAFile()
    {
        CardMatch match = Play();
        string text = JsonSerializer.Serialize(match.Save(), TestJson.Default.SavedMatch);
        CardMatch again = CardMatch.Continue(TestGames.Forest, JsonSerializer.Deserialize(text, TestJson.Default.SavedMatch)!);

        Assert.Contains("\"kind\":\"putShard\"", text, StringComparison.Ordinal);
        Assert.Equal(TestText.DescribeAll(match), TestText.DescribeAll(again));
        Assert.Equal(match.Save().Choices, again.Save().Choices);
    }

    /// <summary>The game can use its lists for the next match, or for the next attack.</summary>
    [Fact]
    public void AMatchKeepsItsDecksAndChoicesWhenTheGameChangesItsLists()
    {
        List<string> deck = [.. Start.Deck];
        List<string> otherDeck = [.. Start.OtherDeck];
        TestMatch game = new();
        List<int> attackers = [game.PutOnTable(0, "bear")];
        List<MatchBlock> blocks = [new MatchBlock(game.PutOnTable(1, "wolf"), attackers[0])];
        CardMatch match = new(TestGames.Forest, Start with { Deck = deck, OtherDeck = otherDeck });
        game.Do(MatchChoice.Attack(attackers));
        game.Do(MatchChoice.Block(blocks));

        deck.Clear();
        otherDeck.Clear();
        attackers.Clear();
        blocks.Clear();

        Assert.Equal(Start.Deck, match.Save().Start.Deck);
        Assert.Equal(Start.OtherDeck, match.Save().Start.OtherDeck);
        Assert.Single(game.Match.Save().Choices[^2].Attackers!);
        Assert.Single(game.Match.Save().Choices[^1].Blocks!);
    }

    /// <summary>A choice with an ability and a target is in the file too, and chance goes on as it did.</summary>
    [Fact]
    public void AMatchWithAbilitiesGoesOnFromAFile()
    {
        CardMatch match = RandomMatches.Begin(9);
        RandomNumbers random = new(9);

        for (int done = 0; done < 200 && !match.IsOver; done++)
        {
            match.Do(RandomMatches.Choose(match, random));
        }

        SavedMatch saved = match.Save();
        string text = JsonSerializer.Serialize(saved, TestJson.Default.SavedMatch);
        CardMatch again = CardMatch.Continue(RandomMatches.GetCatalog(9), JsonSerializer.Deserialize(text, TestJson.Default.SavedMatch)!);

        Assert.Contains(saved.Choices, choice => choice.Kind == MatchChoiceKind.UseAbility);
        Assert.Contains(saved.Choices, choice => choice.Target?.Card is not null);
        Assert.Contains(saved.Choices, choice => choice.Target?.Player is not null);
        Assert.Equal(saved.Choices, again.Save().Choices);
        Assert.Equal(TestText.DescribeAll(match), TestText.DescribeAll(again));
    }

    [Fact]
    public void WhatDoesNotFitAnyMoreIsRefused()
    {
        SavedMatch saved = Play().Save();
        ShvlchckException wrongChoice = Assert.Throws<ShvlchckException>(
            () => CardMatch.Continue(TestGames.Forest, saved with { Choices = [.. saved.Choices, MatchChoice.Play(3), MatchChoice.StopReacting()] }));
        ShvlchckException wrongCard = Assert.Throws<ShvlchckException>(
            () => CardMatch.Continue(TestGames.Forest, saved with { Start = Start with { Deck = Repeat("dragon") } }));

        Assert.Equal(("SHV42002", "SHV42002"), (wrongChoice.Code, wrongCard.Code));
        Assert.Contains("is not allowed now", wrongChoice.Message, StringComparison.Ordinal);
        Assert.Contains("No deck can have a card 'dragon' now", wrongCard.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTheMatchItselfIsSavedAndOnlyACopyIsFilled()
    {
        CardMatch match = Play();
        CardMatch copy = match.CreateCopy(1);

        Assert.Equal((false, true), (match.IsCopy, copy.IsCopy));
        Assert.Equal(0, copy.CreateView(0).EventCount);
        _ = Assert.Throws<InvalidOperationException>(copy.Save);
        _ = Assert.Throws<InvalidOperationException>(() => match.CopyFrom(copy));
        _ = Assert.Throws<ArgumentException>(() => copy.CopyFrom(Play()));
    }

    [Fact]
    public void AMatchThatCannotBeginSaysWhy()
    {
        _ = Assert.Throws<ArgumentException>(() => new CardMatch(TestGames.Forest, Start with { FirstSide = 2 }));
        _ = Assert.Throws<ArgumentException>(() => new CardMatch(TestGames.Forest, Start with { Deck = Repeat("dragon") }));
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => new CardMatch(TestGames.Forest, Start with { Deck = TestGames.Repeat("wolf", 990) }));
        Assert.Contains("1042 cards together, but a match can have 1000", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ChoicesAreComparedByWhatTheyMean()
    {
        Assert.Equal(MatchChoice.Attack(1, 2), MatchChoice.Attack([1, 2]));
        Assert.Equal(MatchChoice.Attack(1, 2).GetHashCode(), MatchChoice.Attack([1, 2]).GetHashCode());
        Assert.NotEqual(MatchChoice.Attack(1, 2), MatchChoice.Attack(2, 1));
        Assert.NotEqual(MatchChoice.Block(new MatchBlock(1, 2)), MatchChoice.Block());
        Assert.Equal("Block 1 blocks 2", MatchChoice.Block(new MatchBlock(1, 2)).ToString());
        Assert.Equal("EndTurn", MatchChoice.EndTurn().ToString());
    }

    private static IReadOnlyList<string> Repeat(string name)
    {
        return TestGames.Repeat(name, 40);
    }

    private static CardMatch Play()
    {
        CardMatch match = new(TestGames.Forest, Start);
        match.Do(MatchChoice.PutHandBack());
        match.Do(MatchChoice.KeepHand());
        match.Do(match.ListChoices().First(choice => choice.Kind == MatchChoiceKind.PutShard));
        match.Do(match.ListChoices().First(choice => choice.Kind == MatchChoiceKind.Play));
        match.Do(match.ListChoices().First(choice => choice.Kind == MatchChoiceKind.Attack));
        return match;
    }

    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(SavedMatch))]
    private sealed partial class TestJson : JsonSerializerContext;
}
