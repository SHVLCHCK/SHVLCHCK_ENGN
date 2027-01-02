// 270102_code
// 270102_documentation
using Shvlchck.Core;

namespace Shvlchck.CardMatchViews;

/// <summary>The sounds of a match, and how many of them are heard at once.</summary>
public sealed record MatchSoundSettings
{
    /// <summary>Gets how many sounds of the match are heard at once at most.</summary>
    [DataValue(
        "How many sounds of the match are heard at once at most. When all places are taken, a more important sound ends the oldest one of the least "
            + "important, and any other sound is left out.",
        Minimum = 1,
        Maximum = 32)]
    public required int Most { get; init; }

    /// <summary>Gets how long the same sound is not heard again, in seconds.</summary>
    [DataValue(
        "How long the same sound is not heard again, in seconds, such as when one spell hits five cards. The sounds of two groups of cards are not the same.",
        Minimum = 0,
        Maximum = 2)]
    public required float SecondsToSame { get; init; }

    /// <summary>Gets how far to one side a sound is heard for each unit that it is beside the middle of the table.</summary>
    [DataValue(
        "How far to the left or right a sound is heard for each unit that it is beside the middle of the table. 0 is always in the middle, and with 0.1 a "
            + "sound is heard only from one side when it is 10 units beside it.",
        Minimum = 0,
        Maximum = 1)]
    public required float PanPerUnit { get; init; }

    /// <summary>Gets the sounds by names of the game's own.</summary>
    [DataValue("The sounds, by names of your own.")]
    public required IReadOnlyDictionary<string, MatchSoundEntry> Named { get; init; }
}

/// <summary>A sound with what is different in it for each group of cards.</summary>
public sealed record MatchSoundEntry
{
    /// <summary>Gets the files. With several, one is chosen each time.</summary>
    [DataValue("The files with the sound. With several, one of them is chosen each time, and never the same one twice in a row.", FileExtension = ".wav")]
    public required IReadOnlyList<string> Files { get; init; }

    /// <summary>Gets other files for the cards of a group.</summary>
    [DataValue("Other files for the cards of a group, by the names of the groups.", FileExtension = ".wav")]
    public IReadOnlyDictionary<string, IReadOnlyList<string>>? Groups { get; init; }

    /// <summary>Gets how loud it is, or null for 1.</summary>
    [DataValue("How loud it is, from 0 to 1. Left out, it is 1.", Minimum = 0, Maximum = 1)]
    public float? Volume { get; init; }

    /// <summary>Gets how much higher or lower it can be each time, or null for not at all.</summary>
    [DataValue("How much higher or lower it can be each time, so that it does not tire. With 0.05 it is from 0.95 to 1.05 times as high.", Minimum = 0, Maximum = 0.5)]
    public float? PitchRange { get; init; }

    /// <summary>Gets how important it is, or null for 0.</summary>
    [DataValue("How important it is when too much happens at once. The higher number wins. Left out, it is 0.", Minimum = 0, Maximum = 100)]
    public int? Importance { get; init; }
}

/// <summary>A sound of an event, and what has to be so for it.</summary>
public sealed record MatchSoundUse : MatchUse
{
    /// <summary>Gets the name of the sound.</summary>
    [DataValue("The name of a sound from 'sounds'.")]
    public required string Sound { get; init; }

    /// <summary>Gets where it is heard, or null for the middle.</summary>
    [DataValue("Where it is heard. Left out, and also when there is no such place, it is in the middle.")]
    public MatchEffectPlace? At { get; init; }

    /// <summary>Gets how much quieter it is here, or null for not at all.</summary>
    [DataValue("How loud it is here, as a share of its own volume, such as 0.5 for a token. Left out, it is 1.", Minimum = 0, Maximum = 1)]
    public float? Volume { get; init; }

    /// <summary>Gets whether it is heard even when the player does not wait for the event.</summary>
    [DataValue(
        "True when it is heard even if the player goes on and does not wait until the event is shown, such as for the end of the match. Left out, it is not "
            + "heard then.")]
    public bool? EvenWhenSkipped { get; init; }
}
