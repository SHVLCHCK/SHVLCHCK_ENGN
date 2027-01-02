// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Courses;

/// <summary>
/// A clock with laps and checkpoints for anything that moves along a course: a car on a track, a ball on a course, or somebody who runs
/// through a cave.
/// </summary>
/// <remarks>
/// It knows checkpoints only by their numbers, from 0. The game finds out who touched which one.<br/>
/// In each step of the game, call <see cref="Step"/> once, and then <see cref="Pass"/> for each checkpoint that was touched in this step.
/// What happened is in <see cref="Events"/> until the next step.
/// </remarks>
public sealed class CourseClock
{
    private readonly CourseRules rules;
    private readonly int checkpointCount;
    private readonly List<double> lapTimes;
    private Progress progress = new();

    /// <summary>How long the step is that the game is in.</summary>
    private double stepSeconds;

    /// <summary>Creates a clock that waits for the start.</summary>
    /// <param name="rules">The rules of the course.</param>
    /// <param name="checkpointCount">
    /// How many checkpoints there are. In a course with rounds, number 0 is the start line. In every other one, the last number is the
    /// finish, and the start has no number.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is no checkpoint.</exception>
    /// <exception cref="ArgumentException">Thrown when a rule is outside of its range.</exception>
    public CourseClock(CourseRules rules, int checkpointCount)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentOutOfRangeException.ThrowIfLessThan(checkpointCount, 1);
        rules.ThrowIfWrong();
        this.rules = rules;
        this.checkpointCount = checkpointCount;
        lapTimes = new List<double>(rules.Laps ?? 0);
    }

    /// <summary>Gets whether the clock waits, runs or has ended.</summary>
    public CourseState State => progress.State;

    /// <summary>Gets what happened in this step of the game.</summary>
    public CourseEvents Events { get; private set; }

    /// <summary>Gets how long the clock has been running. After the finish, it is the exact time of the finish, also within a step.</summary>
    public double Seconds => progress.Seconds;

    /// <summary>Gets how much time is left, or null when there is no limit.</summary>
    public double? SecondsLeft => rules.SecondsAllowed is float allowed ? Math.Max(allowed - progress.Seconds, 0.0) : null;

    /// <summary>Gets the number of the round, from 1. It is 0 before the start line, and in a course without rounds.</summary>
    public int LapNumber => progress.LapNumber;

    /// <summary>Gets how long this round has taken so far. It is 0 before the start line, and in a course without rounds.</summary>
    public double LapSeconds => progress.LapNumber == 0 ? 0.0 : progress.Seconds - progress.LapStartSeconds;

    /// <summary>Gets the times of all rounds that ended, from the first to the last.</summary>
    public IReadOnlyList<double> LapTimes => lapTimes;

    /// <summary>Gets the time of the last round that ended, or null when there is none.</summary>
    public double? LastLapSeconds => lapTimes.Count == 0 ? null : lapTimes[^1];

    /// <summary>Gets the time of the whole course, or null until the finish.</summary>
    public double? FinishSeconds => State == CourseState.Finished ? progress.Seconds : null;

    /// <summary>Gets the last checkpoint that counted, or null when there is none. Somebody who falls goes back to it.</summary>
    public int? LastCheckpoint => progress.LastCheckpoint;

    /// <summary>Gets the checkpoint that comes next. Where some can be left out, it is the next one that counts.</summary>
    public int NextCheckpoint => progress.LastCheckpoint is not int last ? 0 : rules.Kind switch
    {
        CourseKind.Rounds => (last + 1) % checkpointCount,
        CourseKind.AnyOrder => checkpointCount - 1,
        _ => Math.Min(last + 1, checkpointCount - 1),
    };

    /// <summary>Gets how long ago the last checkpoint counted. Without one, it is the time since the start.</summary>
    public double SecondsSinceCheckpoint => progress.Seconds - progress.CheckpointSeconds;

    /// <summary>Gets whether a checkpoint was left out that has to come first. It is so until somebody goes back to it.</summary>
    public bool HasMissedCheckpoint => progress.HasMissedCheckpoint;

    /// <summary>Gets how often somebody went back to a checkpoint with <see cref="Return"/>.</summary>
    public int ReturnCount => progress.ReturnCount;

    /// <summary>Lets the clock run, such as when a race begins or a ball gets its first push. A clock that runs already is not changed.</summary>
    public void Start()
    {
        if (State == CourseState.Ready)
        {
            progress.State = CourseState.Running;
        }
    }

    /// <summary>Goes on by one step of the game, and forgets what happened in the one before.</summary>
    /// <param name="stepSeconds">How long the step is.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not above 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfNotAboveZero(stepSeconds, nameof(stepSeconds));
        Events = CourseEvents.None;
        this.stepSeconds = State == CourseState.Running ? stepSeconds : 0.0;

        if (State != CourseState.Running)
        {
            return;
        }

        double? leftBefore = SecondsLeft;
        progress.Seconds += stepSeconds;

        if (SecondsLeft is not double left)
        {
            return;
        }

        if (Math.Ceiling(left) != Math.Ceiling(leftBefore!.Value))
        {
            Events |= CourseEvents.NewSecond;
        }

        if (left <= 0.0)
        {
            progress.State = CourseState.TimeIsUp;
            Events |= CourseEvents.TimeIsUp;
        }
    }

    /// <summary>
    /// Says that a checkpoint was touched in this step. Touching the last one again changes nothing. One that has to wait for others does not
    /// count, and then <see cref="HasMissedCheckpoint"/> says that something was left out.
    /// </summary>
    /// <param name="checkpoint">The number of the checkpoint, from 0.</param>
    /// <param name="share">
    /// When in the step it was touched, from 0 at the beginning to 1 at the end. With it, a time is exact also within a step.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is no such checkpoint, or the share is not from 0 to 1.</exception>
    public void Pass(int checkpoint, float share = 1f)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(checkpoint);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(checkpoint, checkpointCount);
        NumberCheck.ThrowIfNotPart(share, nameof(share));
        double seconds = progress.Seconds - (stepSeconds * (1.0 - share));

        if (!IsRunningAt(seconds))
        {
            return;
        }

        if (DoesCount(checkpoint))
        {
            Reach(checkpoint, seconds);
        }
        else if (checkpoint != progress.LastCheckpoint && IsMistake(checkpoint))
        {
            Events |= progress.HasMissedCheckpoint ? CourseEvents.None : CourseEvents.Missed;
            progress.HasMissedCheckpoint = true;
        }
    }

    /// <summary>Counts that somebody goes back to the last checkpoint, such as after a fall. The clock goes on.</summary>
    /// <returns>The number of the checkpoint, or null for the start.</returns>
    public int? Return()
    {
        progress.ReturnCount++;
        return progress.LastCheckpoint;
    }

    /// <summary>Forgets everything, and waits for the start again.</summary>
    public void Restart()
    {
        progress = new Progress();
        lapTimes.Clear();
        Events = CourseEvents.None;
        stepSeconds = 0.0;
    }

    /// <summary>
    /// Goes on where another clock is now. Use it to try out changed rules while the game runs. With fewer rounds than there were already, the
    /// course ends at the start line the next time.
    /// </summary>
    /// <param name="other">The clock to go on from.</param>
    /// <exception cref="ArgumentException">Thrown when the other one has another number of checkpoints.</exception>
    public void ContinueFrom(CourseClock other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (other.checkpointCount != checkpointCount)
        {
            throw new ArgumentException(
                $"The other clock has {other.checkpointCount} checkpoints, and this one has {checkpointCount}. Start again instead.", nameof(other));
        }

        double[] times = [.. other.lapTimes];
        progress = other.progress;
        lapTimes.Clear();
        lapTimes.AddRange(times);
    }

    /// <summary>Writes down where the clock is, for the state report of the game.</summary>
    /// <param name="state">The group to write into, such as <c>state.AddGroup("course")</c>.</param>
    public void ReportState(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Add("state", State.ToString());
        state.Add("seconds", Seconds);
        state.Add("lap", LapNumber);
        state.Add("nextCheckpoint", NextCheckpoint);
        state.Add("hasMissedCheckpoint", HasMissedCheckpoint);
        state.Add("returns", ReturnCount);
    }

    /// <summary>A finish counts also in the step in which the time runs out, when it came a moment before.</summary>
    private bool IsRunningAt(double seconds)
    {
        return State == CourseState.Running
            || (Events.HasFlag(CourseEvents.TimeIsUp) && seconds <= rules.SecondsAllowed);
    }

    private bool DoesCount(int checkpoint)
    {
        return rules.Kind switch
        {
            CourseKind.Rounds or CourseKind.EachInTurn => checkpoint == NextCheckpoint,
            CourseKind.Forward => checkpoint > (progress.LastCheckpoint ?? -1),
            _ => checkpoint != progress.LastCheckpoint,
        };
    }

    /// <summary>Whether somebody left out a checkpoint. Before the start line, and on the way back, nothing can be left out.</summary>
    private bool IsMistake(int checkpoint)
    {
        return rules.Kind switch
        {
            CourseKind.Rounds => progress.LapNumber > 0,
            CourseKind.EachInTurn => checkpoint > NextCheckpoint,
            _ => false,
        };
    }

    private void Reach(int checkpoint, double seconds)
    {
        progress.LastCheckpoint = checkpoint;
        progress.CheckpointSeconds = seconds;
        progress.HasMissedCheckpoint = false;

        if (rules.Kind == CourseKind.Rounds && checkpoint == 0)
        {
            BeginLap(seconds);
        }
        else if (rules.Kind != CourseKind.Rounds && checkpoint == checkpointCount - 1)
        {
            Finish(seconds);
        }
        else
        {
            Events |= CourseEvents.Checkpoint;
        }
    }

    private void BeginLap(double seconds)
    {
        if (progress.LapNumber > 0)
        {
            lapTimes.Add(seconds - progress.LapStartSeconds);
            Events |= CourseEvents.Lap;
        }

        progress.LapStartSeconds = seconds;

        // It can be above the limit after ContinueFrom with fewer rounds.
        if (progress.LapNumber >= rules.Laps)
        {
            Finish(seconds);
        }
        else
        {
            progress.LapNumber++;
        }
    }

    private void Finish(double seconds)
    {
        progress.State = CourseState.Finished;
        progress.Seconds = seconds;
        Events = (Events & ~CourseEvents.TimeIsUp) | CourseEvents.Finish;
    }

    /// <summary>Everything that changes on the way, so that another clock can take it over at once.</summary>
    private record struct Progress
    {
        public CourseState State { get; set; }

        public double Seconds { get; set; }

        public int LapNumber { get; set; }

        public double LapStartSeconds { get; set; }

        public int? LastCheckpoint { get; set; }

        public double CheckpointSeconds { get; set; }

        public bool HasMissedCheckpoint { get; set; }

        public int ReturnCount { get; set; }
    }
}
