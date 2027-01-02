// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>One thing that holds as long as a card is on the table, for data files. There is a type for each.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = CardEffect.ActionName)]
[JsonDerivedType(typeof(LastingStrength), "strengthen")]
[JsonDerivedType(typeof(LastingKeyword), "giveKeyword")]
[JsonDerivedType(typeof(LastingCost), "changeCost")]
public abstract record LastingEffect
{
    private protected LastingEffect()
    {
    }
}

/// <summary>Cards on the table have another attack and health, for data files.</summary>
public sealed record LastingStrength : LastingEffect
{
    /// <summary>Gets how much the attack changes, or null for nothing.</summary>
    [DataValue("How much more attack they have. Below 0 it is less.", Minimum = -9999, Maximum = 9999)]
    public int? Attack { get; init; }

    /// <summary>Gets how much the health changes, or null for nothing.</summary>
    [DataValue("How much more health they have. Below 0 it is less.", Minimum = -9999, Maximum = 9999)]
    public int? Health { get; init; }

    /// <summary>Gets what is counted, or null.</summary>
    [DataValue("Both numbers count once for each of these, always as it is now. Leave it out for numbers that are always the same.")]
    public AbilityCount? ForEach { get; init; }

    /// <summary>Gets for which cards it holds.</summary>
    [DataValue("For which cards on the table it holds. Only cards that fight count.")]
    public required LastingTarget Target { get; init; }
}

/// <summary>Cards on the table have a keyword, for data files.</summary>
public sealed record LastingKeyword : LastingEffect
{
    /// <summary>Gets the name of the keyword.</summary>
    [DataValue("The keyword, with its name from 'keywords' in the rules.")]
    public required string Keyword { get; init; }

    /// <summary>Gets for which cards it holds.</summary>
    [DataValue("For which cards on the table it holds. Only cards that fight count.")]
    public required LastingTarget Target { get; init; }
}

/// <summary>Cards in a hand cost more or less, for data files.</summary>
public sealed record LastingCost : LastingEffect
{
    /// <summary>Gets how much the cost changes.</summary>
    [DataValue(
        "How many shards more they cost. Below 0 it is less, but a card that costs something always costs at least 1.", Minimum = -400, Maximum = 400)]
    public required int Amount { get; init; }

    /// <summary>Gets the names of the kinds for which it holds, or null for all.</summary>
    [DataValue("The kinds of cards for which it holds, with names from 'kinds' in the rules. Left out, it holds for all.")]
    public IReadOnlyList<string>? Kinds { get; init; }

    /// <summary>Gets for whose cards it holds.</summary>
    [DataValue("For whose cards it holds.")]
    public required AffectedPlayer Player { get; init; }
}
