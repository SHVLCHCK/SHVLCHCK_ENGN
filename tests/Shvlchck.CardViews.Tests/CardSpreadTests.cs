// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews.Tests;

public sealed class CardSpreadTests
{
    [Fact]
    public void APileGrowsUpAndARowGoesToTheRight()
    {
        CardSpread pile = ShownTable.Row with { X = 2f, Spacing = 0f };
        Assert.Equal(new Vector3(2f, 0.01f, 0f), pile.GetPose(0, 3, ShownTable.Size).Position);
        Assert.Equal(0.024f, pile.GetPose(1, 3, ShownTable.Size).Position.Y - pile.GetPose(0, 3, ShownTable.Size).Position.Y, 0.0001f);

        CardSpread row = ShownTable.Row with { Spacing = 1.5f };
        Assert.Equal([-1.5f, 0f, 1.5f], Enumerable.Range(0, 3).Select(index => row.GetPose(index, 3, ShownTable.Size).Position.X));

        // Cards that do not touch lie on the table, all of them.
        Assert.Equal(row.GetPose(0, 3, ShownTable.Size).Position.Y, row.GetPose(2, 3, ShownTable.Size).Position.Y);
    }

    [Fact]
    public void ACrowdedRowMovesCloserTogether()
    {
        CardSpread row = ShownTable.Row with { Spacing = 1.5f, MostWidth = 7.2f };
        Assert.Equal(1.5f, FindSpacing(row, 4), 0.001f);
        Assert.Equal(6f / 9f, FindSpacing(row, 10), 0.001f);
        Assert.Equal(7.2f, 2f * row.FindArea(10, ShownTable.Size).HalfSize.X, 0.001f);

        static float FindSpacing(CardSpread row, int count)
        {
            return row.GetPose(1, count, ShownTable.Size).Position.X - row.GetPose(0, count, ShownTable.Size).Position.X;
        }
    }

    [Fact]
    public void AHandIsLikeAFan()
    {
        CardSpread hand = ShownTable.Row with { Fan = 5f };
        FlatCard[] cards = [.. Enumerable.Range(0, 5).Select(index => FlatCard.From(hand.GetPose(index, 5, ShownTable.Size)))];

        // The left card leans to the left, which is against the clock, and the outer ones are lower.
        Assert.Equal(float.DegreesToRadians(10f), cards[0].Turn, 0.001f);
        Assert.Equal(0f, cards[2].Turn, 0.001f);
        Assert.Equal(cards[0].Middle.Y, cards[4].Middle.Y, 0.001f);
        Assert.True(cards[0].Middle.Y < cards[1].Middle.Y && cards[1].Middle.Y < cards[2].Middle.Y);
    }

    [Fact]
    public void AFlatCardGetsNarrowWhileItTurnsOver()
    {
        Pose open = new(new Vector3(1f, 0.5f, 2f), Quaternion.Identity, Scale: 2f);
        FlatCard front = FlatCard.From(open);
        Assert.Equal(new Vector2(1f, -2f), front.Middle);
        Assert.Equal(new Vector2(2f, 2f), front.Scale);
        Assert.True(front.IsFrontUp);

        FlatCard between = FlatCard.From(Pose.Blend(open, open.TurnOver(), 0.49f));
        Assert.InRange(between.Scale.X, 0f, 0.2f);
        Assert.Equal(2f, between.Scale.Y, 0.001f);

        FlatCard back = FlatCard.From(open.TurnOver());
        Assert.False(back.IsFrontUp);
        Assert.Equal((2f, 0f), (back.Scale.X, MathF.Round(back.Turn, 3)));
    }
}
