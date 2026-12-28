// 261227_code
// 261227_documentation
namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>
/// Sets a fact when other facts are right, for what no scene can say, such as "at least three of the five". It counts at once whenever a
/// fact is set.
/// </summary>
/// <param name="Sets">The fact that it sets.</param>
/// <param name="Reads">
/// All facts that <paramref name="IsFulfilled"/> asks for. The reader that tries every way remembers only facts that still matter, and this
/// is how it knows them.
/// </param>
/// <param name="IsFulfilled">Says whether the facts are right.</param>
internal sealed record StoryRule(string Sets, IReadOnlyList<string> Reads, Func<IReadOnlySet<string>, bool> IsFulfilled)
{
    private const string VillageHeardTheMother = "village-heard-the-mother";
    private const string ToldTheVillage = "told-the-village";
    private const string BadgerHeardItsMother = "badger-heard-its-mother";
    private const string FedTheBadger = "fed-the-badger";
    private const string ToldTheBadger = "told-the-badger";

    /// <summary>Of each jar, only one neighbor can have heard it.</summary>
    private static readonly string[] NeighborsOfThePromise = ["beekeeper-heard-the-promise", "grandmother-heard-the-promise"];
    private static readonly string[] NeighborsOfTheSecret = ["child-heard-the-secret", "baker-heard-the-secret"];

    /// <summary>
    /// The rules of the story, which decide the ending. When the village and the badger know, it is "Honey for water". When only the badger
    /// knows, it is "A good secret". Without the badger, it is "Deep water".
    /// </summary>
    public static IReadOnlyList<StoryRule> All { get; } =
    [
        new(
            "the-village-knows",
            [VillageHeardTheMother, ToldTheVillage, .. NeighborsOfThePromise, .. NeighborsOfTheSecret],
            DoesTheVillageKnow),
        new("the-badger-knows", [BadgerHeardItsMother, FedTheBadger, ToldTheBadger], DoesTheBadgerKnow),
    ];

    /// <summary>
    /// The village knows when everybody heard the badger's jar, or when two of these three happened: a neighbor heard the promise, a neighbor
    /// heard the child's secret, and she told everybody about the promise.
    /// </summary>
    private static bool DoesTheVillageKnow(IReadOnlySet<string> facts)
    {
        bool[] reasons =
        [
            NeighborsOfThePromise.Any(facts.Contains), NeighborsOfTheSecret.Any(facts.Contains), facts.Contains(ToldTheVillage),
        ];
        return facts.Contains(VillageHeardTheMother) || reasons.Count(isTrue => isTrue) >= 2;
    }

    /// <summary>
    /// The badger knows when it heard the voice of its mother, or when she went to tell it and had opened the window for it before. Otherwise it
    /// does not listen to her.
    /// </summary>
    private static bool DoesTheBadgerKnow(IReadOnlySet<string> facts)
    {
        return facts.Contains(BadgerHeardItsMother) || (facts.Contains(FedTheBadger) && facts.Contains(ToldTheBadger));
    }
}
