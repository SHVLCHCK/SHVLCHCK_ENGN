// 261227_code
// 261227_documentation
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Texts;
using static Shvlchck.CallASpade.Tests.Rules.TestDuels;

namespace Shvlchck.CallASpade.Tests;

public sealed class DuelTextsTests
{
    private static readonly Card[] Picks = [Pick(1), Pick(2), Pick(3), Pick(4)];
    private static readonly Card[] Deck = [Hoe(1), Hoe(2), Hoe(3), Hoe(4), Hoe(5)];
    private readonly DuelTexts texts = new(TestFiles.Game.Hud.Texts, isComputerPlaying: false);

    [Fact]
    public void EveryCardIsExplained()
    {
        (Card Card, string Text)[] expected =
        [
            (Shovel(4), "The shovel digs 4 deep."),
            (Pick(1), "The pick digs 1 deep."),
            (Hoe(6), "The hoe digs 6 deep."),
            (Heap, "A heap: the treasure lies 4 deeper than before."),
            (Cake, "A honey cake: the treasure is worth 3 more honey."),
            (Bees, "Bees: the other player cannot use this hole in the next turn."),
            (Hammer, "The hammer: digs 2 deep in all holes at once."),
            (Spectacles, "Spectacles: you see the other hand for this turn, and play one more card."),
            (Claw, "The claw: digs 1 to 6 deep, as you choose."),
        ];

        Assert.All(expected, entry => Assert.Equal(entry.Text, texts.DescribeCard(entry.Card, Numbers)));
    }

    [Fact]
    public void ThePreviewSaysWhatACardWillDo()
    {
        Treasure[] treasures = [new("A", 6, 2), new("B", 5, 3), new("C", 9, 4), new("D", 9, 5), new("E", 9, 6)];
        Duel duel = Start([Shovel(6), Heap, Cake, Bees], Picks, Deck, treasures);

        Assert.Equal("Yours! +2 honey", Preview(duel, card: 0, hole: 0));
        Assert.Equal("Caves in! Back: +3 honey", Preview(duel, card: 0, hole: 1));
        Assert.Equal("6 of 9", Preview(duel, card: 0, hole: 2));
        Assert.Equal("Now 13 deep", Preview(duel, card: 1, hole: 2));
        Assert.Equal("Worth 7 honey", Preview(duel, card: 2, hole: 2));
        Assert.Equal("Closed for one turn", Preview(duel, card: 3, hole: 2));
    }

    [Fact]
    public void ThePreviewSaysWhenAnotherCardFollowsAndWhenTheGameEnds()
    {
        Duel duel = Start([Shovel(1), Shovel(2), Spectacles, Hammer], Picks, Deck);
        Assert.Equal("Shows the other hand\nOne more card", Preview(duel, card: 2, Duel.EveryHole, target: 1));
        PlayOutcome hammer = DuelRules.Foresee(duel, new DuelCommand(3, Duel.EveryHole));
        Assert.Equal("2 of 8", texts.DescribePreview(hammer, hole: 1, isTarget: false));

        DuelRules.Play(duel, new DuelCommand(0, 3));
        DuelRules.Play(duel, new DuelCommand(4, 0));
        Assert.Equal("3 of 10\nOne more card", Preview(duel, card: 1, hole: 3));

        Treasure[] shallow = [new("A", 1, 2), new("B", 1, 2), new("C", 1, 2), new("D", 2, 2)];
        Duel last = Start([Shovel(1), Shovel(1), Hammer, Shovel(1)], Picks, treasures: shallow);
        Assert.Equal("Caves in! Back: +2 honey\nThe game ends", Preview(last, card: 2, Duel.EveryHole, target: 0));
    }

    [Fact]
    public void TheNewsTellWhatHappened()
    {
        Treasure[] treasures = [new("A", 6, 2), new("a boot", 5, 3), new("C", 1, 4), new("a ring", 2, 5), new("E", 9, 6)];
        Duel duel = Start([Shovel(6), Heap, Hammer, Bees], Picks, Deck, treasures);

        Assert.Equal("Back got a boot: 3 honey.", Tell(duel, 0, 1).Replace("Too deep! ", string.Empty));
        Assert.Equal("Front played: heap in hole 3", Tell(duel, 1, 2));
        Assert.Equal("Too deep! Back got C: 4 honey.\nFront found a ring: 5 honey.", Tell(duel, 2, Duel.EveryHole));
        Assert.Equal(
            ["Back had nothing to play and lost the turn.", "Front had nothing to play and lost the turn."],
            texts.DescribeSkipped(Side.Near, 2));
    }

    [Fact]
    public void AgainstTheComputerTheTextsSayWhoIsWho()
    {
        DuelTexts computerTexts = new(TestFiles.Game.Hud.Texts, isComputerPlaying: true);
        Treasure[] treasures = [new("A", 6, 2), new("B", 5, 3), new("a ring", 9, 4), new("D", 9, 5), new("E", 9, 6)];
        Duel duel = Start([Shovel(6), Spectacles, Cake, Bees], [Pick(5), Spectacles, Claw, Hammer], Deck, treasures);
        PlayOutcome mine = DuelRules.Foresee(duel, new DuelCommand(0, 1));
        Assert.Equal("Caves in! Computer: +3 honey", computerTexts.DescribePreview(mine, hole: 1, isTarget: true));
        Assert.Equal("Too deep! Computer got B: 3 honey.", computerTexts.DescribePlayed(duel, mine));
        Play(duel, card: 3, hole: 3);

        PlayOutcome takes = DuelRules.Foresee(duel, new DuelCommand(4, 1));
        Assert.Equal("Taken! +3 honey", computerTexts.DescribePreview(takes, hole: 1, isTarget: true));
        PlayOutcome looks = DuelRules.Foresee(duel, new DuelCommand(5, Duel.EveryHole));
        Assert.Equal("Looks at your hand\nOne more card", computerTexts.DescribePreview(looks, hole: 0, isTarget: true));
        Assert.Equal("Computer played: spectacles", computerTexts.DescribePlayed(duel, looks));
        Assert.Equal("Computer played: claw 4 in hole 1", computerTexts.DescribePlayed(duel, DuelRules.Foresee(duel, new DuelCommand(6, 0, 4))));
    }

    [Fact]
    public void ARefusalSaysWhy()
    {
        Assert.Equal("Nothing left here", texts.DescribeRefusal(Hole.Empty));
        Assert.Equal("Closed by bees", texts.DescribeRefusal(new Hole(0, 0, 7, 2, Tool.None, 1)));
    }

    private string? Preview(Duel duel, int card, int hole, int? target = null)
    {
        return texts.DescribePreview(DuelRules.Foresee(duel, new DuelCommand(card, hole)), target ?? hole, isTarget: true);
    }

    private string Tell(Duel duel, int card, int hole)
    {
        return texts.DescribePlayed(duel, DuelRules.Foresee(duel, new DuelCommand(card, hole)));
    }
}
