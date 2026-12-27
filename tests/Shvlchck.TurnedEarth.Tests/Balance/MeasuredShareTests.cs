// 261227_code
// 261227_documentation
using Shvlchck.Games.TurnedEarth.Balance.Measuring;

namespace Shvlchck.TurnedEarth.Tests.Balance;

public sealed class MeasuredShareTests
{
    [Fact]
    public void AShareOfAThousandIsRightToAboutThreeOfAHundred()
    {
        MeasuredShare share = MeasuredShare.OfYesAndNo(500, 1000);

        Assert.Equal((50.0, 46.9, 53.1), (share.Value, Math.Round(share.Lowest, 1), Math.Round(share.Highest, 1)));
    }

    [Fact]
    public void NothingInAFewBattlesDoesNotMeanNever()
    {
        MeasuredShare share = MeasuredShare.OfYesAndNo(0, 48);

        Assert.Equal((0.0, 0.0), (share.Value, share.Lowest));
        Assert.InRange(share.Highest, 5, 10);
    }

    /// <summary>In 95 of 100 measurements the true share is where the program is sure that it is.</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(0.05)]
    public void TheTrueShareIsAlmostAlwaysInside(double truth)
    {
        Random random = new(1);
        int inside = Enumerable.Range(0, 2000).Count(_ =>
        {
            MeasuredShare share = MeasuredShare.OfYesAndNo(Enumerable.Range(0, 200).Count(_ => random.NextDouble() < truth), 200);
            return share.Lowest <= truth * 100 && truth * 100 <= share.Highest;
        });

        Assert.InRange(inside, 1860, 1960);
    }

    /// <summary>A trick that wins exactly half as often as a careful player, but in other battles.</summary>
    [Fact]
    public void TheRatioOfTwoPlayersIsAlmostAlwaysInside()
    {
        Random random = new(1);
        int inside = Enumerable.Range(0, 2000).Count(_ =>
        {
            double[] careful = [.. Enumerable.Range(0, 200).Select(_ => random.NextDouble() < 0.8 ? 1.0 : 0.0)];
            double[] trick = [.. Enumerable.Range(0, 200).Select(_ => random.NextDouble() < 0.4 ? 1.0 : 0.0)];
            MeasuredShare share = MeasuredShare.OfRatio(trick, careful);
            return share.Lowest <= 50 && share.Highest >= 50;
        });

        Assert.InRange(inside, 1860, 1960);
    }

    [Fact]
    public void WithoutAVictoryThereIsNoRatio()
    {
        Assert.Equal(0, MeasuredShare.OfRatio([1, 0], [0, 0]).Count);
        Assert.Equal(0, MeasuredShare.OfRatio([], []).Count);
        Assert.Equal(0, MeasuredShare.OfYesAndNo(0, 0).Count);
    }

    [Theory]
    [InlineData(80, 76, 84, "Met")]
    [InlineData(80, 74, 86, "MetButClose")]
    [InlineData(74, 70, 78, "MissedButClose")]
    [InlineData(95, 91, 98, "Missed")]
    public void TheVerdictSaysWhenItIsClose(double value, double lowest, double highest, string expected)
    {
        Assert.Equal(Enum.Parse<Verdict>(expected), new Goal(75, 90).Judge(new MeasuredShare(value, lowest, highest, 100)));
    }

    [Fact]
    public void MoreThanNothingIsNotMetByNothing()
    {
        MeasuredShare nothing = new(0, 0, 0, 100);

        Assert.Equal(Verdict.Met, new Goal(0, null).Judge(nothing));
        Assert.Equal(Verdict.Missed, new Goal(0, null) { IsMoreThanLeast = true }.Judge(nothing));
        Assert.Equal(Verdict.Unknown, new Goal(0, null).Judge(nothing with { Count = 0 }));
    }
}
