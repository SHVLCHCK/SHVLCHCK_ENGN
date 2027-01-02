// 270102_code
// 270102_documentation
using System.Text.Json.Serialization;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.CardMatchViews;

/// <summary>
/// The contents of a file that says which effects and sounds belong to what happens in a match with cards, such as <c>match-effects.json</c>.
/// </summary>
/// <remarks>
/// The format is <c>schemas/match-effects.schema.json</c>. Read it with <see cref="MatchEffects.Load"/>, which also finds names that do not exist. The
/// <c>check</c> command finds the same mistakes.
/// </remarks>
public sealed record MatchEffectsFile
{
    /// <summary>Gets the format, for reading the file and making its schema.</summary>
    public static DataFormat<MatchEffectsFile> Format { get; } = new(
        "match-effects",
        version: 1,
        "Which effects and sounds belong to what happens in a match with cards, how long each thing is shown, and what is different for each group of cards.",
        CardMatchViewsJson.Default.MatchEffectsFile);

    /// <summary>Gets the file with the faces of the cards, whose groups have the colors.</summary>
    [DataValue("The file with the faces of the cards. Its groups have the colors for 'colors', and its groups and grades are the ones of the game.", FileExtension = ".json")]
    public required string CardFaces { get; init; }

    /// <summary>Gets which color of a group each color of an effect becomes.</summary>
    [DataValue(
        "Which color of the group of a card each color of an effect becomes. First the name of the color in the effects, then the name in the groups "
            + "of 'cardFaces'. Colors of an effect that are not here stay as they are.")]
    public required IReadOnlyDictionary<string, string> Colors { get; init; }

    /// <summary>Gets the group for cards without one, and for things that are no cards.</summary>
    [DataValue("The group of 'cardFaces' for cards without a group, and for what is no card, such as the beginning of a turn.")]
    public required string UsualGroup { get; init; }

    /// <summary>Gets how fast everything is shown.</summary>
    [DataValue("How fast everything is shown, and what becomes quicker when much happens.")]
    public required MatchPace Pace { get; init; }

    /// <summary>Gets how cards move while they act.</summary>
    [DataValue("How cards move while they attack, land and are hit.")]
    public required CardActSettings Movement { get; init; }

    /// <summary>Gets the effects by names of the game's own.</summary>
    [DataValue("The effects, by names of your own.")]
    public required IReadOnlyDictionary<string, MatchEffectEntry> Effects { get; init; }

    /// <summary>Gets what is shown for each kind of event.</summary>
    [DataValue(
        "What is shown when something happens. The names are the kinds of events of a match, such as cardDamaged, and shardSpent and shardReady for "
            + "single shards. What is missing is not shown and takes no time.")]
    public required IReadOnlyDictionary<string, MatchBeat> Events { get; init; }

    /// <summary>Gets what is shown when a keyword does something.</summary>
    [DataValue("What is shown when a keyword does something, by the names of the keywords in the rules. Keywords that only hold something never do.")]
    public IReadOnlyDictionary<string, MatchBeat>? Keywords { get; init; }

    /// <summary>Gets the sounds, or null for a match without any.</summary>
    [DataValue("The sounds of a match. Left out, a match is silent.")]
    public MatchSoundSettings? Sounds { get; init; }
}

/// <summary>How fast a match is shown.</summary>
public sealed record MatchPace
{
    /// <summary>Gets how many events must wait until everything becomes quicker.</summary>
    [DataValue("When more events than this wait to be shown, everything becomes quicker, so that nobody has to watch a long turn.", Minimum = 0, Maximum = 1000)]
    public required int HurryFrom { get; init; }

    /// <summary>Gets how much quicker it becomes at most.</summary>
    [DataValue("How many times as fast it becomes at most.", Minimum = 1, Maximum = 20)]
    public required float MostSpeed { get; init; }

    /// <summary>Gets how far a card that attacks steps forward, in units.</summary>
    [DataValue("How far a card that attacks steps toward the other side until it is its turn, in units.", Minimum = 0, Maximum = 100)]
    public required float AttackStep { get; init; }

    /// <summary>Gets how far before an attacker its blocker stands, in units.</summary>
    [DataValue("How far in front of the middle of an attacker its blocker stands, in units.", Minimum = 0, Maximum = 100)]
    public required float BlockGap { get; init; }

    /// <summary>Gets how far beside each other several blockers of one attacker stand, in units.</summary>
    [DataValue("How far beside each other several blockers of the same attacker stand, in units.", Minimum = 0, Maximum = 100)]
    public required float BlockSpacing { get; init; }
}

