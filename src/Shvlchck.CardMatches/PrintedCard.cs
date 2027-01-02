// 270101_code
// 270101_documentation
namespace Shvlchck.CardMatches;

/// <summary>What is printed on a card. It never changes. Several cards of a match can have the same.</summary>
public sealed class PrintedCard
{
    internal PrintedCard(string name, CardEntry entry, int number, int kindNumber, CardRulesFile rules)
    {
        Name = name;
        Title = entry.Title;
        Kind = entry.Kind;
        KindRules = rules.Kinds[entry.Kind];
        Group = entry.Group;
        Cost = entry.Cost ?? 0;
        Attack = entry.Attack ?? 0;
        Health = entry.Health ?? 0;
        Keywords = new KeywordSet([.. (entry.Keywords ?? []).Select(keyword => rules.Keywords![keyword])]);
        LocksShards = entry.LocksShards ?? 0;
        NeededShardsOfGroup = rules.Shards?.CostForEachOfGroup is int each && Group is not null ? (Cost + each - 1) / each : 0;
        IsToken = entry.IsToken ?? false;
        Number = number;
        KindNumber = kindNumber;
        Abilities = entry.Abilities ?? [];
    }

    /// <summary>Gets its name in the data, such as <c>gate-guard</c>.</summary>
    public string Name { get; }

    /// <summary>Gets the name that players see.</summary>
    public string Title { get; }

    /// <summary>Gets the name of its kind, such as <c>creature</c>.</summary>
    public string Kind { get; }

    /// <summary>Gets what holds for cards of its kind.</summary>
    public CardKindRules KindRules { get; }

    /// <summary>Gets the group that it belongs to, or null when it has none.</summary>
    public string? Group { get; }

    /// <summary>Gets what it costs.</summary>
    public int Cost { get; }

    /// <summary>Gets how much damage it deals, or 0 when it does not fight.</summary>
    public int Attack { get; }

    /// <summary>Gets how much damage destroys it, or 0 when it does not fight.</summary>
    public int Health { get; }

    /// <summary>Gets its keywords.</summary>
    public KeywordSet Keywords { get; }

    /// <summary>Gets how many shards of its player stay spent in their next turn after it was played.</summary>
    public int LocksShards { get; }

    /// <summary>
    /// Gets how many shards of its <see cref="Group"/> a player needs to play it, by <see cref="ShardRules.CostForEachOfGroup"/>. It is 0 when the
    /// group does not matter.
    /// </summary>
    public int NeededShardsOfGroup { get; }

    /// <summary>Gets whether it is a token, which cannot be in a deck.</summary>
    public bool IsToken { get; }

    /// <summary>Gets its abilities, in the order of the file. A choice to use one has its place in this list, from 0.</summary>
    public IReadOnlyList<CardAbility> Abilities { get; }

    /// <summary>All of its abilities, as a match needs them.</summary>
    internal PreparedAbility[] PreparedAbilities { get; private set; } = [];

    /// <summary>Those that always hold.</summary>
    internal PreparedAbility[] LastingAbilities { get; private set; } = [];

    /// <summary>The effect for which a player chooses a target when they play the card, or null.</summary>
    internal PreparedEffect? ChosenWhenPlayed { get; private set; }

    /// <summary>Its place in the catalog.</summary>
    internal int Number { get; }

    /// <summary>The place of its kind in the rules.</summary>
    internal int KindNumber { get; }

    /// <summary>An ability can name any other card, so this comes only when all cards are there.</summary>
    internal void Prepare(AbilityPreparer preparer)
    {
        PreparedAbilities = [.. Abilities.Select(preparer.Prepare)];
        LastingAbilities = [.. PreparedAbilities.Where(ability => ability.IsLasting)];
        ChosenWhenPlayed = Array.Find(PreparedAbilities, ability => ability.Moment == AbilityMoment.Played && ability.Chosen is not null)?.Chosen;
    }

    /// <summary>Gives its name in the data, for messages and tests.</summary>
    /// <returns>The name.</returns>
    public override string ToString()
    {
        return Name;
    }
}
