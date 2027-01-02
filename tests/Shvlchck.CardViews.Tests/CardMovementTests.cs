// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Cards;
using Shvlchck.Cards.Tests;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CardViews.Tests;

public sealed class CardMovementTests
{
    [Fact]
    public void EverythingLiesInItsPlaceAtFirst()
    {
        ShownTable shown = new();
        Assert.False(shown.Movement.IsMoving);
        shown.AssertIsInPlace();
        shown.Step();
        Assert.Empty(shown.Movement.Events);
    }

    [Fact]
    public void DealtCardsSetOffOneAfterTheOtherAndTurnOverOnTheWay()
    {
        ShownTable shown = new(new CardTable(TestTable.CreateDeck(), TestTable.Places));

        for (int round = 0; round < 3; round++)
        {
            _ = shown.Table.Draw(TestTable.Deck, TestTable.NearHand);
            _ = shown.Table.Draw(TestTable.Deck, TestTable.FarHand);
        }

        // The rules are done. In the picture, the first card sets off, and the others still lie on the deck.
        shown.Step();
        Assert.Equal(46, shown.View.Count(TestTable.Deck));
        Assert.Equal(51, shown.Movement.CountLying(TestTable.Deck));
        ShownCard first = shown.Movement.GetCards(TestTable.NearHand)[0];
        ShownCard last = shown.Movement.GetCards(TestTable.FarHand)[2];
        Assert.True(first is { IsFlying: true, IsWaiting: false, IsFrontUp: false, Card: not null });
        Assert.True(last is { IsFlying: true, IsWaiting: true, IsFrontUp: false, Card: null });
        Assert.Equal([new CardEvent(CardEventKind.SetOff, TestTable.Deck, TestTable.NearHand)], shown.Movement.Events);

        int lying = 51;

        while (shown.Movement.IsMoving)
        {
            shown.Step();
            int now = shown.Movement.CountLying(TestTable.Deck);
            Assert.InRange(lying - now, 0, 1);
            Assert.False(last.IsFrontUp);
            lying = now;
        }

        Assert.Equal(46, lying);
        Assert.True(first.IsFrontUp);
        Assert.Equal(4, shown.Movement.Events.Count);
        shown.AssertIsInPlace();
    }

    [Fact]
    public void ACardCanBeAtItsNewPlaceAtOnce()
    {
        ShownTable shown = new();
        int card = shown.View.GetCards(TestTable.NearHand)[0]!.Value;
        shown.Movement.StartFrom(card, start: null);
        shown.Table.Move(card, TestTable.Pile);

        shown.Step();

        ShownCard moved = shown.Movement.Find(card)!;
        Assert.Equal(TestTable.Pile, moved.Place);
        Assert.False(moved.IsFlying);
        Assert.Equal(ShownTable.Spreads[TestTable.Pile].GetPose(0, 1, ShownTable.Size).Position, moved.Pose.Position);
    }

    [Fact]
    public void AWayCanBeginSomewhereElse()
    {
        ShownTable shown = new();
        int card = shown.View.GetCards(TestTable.NearHand)[0]!.Value;
        Pose start = new(new Vector3(-9f, 0f, 9f), Quaternion.Identity, Scale: 1f);
        shown.Movement.StartFrom(card, start);
        shown.Table.Move(card, TestTable.Pile);

        shown.Step();

        Assert.True(Vector3.Distance(start.Position, shown.Movement.Find(card)!.Pose.Position) < 2f);
        _ = shown.StepUntilStill();
        shown.AssertIsInPlace();
    }

    /// <summary>A whole deck would need almost five seconds with the usual pause.</summary>
    [Fact]
    public void ManyCardsDoNotTakeForever()
    {
        ShownTable shown = new();
        shown.Table.Gather(TestTable.Deck);
        int few = shown.StepUntilStill();
        shown.AssertIsInPlace();

        while (shown.Table.Draw(TestTable.Deck, TestTable.Pile) is not null)
        {
        }

        int all = shown.StepUntilStill();
        Assert.InRange(few, 30, 120);
        Assert.InRange(all, 45, 120);
        shown.AssertIsInPlace();
    }

    [Fact]
    public void FinishingPutsEverythingIntoItsPlaceAtOnce()
    {
        ShownTable shown = new();
        _ = shown.Table.Draw(TestTable.Deck, TestTable.NearHand);
        shown.Table.Move(shown.Table.GetCards(TestTable.NearHand)[0], TestTable.Pile);
        shown.Table.Move(shown.Table.GetCards(TestTable.FarHand)[0], TestTable.Pile);
        shown.Step();
        Assert.True(shown.Movement.IsMoving);

        shown.Finish();
        Assert.False(shown.Movement.IsMoving);
        shown.AssertIsInPlace();
    }

