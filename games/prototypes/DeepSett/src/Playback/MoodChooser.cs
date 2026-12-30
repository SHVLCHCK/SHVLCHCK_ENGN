// 261226_code
// 261226_documentation
using Shvlchck.Games.DeepSett.Fighting;

namespace Shvlchck.Games.DeepSett.Playback;

/// <summary>Watches the hero and her enemies and says what the music should fit to. It never changes them.</summary>
/// <param name="secondsBeforeCalm">How long a fight must be over before the music gets calm again.</param>
/// <param name="stepsPerSecond">How many steps make one second.</param>
internal sealed class MoodChooser(float secondsBeforeCalm, int stepsPerSecond)
{
    private readonly int stepsBeforeCalm = (int)MathF.Round(secondsBeforeCalm * stepsPerSecond);

    /// <summary>Counts down while nobody is after her.</summary>
    private int stepsUntilCalm;

    public MusicMood Mood { get; private set; }

    /// <summary>Gets calm at once, because the hero is somewhere else or begins again.</summary>
    public void Reset()
    {
        Mood = MusicMood.Calm;
        stepsUntilCalm = 0;
    }

    /// <summary>Looks at the hero and her enemies. Call this once after every step in which they move.</summary>
    public void Step(AreaRun run)
    {
        MusicMood mood = FindMood(run);

        // Enemies often lose her for a moment, and the next one may be near. The music must not change with each of them.
        if (mood == MusicMood.Calm && stepsUntilCalm > 0)
        {
            stepsUntilCalm--;
            return;
        }

        Mood = mood;
        stepsUntilCalm = mood == MusicMood.Calm ? 0 : stepsBeforeCalm;
    }

    private static MusicMood FindMood(AreaRun run)
    {
        if (run.Badger?.IsFighting == true)
        {
            return MusicMood.Badger;
        }

        return run.Enemies.IsAnyoneAfterHero ? MusicMood.Fight : MusicMood.Calm;
    }
}
