// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

public sealed class ShownMatchTests
{
    private readonly TestMatch game = new();

    [Fact]
    public void TheMatchIsShownOneEventAfterTheOther()
    {
        int bear = game.PutOnTable(0, "bear");
        int wolf = game.PutOnTable(1, "wolf");
        ShownMatch shown = game.Match.CreateShownMatch(side: 0);
        Assert.True(shown.IsUpToDate);
        game.Fight(bear, wolf);

        Assert.False(shown.IsUpToDate);
        Assert.Equal((0, 0), (Look(shown, bear).Damage, Look(shown, wolf).Damage));
        ShowUntil(shown, MatchEventKind.CardDamaged);
        Assert.True(Look(shown, wolf).Damage > 0);
        Assert.Equal(0, Look(shown, bear).Damage);
        ShowUntil(shown, MatchEventKind.Destroyed);

        // It is seen on the table at the moment in which it breaks, and is gone with the next thing that happens.
        Assert.Contains(wolf, shown.View.Cards.GetCards(game.Match.Places.GetRow(1, "creature")).ToArray().Select(card => card!.Value));
        shown.ShowAll();
        Assert.True(shown.IsUpToDate);
        Assert.Contains(wolf, shown.View.Cards.GetCards(game.Match.Places.GetGraveyard(1)).ToArray().Select(card => card!.Value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(null)]
    public void InTheEndThePictureIsAsTheMatch(int? side)
    {
        for (int number = 0; number < 12; number++)
        {
            CardMatch match = RandomMatches.Begin(number);
            MatchView view = match.CreateView(side);
            ShownMatch shown = match.CreateShownMatch(side);
            RandomNumbers random = new(number);

            while (!match.IsOver && match.Turn < 30)
            {
                match.Do(RandomMatches.Choose(match, random));

                // Sometimes somebody does not want to wait, and sometimes several choices wait.
                while (shown.HasNext && random.NextBool(0.9f))
                {
                    MatchEvent happened = shown.ShowNext();
                    Assert.Equal(view.GetEvent(shown.ShownCount - 1), happened);
                }

                if (random.NextBool(0.3f))
                {
                    shown.ShowAll();
                    Assert.Equal(TestText.Describe(view), TestText.Describe(shown.View));
                }
            }

            shown.ShowAll();
            Assert.Equal(TestText.Describe(view), TestText.Describe(shown.View));
        }
    }

    [Fact]
    public void ThePictureSeesTheMovesOfTheCards()
    {
        ShownMatch shown = game.Match.CreateShownMatch(side: 0);
        game.PassARound();
        int before = shown.View.Cards.MoveCount;
        ShowUntil(shown, MatchEventKind.CardDrawn);
        Assert.Equal(before + 1, shown.View.Cards.MoveCount);
        Assert.Equal(game.Match.Places.GetHand(1), shown.View.Cards.GetMove(before).To);
    }

    [Fact]
    public void APictureThatIsNotNeededAnyMoreRemembersNothing()
    {
        ShownMatch shown = game.Match.CreateShownMatch(side: 0);
        game.PassARound();
        Assert.True(shown.HasNext);
        shown.Dispose();
        Assert.False(shown.HasNext);
        game.PassARound();

        Assert.False(shown.HasNext);
        Assert.Throws<InvalidOperationException>(() => shown.ShowNext());
    }

    [Fact]
    public void ACopyHasNothingToShow()
    {
        Assert.Throws<InvalidOperationException>(() => game.Match.CreateCopy(seed: 1).CreateShownMatch(side: 0));
        Assert.Throws<InvalidOperationException>(() => game.Match.CreateShownMatch(side: 0).ShowNext());
    }

    [Theory]
    [InlineData(CardKeyword.Armored, true)]
    [InlineData(CardKeyword.Deadly, false)]
    [InlineData(CardKeyword.HealsPlayer, false)]
    [InlineData(CardKeyword.StrikesFirst, false)]
    [InlineData(CardKeyword.StrikesTwice, false)]
    [InlineData(CardKeyword.Flies, false)]
    [InlineData(CardKeyword.CannotBeBlocked, false)]
    public void AKeywordThatMadeADifferenceIsWrittenDown(CardKeyword keyword, bool isOfBlocker)
    {
        int attacker = game.PutOnTable(0, "bear", isOfBlocker ? [] : [keyword]);
        int blocker = game.PutOnTable(1, "wall", isOfBlocker ? [keyword] : [CardKeyword.Flies]);

        if (keyword == CardKeyword.CannotBeBlocked)
        {
            game.Fight([attacker]);
        }
        else
        {
            game.Fight(attacker, blocker);
        }

        Assert.Contains(FindWorked(), worked => worked.Keyword == keyword && worked.Card == (isOfBlocker ? blocker : attacker));
        Assert.DoesNotContain(FindWorked(), worked => worked.Keyword != keyword);
    }

    [Fact]
    public void SwiftnessPiercingAndGuardingAreWrittenDownToo()
    {
        int swift = game.PutOnTable(0, "giant", CardKeyword.AttacksAtOnce, CardKeyword.Pierces, CardKeyword.Flies);
        game.State.Cards[swift].EnteredTurn = game.Match.Turn;
        int guard = game.PutOnTable(1, "mouse", CardKeyword.BlocksFlying);
        game.Fight(swift, guard);

        Assert.Equal(
            [CardKeyword.AttacksAtOnce, CardKeyword.Flies, CardKeyword.BlocksFlying, CardKeyword.Pierces],
            FindWorked().Select(worked => worked.Keyword!.Value));
        Assert.All(game.GetEvents().Where(it => it.Kind is MatchEventKind.CardDamaged or MatchEventKind.PlayerDamaged), it => Assert.True(it.IsFromFight));
    }

    private static void ShowUntil(ShownMatch shown, MatchEventKind kind)
    {
        while (shown.ShowNext().Kind != kind)
        {
        }
    }

    private static MatchCard Look(ShownMatch shown, int card)
    {
        return shown.View.GetCard(card)!.Value;
    }

    private IReadOnlyList<MatchEvent> FindWorked()
    {
        return [.. game.GetEvents().Where(happened => happened.Kind == MatchEventKind.KeywordWorked)];
    }
}