    /// <summary>It comes from the middle and not from where it was, because that would tell how long it was in the hand.</summary>
    [Fact]
    public void ACardFromAHiddenHandComesFromTheMiddleWithItsBackUp()
    {
        ShownTable shown = new();
        ShownCard middle = shown.Movement.GetCards(TestTable.FarHand)[2];
        int played = shown.Table.GetCards(TestTable.FarHand)[4];

        // The side also draws a card, so the hand has as many cards as before. The picture still shows where each one came from.
        shown.Table.Move(played, TestTable.Pile);
        _ = shown.Table.Draw(TestTable.Deck, TestTable.FarHand);
        Assert.False(middle.IsFrontUp);
        shown.Step();

        Assert.Same(middle, Assert.Single(shown.Movement.GetCards(TestTable.Pile)));
        Assert.Equal(played, middle.Card);
        Assert.False(middle.IsFrontUp);
        Assert.Equal(TestTable.Deck, shown.Movement.GetCards(TestTable.FarHand)[4].From);
        _ = shown.StepUntilStill();
        Assert.True(middle.IsFrontUp);
        shown.AssertIsInPlace();
    }

    [Fact]
    public void ACardIsTurnedOverWhereItLies()
    {
        ShownTable shown = new();
        int card = shown.Table.Draw(TestTable.Deck, TestTable.Pile, CardSight.Nobody)!.Value;
        _ = shown.StepUntilStill();
        ShownCard lying = Assert.Single(shown.Movement.GetCards(TestTable.Pile));
        Assert.Null(lying.Card);
        shown.Movement.ClearEvents();

        shown.Table.SetSight(card, CardSight.Everybody);
        _ = shown.StepUntilStill();
        Assert.Same(lying, Assert.Single(shown.Movement.GetCards(TestTable.Pile)));
        Assert.Equal(card, lying.Card);
        Assert.Equal([new CardEvent(CardEventKind.TurnedOver, TestTable.Pile, TestTable.Pile)], shown.Movement.Events);
        shown.AssertIsInPlace();
    }

    /// <summary>A card never shows its front without a number, and never has one after its front is gone.</summary>
    [Fact]
    public void AHiddenCardHasNoNumberOnceItsBackIsUp()
    {
        ShownTable shown = new();
        RandomNumbers random = new(21);

        for (int step = 0; step < 6_000; step++)
        {
            if (random.NextBool(0.1f))
            {
                TestTable.DoSomething(shown.Table, random);
            }

            shown.Step();

            for (int place = 0; place < TestTable.Places.Count; place++)
            {
                ReadOnlySpan<int?> cards = shown.View.GetCards(place);

                for (int index = 0; index < cards.Length; index++)
                {
                    ShownCard card = shown.Movement.GetCards(place)[index];

                    if (cards[index] is int number)
                    {
                        Assert.Equal(number, card.Card);
                    }
                    else
                    {
                        Assert.Equal(card.IsFrontUp, card.Card is not null);
                    }
                }
            }
        }

        _ = shown.StepUntilStill();
        shown.AssertIsInPlace();
    }

    [Fact]
    public void TheMovementNeverChangesTheGame()
    {
        ShownTable shown = new();
        CardTable alone = TestTable.CreateDealt();
        RandomNumbers random = new(4);
        RandomNumbers same = new(4);

        for (int move = 0; move < 300; move++)
        {
            TestTable.DoSomething(shown.Table, random);
            TestTable.DoSomething(alone, same);
            shown.Step();
        }

        Assert.All(Enumerable.Range(0, 4), place => Assert.Equal(alone.GetCards(place).ToArray(), shown.Table.GetCards(place).ToArray()));
    }

    [Fact]
    public void CalmMovementsAreShorterAndStraight()
    {
        (int usual, float usualHeight) = DrawOne(isCalm: false);
        (int calm, float calmHeight) = DrawOne(isCalm: true);
        Assert.True(calm < usual * 0.6f, $"Calm took {calm} steps, and usual {usual}.");
        Assert.True(usualHeight > 0.8f, $"The card came up only to {usualHeight}.");
        Assert.InRange(calmHeight, 0f, 0.1f);

        static (int Steps, float Height) DrawOne(bool isCalm)
        {
            ShownTable shown = new();
            shown.Movement.IsCalm = isCalm;
            shown.Table.Move(shown.Table.GetCards(TestTable.Deck)[0], TestTable.Pile);
            float height = 0f;
            int steps = 0;

            do
            {
                shown.Step();
                steps++;
                height = MathF.Max(height, shown.Movement.GetCards(TestTable.Pile)[0].Pose.Position.Y);
            }
            while (shown.Movement.IsMoving);

            return (steps, height);
        }
    }

