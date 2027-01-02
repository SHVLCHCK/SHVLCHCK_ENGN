// 270101_code
// 270101_documentation
using Shvlchck.CardViews;
using Shvlchck.CardViews.Tests;
using Shvlchck.Core;

namespace Shvlchck.CardMatches.Tests;

/// <summary>The cards on the screen follow a match, also when tokens come into it and leave it again.</summary>
public sealed class MatchPictureTests
{
    [Fact]
    public void ThePictureFollowsWholeMatches()
    {
        for (int number = 1; number < 20; number += 2)
        {
            CardMatch match = RandomMatches.Begin(number);
            RandomNumbers random = new(number);
            MatchView view = match.CreateView(0);
            CardMovement movement = CreateMovement(view);

            while (!match.IsOver)
            {
                match.Do(RandomMatches.Choose(match, random));
                movement.Step(view.Cards);
                AssertShowsTheSame(view, movement);
            }

            movement.Finish(view.Cards);
            Assert.False(movement.IsMoving);
        }
    }

    [Fact]
    public void ATokenFliesInAndOutAgain()
    {
        TestMatch game = new();
        MatchView view = game.Match.CreateView(0);
        CardMovement movement = CreateMovement(view);
        int row = game.Match.Places.GetRow(1, "creature");
        int token = game.Match.Table.MakeToken(game.Match.Catalog.Find("sprout")!, 1)!.Value;
        Look();
        Assert.Equal([new CardEvent(CardEventKind.SetOff, game.Match.Places.Outside, row)], movement.Events);
        Assert.Equal(token, Assert.Single(movement.GetCards(row)).Card);

        movement.Finish(view.Cards);
        movement.ClearEvents();
        game.Match.Table.Destroy(token);
        Look();
        Assert.Equal([new CardEvent(CardEventKind.SetOff, row, game.Match.Places.Outside)], movement.Events);
        Assert.Empty(movement.GetCards(row));

        // The test changes the match without a choice, so the view does not notice it.
        void Look()
        {
            view.Cards.Look(game.State.Table);
            movement.Step(view.Cards);
        }
    }

    private static CardMovement CreateMovement(MatchView view)
    {
        CardSpread[] spreads = [.. view.Places.All.Select((_, place) => ShownTable.Row with { Z = place * 2f })];
        return new CardMovement(view.Cards, spreads, ShownTable.Size, ShownTable.Motion, ShownTable.StepsPerSecond);
    }

    private static void AssertShowsTheSame(MatchView view, CardMovement movement)
    {
        for (int place = 0; place < view.Places.All.Count; place++)
        {
            int?[] cards = view.Cards.GetCards(place).ToArray();
            IReadOnlyList<ShownCard> shown = movement.GetCards(place);
            Assert.Equal(cards.Length, shown.Count);

            // A card that is hidden now still has its number until its back is up.
            Assert.All(Enumerable.Range(0, cards.Length).Where(index => cards[index] is not null), index => Assert.Equal(cards[index], shown[index].Card));
        }
    }
}
