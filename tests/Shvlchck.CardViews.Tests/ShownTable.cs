// 270101_code
// 270101_documentation
using Shvlchck.Cards;
using Shvlchck.Cards.Tests;
using Shvlchck.Core;

namespace Shvlchck.CardViews.Tests;

/// <summary>A table with its picture, as the near side sees it.</summary>
internal sealed class ShownTable
{
    public const int StepsPerSecond = 60;

    public static readonly CardSize Size = new() { Width = 1.2f, Height = 1.7f, Thickness = 0.02f };

    public static readonly CardMovementSettings Motion = new()
    {
        SecondsBehind = 0.06f,
        FlySeconds = 0.1f,
        Hop = 0.22f,
        PauseSeconds = 0.09f,
        MostPauseSeconds = 0.8f,
        CarrySeconds = 0.035f,
        CarryHeight = 1.5f,
        CarryTilt = 18f,
        LeanDegrees = 2f,
        MostLeanDegrees = 24f,
        PointedLift = 0.18f,
        ChosenLift = 0.4f,
        CalmShare = 0.4f,
    };

    public static readonly CardSpread Row = new() { X = 0f, Y = 0f, Z = 0f, Scale = 1f, Spacing = 1f, Fan = 0f, Tilt = 0f };

    /// <summary>A deck at the left, a hand like a fan, a smaller hand at the other side, and a pile.</summary>
    public static readonly CardSpread[] Spreads =
    [
        Row with { X = -6f, Spacing = 0f },
        Row with { Y = 0.5f, Z = 4f, Fan = 4f, Tilt = 30f },
        Row with { Z = -4f, Scale = 0.7f, Spacing = 0.6f },
        Row with { X = 3f, Spacing = 0f },
    ];

    /// <param name="table">The table, or null for one with five cards in each hand.</param>
    public ShownTable(CardTable? table = null)
    {
        Table = table ?? TestTable.CreateDealt();
        View = new CardView(Table, TestTable.Near);
        Movement = new CardMovement(View, Spreads, Size, Motion, StepsPerSecond);
    }

    public CardTable Table { get; }

    public CardView View { get; }

    public CardMovement Movement { get; }

    public void Step()
    {
        View.Look(Table);
        Movement.Step(View);
    }

    public void Finish()
    {
        View.Look(Table);
        Movement.Finish(View);
    }

    /// <returns>How many steps it took until nothing moved.</returns>
    public int StepUntilStill()
    {
        int steps = 0;

        do
        {
            Step();
            steps++;
            Assert.True(steps < 1000, "The cards never come to rest.");
        }
        while (Movement.IsMoving);

        return steps;
    }

    /// <summary>Fails unless every card of the picture is where the view says, with the right side up.</summary>
    public void AssertIsInPlace()
    {
        for (int place = 0; place < TestTable.Places.Count; place++)
        {
            ReadOnlySpan<int?> cards = View.GetCards(place);
            IReadOnlyList<ShownCard> shown = Movement.GetCards(place);
            Assert.Equal(cards.ToArray(), shown.Select(card => card.Card));
            Assert.Equal(cards.Length, Movement.CountLying(place));

            for (int index = 0; index < cards.Length; index++)
            {
                Assert.Equal(place, shown[index].Place);
                Assert.Equal(cards[index] is not null, shown[index].IsFrontUp);
                float away = System.Numerics.Vector3.Distance(Spreads[place].GetPose(index, cards.Length, Size).Position, shown[index].Pose.Position);
                Assert.InRange(away, 0f, 0.011f);
            }
        }
    }
}