    [Fact]
    public void AfterAForgottenOrAForeignStartEverythingStillFindsItsPlace()
    {
        ShownTable shown = new();
        RandomNumbers random = new(8);

        // More moves than the table remembers.
        for (int move = 0; move < 1_000; move++)
        {
            TestTable.DoSomething(shown.Table, random);
        }

        _ = shown.StepUntilStill();
        shown.AssertIsInPlace();

        // A table that is filled from a saved game has no moves at all.
        shown.Table.CopyFrom(CreateOther(shown.Table));
        _ = shown.StepUntilStill();
        shown.AssertIsInPlace();

        static CardTable CreateOther(CardTable table)
        {
            CardTable other = new(table.Deck, TestTable.Places);
            _ = other.Draw(TestTable.Deck, TestTable.Pile);
            _ = other.Draw(TestTable.Deck, TestTable.NearHand);
            return other;
        }
    }

    /// <summary>The moves after the new start are as many as those before, so only their number could not tell them apart.</summary>
    [Fact]
    public void AfterANewStartNoOldMoveIsPlayed()
    {
        ShownTable shown = new(new CardTable(TestTable.CreateDeck(), TestTable.Places));
        _ = shown.Table.Draw(TestTable.Deck, TestTable.NearHand);
        _ = shown.StepUntilStill();

        shown.Table.CopyFrom(new CardTable(shown.Table.Deck, TestTable.Places));
        _ = shown.Table.Draw(TestTable.Deck, TestTable.Pile);
        _ = shown.Table.Draw(TestTable.Deck, TestTable.Pile);
        shown.Movement.ClearEvents();
        shown.Step();

        // The card in the hand and one from the deck go to the pile, and nothing else moves.
        Assert.Equal(2, shown.Movement.GetCards(TestTable.Pile).Count);
        Assert.Empty(shown.Movement.GetCards(TestTable.NearHand));
        _ = shown.StepUntilStill();
        shown.AssertIsInPlace();
    }

    [Fact]
    public void APointedCardComesUpAndACarriedOneIsDrawnLast()
    {
        ShownTable shown = new();
        int card = shown.View.GetCards(TestTable.NearHand)[1]!.Value;
        ShownCard pointed = shown.Movement.GetCards(TestTable.NearHand)[1];
        float height = pointed.Pose.Position.Y;
        shown.Movement.Pointed = card;
        _ = shown.StepUntilStill();
        Assert.True(pointed.Pose.Position.Y > height + 0.1f);
        shown.Movement.Pointed = null;

        for (int step = 0; step < 60; step++)
        {
            shown.Movement.CarryAbove(card, TestTable.Pile);
            shown.Step();
        }

        // The pile is empty, so the card waits above the first place on it.
        Pose goal = ShownTable.Spreads[TestTable.Pile].GetPose(0, 1, ShownTable.Size, ShownTable.Motion.ChosenLift);
        Assert.True(Vector3.Distance(goal.Position, pointed.Pose.Position) < 0.01f);
        Assert.True(pointed.IsCarried);
        Assert.Same(pointed, shown.Movement.FromBelow[^1]);
        Assert.Equal(TestTable.NearHand, shown.Table.FindPlace(card));

        // Let go, it returns.
        _ = shown.StepUntilStill();
        Assert.False(pointed.IsCarried);
        shown.AssertIsInPlace();
    }

