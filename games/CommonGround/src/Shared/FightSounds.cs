// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>The sounds of a fight.</summary>
internal sealed record FightSoundsLook
{
    [DataValue("When a move begins, by the name of the move. A move without one is silent.")]
    public required IReadOnlyDictionary<string, string> Moves { get; init; }

    [DataValue("When an enemy is hit. Many hits at the same moment are one sound.", FileExtension = ".wav")]
    public required string EnemyHit { get; init; }

    [DataValue("When an enemy is driven off.", FileExtension = ".wav")]
    public required string EnemyDrivenOff { get; init; }

    [DataValue("When the heroine is hit.", FileExtension = ".wav")]
    public required string HeroineHit { get; init; }

    [DataValue("When she is driven off.", FileExtension = ".wav")]
    public required string HeroineDrivenOff { get; init; }

    [DataValue("When somebody sends off a shot.", FileExtension = ".wav")]
    public required string ShotFired { get; init; }

    [DataValue("When a swing sweeps a shot away.", FileExtension = ".wav")]
    public required string ShotSweptAway { get; init; }

    [DataValue("How much higher or lower each of them is by chance, so that they never sound the same.", Minimum = 0, Maximum = 0.5)]
    public required float PitchRange { get; init; }
}

/// <summary>Plays the sounds of a fight.</summary>
internal sealed class FightSounds
{
    private readonly SoundMixer mixer;
    private readonly float pitchRange;

    /// <summary>These are not the random numbers of the rules, so that a sound never changes a fight.</summary>
    private readonly RandomNumbers pitches = new(seed: 1);

    private readonly Dictionary<string, Sound> soundsOfMoves;
    private readonly Sound enemyHit;
    private readonly Sound enemyDrivenOff;
    private readonly Sound heroineHit;
    private readonly Sound heroineDrivenOff;
    private readonly Sound shotFired;
    private readonly Sound shotSweptAway;

    /// <summary>What was heard already in this step.</summary>
    private readonly HashSet<Sound> heard = [];

    public FightSounds(CornerTools tools, FightSoundsLook look)
    {
        mixer = tools.Mixer;
        pitchRange = look.PitchRange;
        soundsOfMoves = look.Moves.ToDictionary(sound => sound.Key, sound => Sound.Load(tools.Data, sound.Value));
        enemyHit = Sound.Load(tools.Data, look.EnemyHit);
        enemyDrivenOff = Sound.Load(tools.Data, look.EnemyDrivenOff);
        heroineHit = Sound.Load(tools.Data, look.HeroineHit);
        heroineDrivenOff = Sound.Load(tools.Data, look.HeroineDrivenOff);
        shotFired = Sound.Load(tools.Data, look.ShotFired);
        shotSweptAway = Sound.Load(tools.Data, look.ShotSweptAway);
    }

    /// <summary>Plays each sound of an event at most once in a step. Twenty rats that are hit at once would only be too loud.</summary>
    /// <param name="fight">The fight.</param>
    /// <param name="heroine">Whose hits sound different.</param>
    public void Play(Fight fight, Fighter heroine)
    {
        heard.Clear();

        foreach (FightEvent happened in fight.Events)
        {
            if (happened.Kind == FightEventKind.MoveBegan && soundsOfMoves.TryGetValue(happened.Move!, out Sound? soundOfMove))
            {
                Play(soundOfMove);
            }

            if (FindSound(happened, heroine) is Sound sound && heard.Add(sound))
            {
                Play(sound);
            }
        }
    }

    private Sound? FindSound(in FightEvent happened, Fighter heroine)
    {
        bool isHeroine = happened.Fighter == heroine;
        return happened.Kind switch
        {
            FightEventKind.Hit => isHeroine ? heroineHit : enemyHit,
            FightEventKind.Beaten => isHeroine ? heroineDrivenOff : enemyDrivenOff,
            FightEventKind.ShotFired => shotFired,
            FightEventKind.ShotSweptAway => shotSweptAway,
            _ => null,
        };
    }

    private void Play(Sound sound)
    {
        mixer.PlayEffect(sound, pitch: 1f + pitches.NextFloat(-pitchRange, pitchRange));
    }
}
