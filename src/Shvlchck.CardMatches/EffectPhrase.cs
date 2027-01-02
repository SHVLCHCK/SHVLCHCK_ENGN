// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>One of the texts in <see cref="EffectWords"/>, and the names in braces that it can have.</summary>
internal sealed record EffectPhrase(string Name, Func<EffectWords, CountedText?> Find, params string[] Values)
{
    public const string Amount = "amount";
    public const string Target = "target";

    public static EffectPhrase Damage { get; } = new("damage", words => words.Damage, Amount, Target);

    public static EffectPhrase DamageThatHeals { get; } = new("damageThatHeals", words => words.DamageThatHeals, Amount, Target);

    public static EffectPhrase Heal { get; } = new("heal", words => words.Heal, Amount, Target);

    public static EffectPhrase Strengthen { get; } = new("strengthen", words => words.Strengthen, Target, "attack", "health");

    public static EffectPhrase StrengthenThisTurn { get; } = new("strengthenThisTurn", words => words.StrengthenThisTurn, Target, "attack", "health");

    public static EffectPhrase StrengthenAlways { get; } = new("strengthenAlways", words => words.StrengthenAlways, Target, "attack", "health");

    public static EffectPhrase GiveKeyword { get; } = new("giveKeyword", words => words.GiveKeyword, Target, "keyword");

    public static EffectPhrase GiveKeywordThisTurn { get; } = new("giveKeywordThisTurn", words => words.GiveKeywordThisTurn, Target, "keyword");

    public static EffectPhrase GiveKeywordAlways { get; } = new("giveKeywordAlways", words => words.GiveKeywordAlways, Target, "keyword");

    public static EffectPhrase Destroy { get; } = new("destroy", words => words.Destroy, Target);

    public static EffectPhrase Sacrifice { get; } = new("sacrifice", words => words.Sacrifice, Target);

    public static EffectPhrase ReturnToHand { get; } = new("returnToHand", words => words.ReturnToHand, Target);

    public static EffectPhrase Exhaust { get; } = new("exhaust", words => words.Exhaust, Target);

    public static EffectPhrase Freeze { get; } = new("freeze", words => words.Freeze, Target);

    public static EffectPhrase LeaveFight { get; } = new("leaveFight", words => words.LeaveFight, Target);

    public static EffectPhrase TakeOver { get; } = new("takeOver", words => words.TakeOver, Target);

    public static EffectPhrase Copy { get; } = new("copy", words => words.Copy, Target);

    public static EffectPhrase Fight { get; } = new("fight", words => words.Fight, Target);

    public static EffectPhrase MakeTokens { get; } = new("makeTokens", words => words.MakeTokens, Amount, "token");

    public static EffectPhrase OtherGetsTokens { get; } = new("otherGetsTokens", words => words.OtherGetsTokens, Amount, "token");

    public static EffectPhrase Draw { get; } = new("draw", words => words.Draw, Amount);

    public static EffectPhrase OtherDraws { get; } = new("otherDraws", words => words.OtherDraws, Amount);

    public static EffectPhrase Discard { get; } = new("discard", words => words.Discard, Amount);

    public static EffectPhrase OtherDiscards { get; } = new("otherDiscards", words => words.OtherDiscards, Amount);

    public static EffectPhrase PutAwayFromDeck { get; } = new("putAwayFromDeck", words => words.PutAwayFromDeck, Amount);

    public static EffectPhrase OtherPutsAway { get; } = new("otherPutsAway", words => words.OtherPutsAway, Amount);

    public static EffectPhrase FindInDeck { get; } = new("findInDeck", words => words.FindInDeck, "cards");

    public static EffectPhrase BringBackToHand { get; } = new("bringBackToHand", words => words.BringBackToHand, "cards");

    public static EffectPhrase BringBackToTable { get; } = new("bringBackToTable", words => words.BringBackToTable, "cards");

    public static EffectPhrase AddExtraShards { get; } = new("addExtraShards", words => words.AddExtraShards, Amount);

    public static EffectPhrase AddShardsFromDeck { get; } = new("addShardsFromDeck", words => words.AddShardsFromDeck, Amount);

    public static EffectPhrase CostLess { get; } = new("costLess", words => words.CostLess, Amount, "cards");

    public static EffectPhrase CostMore { get; } = new("costMore", words => words.CostMore, Amount, "cards");

    public static EffectPhrase OtherCostLess { get; } = new("otherCostLess", words => words.OtherCostLess, Amount, "cards");

    public static EffectPhrase OtherCostMore { get; } = new("otherCostMore", words => words.OtherCostMore, Amount, "cards");

    /// <summary>All of them, for the check.</summary>
    public static IReadOnlyList<EffectPhrase> All { get; } =
    [
        Damage,
        DamageThatHeals,
        Heal,
        Strengthen,
        StrengthenThisTurn,
        StrengthenAlways,
        GiveKeyword,
        GiveKeywordThisTurn,
        GiveKeywordAlways,
        Destroy,
        Sacrifice,
        ReturnToHand,
        Exhaust,
        Freeze,
        LeaveFight,
        TakeOver,
        Copy,
        Fight,
        MakeTokens,
        OtherGetsTokens,
        Draw,
        OtherDraws,
        Discard,
        OtherDiscards,
        PutAwayFromDeck,
        OtherPutsAway,
        FindInDeck,
        BringBackToHand,
        BringBackToTable,
        AddExtraShards,
        AddShardsFromDeck,
        CostLess,
        CostMore,
        OtherCostLess,
        OtherCostMore,
    ];
}