/// <summary>An effect with what is different in it for each group of cards.</summary>
public sealed record MatchEffectEntry
{
    /// <summary>Gets the file of the effect.</summary>
    [DataValue("The file of the effect.", FileExtension = ".json")]
    public required string File { get; init; }

    /// <summary>Gets what is different for the cards of a group.</summary>
    [DataValue("What is different for the cards of a group, by the names of the groups. The colors of 'colors' change without this.")]
    public IReadOnlyDictionary<string, MatchEffectOfGroup>? Groups { get; init; }
}

/// <summary>What is different in an effect for one group of cards.</summary>
public sealed record MatchEffectOfGroup
{
    /// <summary>Gets another file for this group, or null.</summary>
    [DataValue("Another effect for this group, when values are not enough. Left out, it is the same one.", FileExtension = ".json")]
    public string? File { get; init; }

    /// <summary>Gets values that are different, or null.</summary>
    [DataValue("Values of the effect that are different for this group.")]
    public EffectVariant? Changes { get; init; }
}

/// <summary>What is shown when something happens, and how long it takes.</summary>
public sealed record MatchBeat
{
    /// <summary>Gets how long it takes until the next thing is shown, in seconds.</summary>
    [DataValue("How long it takes until the next thing is shown, in seconds. The effects go on meanwhile. Left out, both come at the same moment.", Minimum = 0, Maximum = 10)]
    public float? Seconds { get; init; }

    /// <summary>Gets the same when the next thing is of the same kind, or null for no difference.</summary>
    [DataValue("The same when another event of the same kind comes next, such as for several cards that are destroyed. Left out, it is 'seconds'.", Minimum = 0, Maximum = 10)]
    public float? SecondsToSame { get; init; }

    /// <summary>Gets the effects that begin.</summary>
    [DataValue("The effects that begin. Each one whose conditions fit is shown.")]
    public IReadOnlyList<MatchEffectUse>? Shows { get; init; }

    /// <summary>Gets the sounds that begin.</summary>
    [DataValue("The sounds that begin. Each one whose conditions fit is played.")]
    public IReadOnlyList<MatchSoundUse>? Plays { get; init; }
}

/// <summary>What has to be so for an effect or a sound of an event, when it begins, and whose group it has.</summary>
public abstract record MatchUse
{
    private protected MatchUse()
    {
    }

    /// <summary>Gets how long it waits until it begins, or null.</summary>
    [DataValue("How long it waits until it begins, in seconds, such as until a card lands.", Minimum = 0, Maximum = 10)]
    public float? Wait { get; init; }

    /// <summary>Gets whose group it has, or null for the card itself.</summary>
    [DataValue("Whose group changes it: the card itself, or the other one, such as the one that hits. Left out, it is the card.")]
    public MatchEffectGroup? GroupOf { get; init; }

    /// <summary>Gets for which side it is, or null for both.</summary>
    [DataValue("Only when it is about this side: the own one, the other one, or nobody, such as at the end of a match without a winner.")]
    public MatchEffectSide? Side { get; init; }

    /// <summary>Gets for which kinds of cards it is, or null for all.</summary>
    [DataValue("Only for cards of these kinds from the rules.")]
    public IReadOnlyList<string>? Kinds { get; init; }

    /// <summary>Gets for which grades of cards it is, or null for all.</summary>
    [DataValue("Only for cards of these grades from 'cardFaces', such as rare ones.")]
    public IReadOnlyList<string>? Grades { get; init; }

    /// <summary>Gets whether it is for cards that do not come from a deck, or null for all.</summary>
    [DataValue("True only for tokens and copies, and false only for cards from a deck.")]
    public bool? Tokens { get; init; }

    /// <summary>Gets whether it is for damage from a fight, or null for all.</summary>
    [DataValue("True only for damage from a card that attacks or blocks, and false only for what an ability does.")]
    public bool? InFight { get; init; }

    /// <summary>Gets how much it has to be at least, or null.</summary>
    [DataValue("Only when it is at least this much, such as for a hard hit.", Minimum = -1000, Maximum = 1000)]
    public int? Least { get; init; }

    /// <summary>Gets how much it may be at most, or null.</summary>
    [DataValue("Only when it is at most this much.", Minimum = -1000, Maximum = 1000)]
    public int? Most { get; init; }

