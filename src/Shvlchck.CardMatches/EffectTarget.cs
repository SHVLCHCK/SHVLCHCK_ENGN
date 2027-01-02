// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.CardMatches;

/// <summary>Whom damage and healing can reach, for data files. Allies and enemies are only cards that fight.</summary>
[JsonConverter(typeof(DataEnumConverter<EffectTarget>))]
public enum EffectTarget
{
    /// <summary>The card with the ability.</summary>
    ThisCard,

    /// <summary>The player of the card.</summary>
    You,

    /// <summary>The other player.</summary>
    OtherPlayer,

    /// <summary>The ally that came, for <see cref="AbilityMoment.AllyEnters"/>.</summary>
    Newcomer,

    /// <summary>All own cards, also the one with the ability.</summary>
    AllAllies,

    /// <summary>All own cards but the one with the ability.</summary>
    OtherAllies,

    /// <summary>All cards of the other side.</summary>
    AllEnemies,

    /// <summary>All cards of both sides but the one with the ability.</summary>
    AllOthers,

    /// <summary>All cards of both sides.</summary>
    AllCards,

    /// <summary>A card of the other side that chance takes.</summary>
    RandomEnemy,

    /// <summary>An own card that chance takes, but not the one with the ability.</summary>
    RandomOtherAlly,

    /// <summary>Any card that fights, or a player.</summary>
    ChosenAnybody,

    /// <summary>A card of the other side, or the other player.</summary>
    ChosenEnemyOrPlayer,

    /// <summary>A card of the other side.</summary>
    ChosenEnemy,

    /// <summary>An own card.</summary>
    ChosenAlly,

    /// <summary>A card of any side.</summary>
    ChosenCard,

    /// <summary>A card of the other side that attacks, for reactions.</summary>
    ChosenAttacker,
}

/// <summary>To which cards on the table something happens, for data files. Allies and enemies are only cards that fight.</summary>
[JsonConverter(typeof(DataEnumConverter<CardTarget>))]
public enum CardTarget
{
    /// <summary>The card with the ability.</summary>
    ThisCard,

    /// <summary>The ally that came, for <see cref="AbilityMoment.AllyEnters"/>.</summary>
    Newcomer,

    /// <summary>All own cards, also the one with the ability.</summary>
    AllAllies,

    /// <summary>All own cards but the one with the ability.</summary>
    OtherAllies,

    /// <summary>All cards of the other side.</summary>
    AllEnemies,

    /// <summary>All cards of both sides but the one with the ability.</summary>
    AllOthers,

    /// <summary>All cards of both sides.</summary>
    AllCards,

    /// <summary>A card of the other side that chance takes.</summary>
    RandomEnemy,

    /// <summary>An own card that chance takes, but not the one with the ability.</summary>
    RandomOtherAlly,

    /// <summary>A card of the other side.</summary>
    ChosenEnemy,

    /// <summary>An own card.</summary>
    ChosenAlly,

    /// <summary>A card of any side.</summary>
    ChosenCard,

    /// <summary>A card of the other side that attacks, for reactions.</summary>
    ChosenAttacker,

    /// <summary>A card of the other side of certain kinds, which do not have to fight.</summary>
    ChosenEnemyOfKind,
}

/// <summary>For which cards on the table an ability always holds, for data files. Only cards that fight count.</summary>
[JsonConverter(typeof(DataEnumConverter<LastingTarget>))]
public enum LastingTarget
{
    /// <summary>The card with the ability.</summary>
    ThisCard,

    /// <summary>All own cards, also the one with the ability.</summary>
    AllAllies,

    /// <summary>All own cards but the one with the ability.</summary>
    OtherAllies,

    /// <summary>All cards of the other side.</summary>
    AllEnemies,

    /// <summary>All cards of both sides but the one with the ability.</summary>
    AllOthers,

    /// <summary>All cards of both sides.</summary>
    AllCards,
}

/// <summary>One of the two players, from the side of the card, for data files.</summary>
[JsonConverter(typeof(DataEnumConverter<AffectedPlayer>))]
public enum AffectedPlayer
{
    /// <summary>The player of the card.</summary>
    You,

    /// <summary>The other player.</summary>
    OtherPlayer,
}
