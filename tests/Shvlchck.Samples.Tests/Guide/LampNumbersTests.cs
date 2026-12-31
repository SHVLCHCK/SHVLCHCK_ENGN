// 261231_code
// 261231_documentation
using Shvlchck.Numbers;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about numbers and upgrades.</summary>
public sealed class LampNumbersTests
{
    [Fact]
    public void AWornThingCountsBeforeTheUpgradesAndEveryReasonHasItsName()
    {
        NumberResult light = LampNumbers.CountLight(new Dictionary<string, int> { ["wider wick"] = 1 }, wearsHeadLamp: true);

        Assert.Equal(9f, light.Value);
        Assert.Equal([("head lamp", 4f, 6f), ("wider wick", 6f, 9f)], light.Reasons.Select(reason => (reason.Source, reason.Before, reason.After)));
    }

    [Fact]
    public void NothingIsOfferedThatWouldNotHelp()
    {
        Dictionary<string, int> owned = new() { ["wider wick"] = 2 };

        Assert.Equal(["larger tank"], LampNumbers.Offers.Choose(owned, count: 3, seed: 7));
        NumberStep step = Assert.Single(LampNumbers.Offers.FindSteps("larger tank", owned));
        Assert.Equal((60f, 90f), (step.Before, step.After));
    }
}
