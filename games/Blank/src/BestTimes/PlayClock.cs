// 270101_code
// 270101_documentation
// Only with the times.
using Shvlchck.Core;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Records;

namespace Shvlchck.Games.Blank.BestTimes;

/// <summary>Counts how long the player needs, and keeps the best times.</summary>
internal sealed class PlayClock
{
    private readonly BestTimesFile file;
    private readonly GameRecords records;
    private readonly int stepsPerSecond;
    private int steps;

    public PlayClock(SpaceTools tools)
    {
        file = tools.Data.Read(BestTimesFile.FileName, BestTimesFile.Format);
        records = GameRecords.Load(tools.Data, BestTimesFile.RecordsFileName, new SafePlayerFiles(tools.PlayerFiles), [BestTimesFile.ListName]);
        stepsPerSecond = tools.StepsPerSecond;
    }

    public bool IsRunning { get; private set; } = true;

    /// <summary>Whether the last time is the best one so far.</summary>
    public bool IsNewBest { get; private set; }

    public double Seconds => (double)steps / stepsPerSecond;

    public string Text => (IsRunning ? file.RunningText : IsNewBest ? file.BestText : file.DoneText)
        .Fill(("time", records.Format(BestTimesFile.ListName, Seconds)));

    /// <summary>The player stops the clock with a key here. Call <see cref="Stop"/> where your game is won instead.</summary>
    public void Step(InputState input)
    {
        if (!input.WasPressed("use"))
        {
            steps += IsRunning ? 1 : 0;
        }
        else if (IsRunning)
        {
            Stop();
        }
        else
        {
            steps = 0;
            IsRunning = true;
        }
    }

    /// <summary>Stops the clock, and saves the time when it is one of the best.</summary>
    public void Stop()
    {
        IsRunning = false;
        IsNewBest = records.Offer(BestTimesFile.ListName, Seconds) == 0;
    }

    public void ReportState(GameState state)
    {
        state.Add("seconds", Seconds);
        state.Add("isClockRunning", IsRunning);
    }
}
