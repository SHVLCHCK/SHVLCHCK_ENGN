// 261230_code
// 261230_documentation
namespace Shvlchck.Music.Following;

/// <summary>Chooses which mood is heard, from those that are true. It keeps the times of the file, so that the music never gets nervous.</summary>
/// <remarks>It counts whole steps, so it does the same in every run.</remarks>
internal sealed class MoodChooser
{
    private readonly Times[] times;
    private readonly bool[] isTrue;

    /// <summary>For how many steps in a row each mood has been true.</summary>
    private readonly int[] stepsTrue;

    /// <summary>For how many steps the mood has been heard.</summary>
    private int stepsHeard;

    /// <summary>For how many steps the mood that is heard has been over.</summary>
    private int stepsOver;

    public MoodChooser(IReadOnlyList<MusicMoodEntry> moods, int stepsPerSecond)
    {
        times = [.. moods.Select(mood => new Times(
            LastsOn: CountSteps(mood.LastsOnSeconds, stepsPerSecond),
            Shortest: CountSteps(mood.ShortestSeconds, stepsPerSecond),
            BeginsAfter: Math.Max(1, CountSteps(mood.BeginsAfterSeconds, stepsPerSecond))))];
        isTrue = new bool[times.Length];
        stepsTrue = new int[times.Length];
        Current = Resting;
    }

    /// <summary>The number of the mood that is heard.</summary>
    public int Current { get; private set; }

    /// <summary>The number of the mood that is heard when no other is true.</summary>
    public int Resting => times.Length - 1;

    public void Set(int mood, bool isTrueNow)
    {
        isTrue[mood] = isTrueNow;
    }

    /// <summary>Goes to the resting mood at once, and forgets what was true.</summary>
    public void CalmDown()
    {
        Array.Clear(isTrue);
        Rest();
    }

    /// <summary>Goes to the resting mood at once. What is true now begins anew with the next step.</summary>
    public void Rest()
    {
        Array.Clear(stepsTrue);
        Change(Resting);
        stepsHeard = 0;
    }

    /// <summary>Goes on by one step.</summary>
    public void Step()
    {
        for (int mood = 0; mood < times.Length; mood++)
        {
            stepsTrue[mood] = isTrue[mood] ? stepsTrue[mood] + 1 : 0;
        }

        stepsOver = isTrue[Current] ? 0 : stepsOver + 1;
        int wanted = FindWanted();

        if (wanted == Current || (wanted > Current && IsHeldAgainst(wanted)))
        {
            stepsHeard++;
        }
        else
        {
            Change(wanted);
        }
    }

    private int FindWanted()
    {
        for (int mood = 0; mood < Resting; mood++)
        {
            // A mood that is heard already need not wait again.
            if (isTrue[mood] && (mood == Current || stepsTrue[mood] >= times[mood].BeginsAfter))
            {
                return mood;
            }
        }

        return Resting;
    }

    /// <summary>Whether the mood stays although only a less important one is true.</summary>
    private bool IsHeldAgainst(int wanted)
    {
        return stepsHeard < times[Current].Shortest || (wanted == Resting && stepsOver <= times[Current].LastsOn);
    }

    private void Change(int mood)
    {
        Current = mood;
        stepsHeard = 1;
        stepsOver = 0;
    }

    private static int CountSteps(float? seconds, int stepsPerSecond)
    {
        return (int)MathF.Round((seconds ?? 0f) * stepsPerSecond);
    }

    /// <summary>The times of one mood, in steps.</summary>
    private readonly record struct Times(int LastsOn, int Shortest, int BeginsAfter);
}
