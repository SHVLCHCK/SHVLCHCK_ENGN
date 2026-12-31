// 261231_code
// 261231_documentation
using Shvlchck.Numbers;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>How far a lamp shines, and what makes it shine farther.</summary>
internal static class LampNumbers
{
    private static readonly Dictionary<string, NumberSettings> Numbers = new()
    {
        ["light"] = new NumberSettings { Start = 4f, Least = 1f, Most = 12f },
        ["oil"] = new NumberSettings { Start = 60f, Least = 10f, Most = 300f },
    };

    private static readonly Dictionary<string, UpgradeSettings> Upgrades = new()
    {
        ["wider wick"] = new UpgradeSettings { Most = 2, Changes = [new NumberChange { Number = "light", Times = 1.5f }] },
        ["larger tank"] = new UpgradeSettings { Most = 3, Changes = [new NumberChange { Number = "oil", Add = 30f }] },
    };

    public static UpgradeOffers Offers { get; } = UpgradeOffers.Create(Numbers, Upgrades);

    public static NumberResult CountLight(IReadOnlyDictionary<string, int> owned, bool wearsHeadLamp)
    {
        // What is worn has an earlier group than the upgrades, so an upgrade also makes the head lamp better.
        NumberSource headLamp = new("head lamp", Group: 0, Count: 1, [new NumberChange { Number = "light", Add = 2f }]);
        return Offers.CountNumbers(owned, wearsHeadLamp ? [headLamp] : [])["light"];
    }
}
