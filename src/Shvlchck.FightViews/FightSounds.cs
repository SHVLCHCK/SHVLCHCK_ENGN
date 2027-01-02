// 270101_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Fights;

namespace Shvlchck.FightViews;

/// <summary>Plays the sounds of a fight. Call <see cref="Play(Fight, Fighter)"/> once in each step.</summary>
public sealed class FightSounds
{
    private readonly SoundMixer mixer;
    private readonly float pitchRange;

    /// <summary>These are not the random numbers of the rules, so that a sound never changes a fight.</summary>
    private readonly RandomNumbers pitches = new(seed: 1);

    private readonly Dictionary<string, Sound> soundsOfMoves;
    private readonly Sound enemyHit;
    private readonly Sound enemyDrivenOff;
    private readonly Sound heroHit;
    private readonly Sound heroDrivenOff;
    private readonly Sound shotFired;
    private readonly Sound shotSweptAway;

    /// <summary>What was heard already in this step.</summary>
    private readonly HashSet<Sound> heard = [];

    /// <summary>Loads the sounds.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">The files of the sounds.</param>
    /// <param name="mixer">What plays them.</param>
    /// <exception cref="ShvlchckException">Thrown when a sound is missing.</exception>
    public FightSounds(GameData data, FightSoundSettings look, SoundMixer mixer)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(mixer);

        this.mixer = mixer;
        pitchRange = look.PitchRange;
        soundsOfMoves = look.Moves.ToDictionary(sound => sound.Key, sound => Sound.Load(data, sound.Value));
        enemyHit = Sound.Load(data, look.EnemyHit);
        enemyDrivenOff = Sound.Load(data, look.EnemyDrivenOff);
        heroHit = Sound.Load(data, look.HeroHit);
        heroDrivenOff = Sound.Load(data, look.HeroDrivenOff);
        shotFired = Sound.Load(data, look.ShotFired);
        shotSweptAway = Sound.Load(data, look.ShotSweptAway);
    }

    /// <summary>Plays each sound of an event at most once in a step. Twenty rats that are hit at once would only be too loud.</summary>
    /// <param name="fight">The fight.</param>
    /// <param name="hero">Whose hits sound different.</param>
    public void Play(Fight fight, Fighter hero)
    {
        ArgumentNullException.ThrowIfNull(fight);

        heard.Clear();

        foreach (FightEvent happened in fight.Events)
        {
            if (happened.Kind == FightEventKind.MoveBegan && soundsOfMoves.TryGetValue(happened.Move!, out Sound? soundOfMove))
            {
                Play(soundOfMove);
            }

            if (FindSound(happened, hero) is Sound sound && heard.Add(sound))
            {
                Play(sound);
            }
        }
    }

    private Sound? FindSound(in FightEvent happened, Fighter hero)
    {
        bool isHero = happened.Fighter == hero;
        return happened.Kind switch
        {
            FightEventKind.Hit => isHero ? heroHit : enemyHit,
            FightEventKind.Beaten => isHero ? heroDrivenOff : enemyDrivenOff,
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
