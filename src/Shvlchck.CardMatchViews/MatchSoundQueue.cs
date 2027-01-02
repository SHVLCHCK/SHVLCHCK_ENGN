// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;

namespace Shvlchck.CardMatchViews;

/// <summary>Chooses the sounds of what happens in one match, and plays each one in the step in which its effect begins.</summary>
internal sealed class MatchSoundQueue(MatchSounds sounds, MatchConditions conditions, MatchPlaceFinder places)
{
    private readonly List<WaitingSound> waiting = [];

    /// <summary>A sound that begins in this step or a little later.</summary>
    private readonly record struct WaitingSound(MatchSoundUse Use, string? Group, float Pan, float Seconds);

    /// <summary>Adds the sounds of something that is about to be shown.</summary>
    /// <param name="beat">What the file says about it, or null for nothing.</param>
    /// <param name="happened">What happened.</param>
    /// <param name="shard">The shard that it is about, or null.</param>
    /// <param name="delay">How long the sounds wait besides what the file says, in seconds.</param>
    public void Add(MatchBeat? beat, in MatchEvent happened, int? shard, float delay)
    {
        for (int index = 0; index < (beat?.Plays?.Count ?? 0); index++)
        {
            MatchSoundUse use = beat!.Plays![index];

            if (conditions.Fit(use, happened))
            {
                waiting.Add(new WaitingSound(use, MatchConditions.FindGroup(use, happened), FindPan(use, happened, shard), (use.Wait ?? 0f) + delay));
            }
        }
    }

    /// <summary>Plays at once what has to be heard of something that the player skips.</summary>
    public void PlaySkipped(MatchBeat? beat, in MatchEvent happened)
    {
        for (int index = 0; index < (beat?.Plays?.Count ?? 0); index++)
        {
            MatchSoundUse use = beat!.Plays![index];

            if (use.EvenWhenSkipped == true && conditions.Fit(use, happened))
            {
                sounds.Play(use.Sound, MatchConditions.FindGroup(use, happened), use.Volume ?? 1f, FindPan(use, happened, shard: null));
            }
        }
    }

    /// <summary>Plays what has waited long enough.</summary>
    /// <param name="stepSeconds">How long one step is.</param>
    /// <param name="speed">How many times as fast the match is shown at the moment.</param>
    public void Step(float stepSeconds, float speed)
    {
        sounds.Step(stepSeconds);
        int kept = 0;

        for (int index = 0; index < waiting.Count; index++)
        {
            WaitingSound sound = waiting[index] with { Seconds = waiting[index].Seconds - (stepSeconds * speed) };

            if (sound.Seconds > 0f)
            {
                waiting[kept] = sound;
                kept++;
            }
            else
            {
                Play(sound);
            }
        }

        waiting.RemoveRange(kept, waiting.Count - kept);
    }

    /// <summary>Forgets the sounds that wait.</summary>
    /// <param name="isHeard">Whether those are played now that the file wants even when they are skipped.</param>
    public void Clear(bool isHeard)
    {
        foreach (WaitingSound sound in waiting)
        {
            if (isHeard && sound.Use.EvenWhenSkipped == true)
            {
                Play(sound);
            }
        }

        waiting.Clear();
    }

    private void Play(in WaitingSound sound)
    {
        sounds.Play(sound.Use.Sound, sound.Group, sound.Use.Volume ?? 1f, sound.Pan);
    }

    private float FindPan(MatchSoundUse use, in MatchEvent happened, int? shard)
    {
        return use.At is MatchEffectPlace at && places.Find(at, happened, shard) is { } place ? sounds.FindPan(place.X - places.FindMiddle().X) : 0f;
    }
}