    /// <summary>A game ends all movements before the player does something. The card that was just dropped must not jump back for that.</summary>
    [Fact]
    public void ADroppedCardFliesFromWhereItWasCarried()
    {
        ShownTable shown = new();
        int card = shown.View.GetCards(TestTable.NearHand)[1]!.Value;
        ShownCard carried = shown.Movement.GetCards(TestTable.NearHand)[1];

        for (int step = 0; step < 60; step++)
        {
            shown.Movement.CarryAbove(card, TestTable.Pile);
            shown.Step();
        }

        Vector3 place = carried.Pose.Position;
        shown.Movement.CarryAbove(card, TestTable.Pile);
        shown.Finish();
        Assert.Equal(place, carried.Pose.Position);
        shown.Table.Move(card, TestTable.Pile);
        shown.Step();

        Assert.True(Vector3.Distance(place, carried.Pose.Position) < 0.5f, $"The card jumped from {place} to {carried.Pose.Position}.");
        _ = shown.StepUntilStill();
        shown.AssertIsInPlace();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheMouseCarriesACardWhereItTookIt(bool isFlat)
    {
        ShownTable shown = new();
        ScreenSize screen = new(1280, 720);
        CardCamera camera = CreateCamera(isFlat);
        int card = shown.View.GetCards(TestTable.NearHand)[4]!.Value;
        ShownCard carried = shown.Movement.GetCards(TestTable.NearHand)[4];
        Vector2 middle = camera.FindOnScreen(carried.Pose.Position, screen)!.Value;
        Vector2 grabbed = new(20f, -15f);

        for (int step = 0; step < 90; step++)
        {
            shown.Movement.CarryWithMouse(card, middle + grabbed + new Vector2(-step, -step), screen, camera);
            shown.Step();
        }

        for (int step = 0; step < 60; step++)
        {
            shown.Movement.CarryWithMouse(card, middle + grabbed + new Vector2(-89f, -89f), screen, camera);
            shown.Step();
        }

        Vector2 found = camera.FindOnScreen(carried.Pose.Position, screen)!.Value;
        Assert.True(Vector2.Distance(middle + new Vector2(-89f, -89f), found) < 2f, $"The card is at {found}.");
        Assert.Equal(ShownTable.Motion.CarryHeight, carried.Pose.Position.Y, 0.01f);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheMouseFindsCardsAndPlaces(bool isFlat)
    {
        ShownTable shown = new();
        ScreenSize screen = new(1280, 720);
        CardCamera camera = CreateCamera(isFlat);

        for (int index = 0; index < 5; index++)
        {
            // The right part of a card is below the next one.
            Pose pose = ShownTable.Spreads[TestTable.NearHand].GetPose(index, 5, ShownTable.Size);
            Vector2 mouse = camera.FindOnScreen(pose.FindPlace(new Vector3(-0.3f, 0f, 0f)), screen)!.Value;
            Assert.Equal(index, shown.Movement.FindCard(mouse, screen, camera, TestTable.NearHand));
            Assert.Equal(TestTable.NearHand, shown.Movement.FindPlace(mouse, screen, camera));
        }

        // An empty place can be found too, and with a margin also a little beside it.
        Vector2 pile = camera.FindOnScreen(new Vector3(3f, 0f, 0f), screen)!.Value;
        Assert.Equal(TestTable.Pile, shown.Movement.FindPlace(pile, screen, camera));
        Assert.Null(shown.Movement.FindCard(pile, screen, camera, TestTable.Pile));
        Vector2 beside = camera.FindOnScreen(new Vector3(3.8f, 0f, 0f), screen)!.Value;
        Assert.Null(shown.Movement.FindPlace(beside, screen, camera));
        Assert.Equal(TestTable.Pile, shown.Movement.FindPlace(beside, screen, camera, margin: 0.4f));
    }

    [Fact]
    public void LowerCardsAreDrawnFirst()
    {
        ShownTable shown = new();
        RandomNumbers random = new(2);

        for (int step = 0; step < 2_000; step++)
        {
            if (random.NextBool(0.2f))
            {
                TestTable.DoSomething(shown.Table, random);
            }

            shown.Step();
        }

        _ = shown.StepUntilStill();
        float[] heights = [.. shown.Movement.FromBelow.Select(card => card.Pose.Position.Y)];
        Assert.Equal(52, heights.Length);
        Assert.Equal(heights.Order(), heights);
    }

    [Fact]
    public void ShowingMakesNoGarbage()
    {
        ShownTable shown = new();
        RandomNumbers random = new(6);
        ScreenSize screen = new(1280, 720);
        CardCamera camera = CreateCamera(isFlat: false);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 600; step++)
            {
                if (step % 20 == 0)
                {
                    TestTable.DoSomething(shown.Table, random);
                }

                _ = shown.Movement.FindPlace(new Vector2(600f, 300f), screen, camera, margin: 0.2f);
                _ = shown.Movement.FindCard(new Vector2(600f, 600f), screen, camera, TestTable.NearHand);
                shown.Step();
                shown.Movement.ClearEvents();
            }
        });
    }

    [Fact]
    public void WrongSettingsAreRefused()
    {
        CardView view = new(TestTable.CreateDealt(), TestTable.Near);
        Assert.Contains(
            "There are 4 places, but 3 spreads",
            Assert.Throws<ArgumentException>(
                () => new CardMovement(view, ShownTable.Spreads[..3], ShownTable.Size, ShownTable.Motion, ShownTable.StepsPerSecond)).Message);
        SettingsLimits.AssertSameAsInAFile(ShownTable.Motion, motion => motion.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(ShownTable.Size, size => size.ThrowIfWrong());
        SettingsLimits.AssertSameAsInAFile(ShownTable.Row, spread => spread.ThrowIfWrong());
        _ = Assert.Throws<ArgumentException>((ShownTable.Row with { MostWidth = 0f }).ThrowIfWrong);
    }

    private static CardCamera CreateCamera(bool isFlat)
    {
        Camera camera = new() { ViewHeight = 14f };

        if (isFlat)
        {
            return CardCamera.CreateFlat(camera);
        }

        camera.View = CameraView.Perspective;
        camera.LookFrom(new Vector3(0f, 12f, 10f), new Vector3(0f, 0f, 1f));
        return CardCamera.CreateInSpace(camera);
    }
}
