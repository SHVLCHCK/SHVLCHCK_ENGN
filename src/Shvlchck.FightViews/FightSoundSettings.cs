// 270101_code
// 261230_documentation
using Shvlchck.Core;

namespace Shvlchck.FightViews;

/// <summary>The files of the sounds of a fight, for data files.</summary>
public sealed record FightSoundSettings
{
    /// <summary>Gets the sounds when a move begins, by the name of the move.</summary>
    [DataValue("When a move begins, by the name of the move. A move without one is silent.")]
    public required IReadOnlyDictionary<string, string> Moves { get; init; }

    /// <summary>Gets the sound when an enemy is hit.</summary>
    [DataValue("When an enemy is hit. Many hits at the same moment are one sound.", FileExtension = ".wav")]
    public required string EnemyHit { get; init; }

    /// <summary>Gets the sound when an enemy is driven off.</summary>
    [DataValue("When an enemy is driven off.", FileExtension = ".wav")]
    public required string EnemyDrivenOff { get; init; }

    /// <summary>Gets the sound when the hero is hit.</summary>
    [DataValue("When the hero is hit.", FileExtension = ".wav")]
    public required string HeroHit { get; init; }

    /// <summary>Gets the sound when the hero is driven off.</summary>
    [DataValue("When the hero is driven off.", FileExtension = ".wav")]
    public required string HeroDrivenOff { get; init; }

    /// <summary>Gets the sound when somebody sends off a shot.</summary>
    [DataValue("When somebody sends off a shot.", FileExtension = ".wav")]
    public required string ShotFired { get; init; }

    /// <summary>Gets the sound when a swing sweeps a shot away.</summary>
    [DataValue("When a swing sweeps a shot away.", FileExtension = ".wav")]
    public required string ShotSweptAway { get; init; }

    /// <summary>Gets how much higher or lower each sound is by chance.</summary>
    [DataValue("How much higher or lower each of them is by chance, so that they never sound the same.", Minimum = 0, Maximum = 0.5)]
    public required float PitchRange { get; init; }
}