    /// <summary>Gets whether it is for calm pictures, or null for both.</summary>
    [DataValue("True only for players who chose calm pictures, and false only for the others.")]
    public bool? Calm { get; init; }
}

/// <summary>An effect with its place, and with what has to be so for it.</summary>
public sealed record MatchEffectUse : MatchUse
{
    /// <summary>Gets the name of the effect.</summary>
    [DataValue("The name of an effect from 'effects'.")]
    public required string Effect { get; init; }

    /// <summary>Gets where it is.</summary>
    [DataValue("Where it is. Nothing is shown when there is no such place.")]
    public required MatchEffectPlace At { get; init; }

    /// <summary>Gets where it flies or reaches, or null.</summary>
    [DataValue("Where it flies to in 'flySeconds', or up to where it reaches without them, such as a beam. Nothing is shown when there is no such place.")]
    public MatchEffectPlace? To { get; init; }

    /// <summary>Gets how long it flies, or null.</summary>
    [DataValue(
        "How long it takes from 'at' to 'to', in seconds. An effect that goes on until something ends it, such as a tail of light, needs this, and is over "
            + "when it arrives.",
        Minimum = 0.02,
        Maximum = 10)]
    public float? FlySeconds { get; init; }

    /// <summary>Gets what its words say, or null for what is in the file of the effect.</summary>
    [DataValue("What the words of the effect say. Left out, they say what is in its file.")]
    public MatchEffectWord? Says { get; init; }

    /// <summary>Gets whether the effect acts on the whole card, so that it can burn or break.</summary>
    [DataValue(
        "True when the 'look' and 'pieces' of the effect act on the whole card, so that it can burn, break or appear. Until the effect is over, the "
            + "card itself is not seen.")]
    public bool? ActsOnCard { get; init; }

    /// <summary>Gets how large the card becomes on its way, or null.</summary>
    [DataValue("How many times as large the card becomes on its way, together with 'actsOnCard' and 'flySeconds'. Left out, it stays as it is.", Minimum = 0.1, Maximum = 10)]
    public float? Grows { get; init; }

    /// <summary>Gets how much larger the effect is, or null.</summary>
    [DataValue("How many times as large the effect is.", Minimum = 0.1, Maximum = 10)]
    public float? Size { get; init; }
}

/// <summary>Where an effect of a match is.</summary>
[JsonConverter(typeof(DataEnumConverter<MatchEffectPlace>))]
public enum MatchEffectPlace
{
    /// <summary>At the card of the event. A card that is used up, such as a spell, is in the middle of the table.</summary>
    Card,

    /// <summary>At the other card of the event, such as the one that hits.</summary>
    Other,

    /// <summary>At the target that was chosen for an ability: a card or a player.</summary>
    Target,

    /// <summary>At the player of the side of the event.</summary>
    Player,

    /// <summary>At the other player.</summary>
    OtherPlayer,

    /// <summary>At the deck of the side.</summary>
    Deck,

    /// <summary>At the hand of the side.</summary>
    Hand,

    /// <summary>At the graveyard of the side.</summary>
    Graveyard,

    /// <summary>At one shard of the side: the one that was used or became ready, or else the newest.</summary>
    Shard,

    /// <summary>In the middle of the table.</summary>
    Middle,
}

/// <summary>Whose group an effect or a sound has.</summary>
[JsonConverter(typeof(DataEnumConverter<MatchEffectGroup>))]
public enum MatchEffectGroup
{
    /// <summary>The group of the card of the event.</summary>
    Card,

    /// <summary>The group of the other card, such as the one that deals the damage.</summary>
    Other,
}

/// <summary>What the words of an effect say.</summary>
[JsonConverter(typeof(DataEnumConverter<MatchEffectWord>))]
public enum MatchEffectWord
{
    /// <summary>How much it was, such as 3.</summary>
    Amount,

    /// <summary>How much it was with a minus, such as -3.</summary>
    Loss,

    /// <summary>How much it was with a plus, such as +3.</summary>
    Gain,

    /// <summary>How the attack and the health changed, such as +1/+2.</summary>
    Numbers,

    /// <summary>The name of the keyword from the rules.</summary>
    Keyword,
}

/// <summary>About which side something has to be, as the player sees it.</summary>
[JsonConverter(typeof(DataEnumConverter<MatchEffectSide>))]
public enum MatchEffectSide
{
    /// <summary>The side that looks.</summary>
    Own,

    /// <summary>The side against which it plays.</summary>
    Other,

    /// <summary>No side.</summary>
    Nobody,
}
