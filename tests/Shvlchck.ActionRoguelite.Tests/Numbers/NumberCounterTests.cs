// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Numbers;

namespace Shvlchck.ActionRoguelite.Tests.Numbers;

/// <summary>Numbers that many things change. No test here knows what they mean in the game.</summary>
public sealed class NumberCounterTests
{
    private static readonly Dictionary<string, NumberSettings> Settings = new()
    {
        ["reach"] = new NumberSettings { Start = 2f, Least = 1f, Most = 10f },
        ["hearts"] = new NumberSettings { Start = 5f, Least = 1f, Most = 8f },
    };

    [Fact]
    public void WithoutChangesANumberIsItsStart()
    {
        NumberResult reach = Count()["reach"];
        Assert.Equal((2f, 2f, 0), (reach.Start, reach.Value, reach.Reasons.Count));
    }

    /// <summary>First everything is added, and then the factors follow: (2 + 1) x 2.</summary>
    [Fact]
    public void AddingComesBeforeMultiplying()
    {
        Assert.Equal(6f, Count(Source("a", 1, 1, times: 2f), Source("b", 1, 1, add: 1f))["reach"].Value, 0.0001f);
    }

    /// <summary>What she wears is a group before the upgrades, so an upgrade multiplies the plus of a worn thing too, and never the other way around.</summary>
    [Fact]
    public void AnEarlierGroupIsDoneBeforeTheNextOneBegins()
    {
        Assert.Equal(7f, Count(Source("worn", 0, 1, times: 2f), Source("upgrade", 1, 3, add: 1f))["reach"].Value, 0.0001f);
    }

    [Fact]
    public void TheOrderInWhichTheyAreNamedMakesNoDifference()
    {
        NumberSource[] sources =
            [Source("a", 1, 2, times: 1.13f), Source("b", 1, 1, add: 0.37f), Source("c", 0, 3, times: 0.91f), Source("d", 1, 3, times: 1.07f), Source("e", 0, 1, add: 0.11f)];
        NumberResult expected = Count(sources)["reach"];

        for (int turn = 1; turn < sources.Length; turn++)
        {
            NumberResult turned = Count([.. sources.Skip(turn), .. sources.Take(turn)])["reach"];
            Assert.Equal(expected.Value, turned.Value);
            Assert.Equal(expected.Reasons, turned.Reasons);
        }

        Assert.Equal(expected.Value, Count([.. sources.Reverse()])["reach"].Value);
    }

    [Theory]
    [InlineData(100f, 10f)]
    [InlineData(-100f, 1f)]
    public void ANumberStaysWithinItsLimitAndSaysSo(float add, float value)
    {
        NumberResult reach = Count(Source("much", 1, 1, add: add))["reach"];
        Assert.Equal(value, reach.Value);
        Assert.Equal(["much", NumberReason.Limit], reach.Reasons.Select(reason => reason.Source));
    }

    /// <summary>The reasons lead from the start to the value without a gap.</summary>
    [Fact]
    public void TheReasonsLeadFromTheStartToTheValue()
    {
        NumberResult reach = Count(Source("a", 1, 2, times: 1.5f), Source("b", 1, 1, add: 1f), Source("c", 0, 1, add: 5f))["reach"];
        float at = reach.Start;

        foreach (NumberReason reason in reach.Reasons)
        {
            Assert.Equal(at, reason.Before);
            at = reason.After;
        }

        Assert.Equal(reach.Value, at);
    }

    [Theory]
    [InlineData(1f, 2f, 3f)]
    [InlineData(4f, 2f, 3f)]
    [InlineData(2f, 3f, 1f)]
    public void ALimitThatCannotBeIsAMistake(float start, float least, float most)
    {
        Assert.NotNull(new NumberSettings { Start = start, Least = least, Most = most }.FindMistake());
        Assert.Null(Settings["reach"].FindMistake());
    }

    private static IReadOnlyDictionary<string, NumberResult> Count(params NumberSource[] sources)
    {
        return NumberCounter.Count(Settings, sources);
    }

    private static NumberSource Source(string name, int group, int count, float? add = null, float? times = null)
    {
        return new NumberSource(name, group, count, [new NumberChange { Number = "reach", Add = add, Times = times }]);
    }
}
