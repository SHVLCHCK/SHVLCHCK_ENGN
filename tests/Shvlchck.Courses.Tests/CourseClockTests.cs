// 270101_code
// 270101_documentation
using Shvlchck.Courses;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Courses.Tests;

public class CourseClockTests
{
    private const float StepSeconds = 0.5f;

    [Fact]
    public void ClockStandsStillUntilTheStart()
    {
        CourseClock clock = new(new CourseRules { Kind = CourseKind.Forward }, checkpointCount: 2);
        clock.Step(StepSeconds);
        clock.Pass(0);
        Assert.Equal((CourseState.Ready, 0.0, null), (clock.State, clock.Seconds, clock.LastCheckpoint));

        clock.Start();
        clock.Step(StepSeconds);
        Assert.Equal((CourseState.Running, 0.5), (clock.State, clock.Seconds));
    }

    [Fact]
    public void RoundsGoFromTheLineToTheLineAndAreExactWithinAStep()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Rounds, Laps = 2 }, checkpointCount: 3);
        Assert.Equal((0, 0), (clock.LapNumber, clock.NextCheckpoint));

        StepAndPass(clock, 0, share: 0.5f);
        Assert.Equal((1, 1, 0.25), (clock.LapNumber, clock.NextCheckpoint, clock.LapSeconds));
        Assert.Equal(CourseEvents.None, clock.Events);

        StepAndPass(clock, 1);
        Assert.Equal(CourseEvents.Checkpoint, clock.Events);
        StepAndPass(clock, 2);
        StepAndPass(clock, 0, share: 0f);
        Assert.Equal(CourseEvents.Lap, clock.Events);
        Assert.Equal((2, 1.25), (clock.LapNumber, clock.LastLapSeconds));

        StepAndPass(clock, 1);
        StepAndPass(clock, 2);
        StepAndPass(clock, 0, share: 0.5f);
        Assert.Equal(CourseEvents.Lap | CourseEvents.Finish, clock.Events);
        Assert.Equal((CourseState.Finished, 3.25), (clock.State, clock.FinishSeconds));
        Assert.Equal([1.25, 1.75], clock.LapTimes);

        clock.Step(StepSeconds);
        Assert.Equal((CourseEvents.None, 3.25), (clock.Events, clock.Seconds));
    }

    [Fact]
    public void RoundsWithoutANumberNeverEnd()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Rounds }, checkpointCount: 1);

        for (int lap = 1; lap <= 20; lap++)
        {
            StepAndPass(clock, 0);
            Assert.Equal((lap, CourseState.Running), (clock.LapNumber, clock.State));
        }
    }

    [Theory]
    [InlineData(CourseKind.Rounds)]
    [InlineData(CourseKind.EachInTurn)]
    public void ACheckpointThatWasLeftOutHasToComeFirst(CourseKind kind)
    {
        CourseClock clock = Start(new CourseRules { Kind = kind, Laps = 1 }, checkpointCount: 4);
        StepAndPass(clock, 0);
        StepAndPass(clock, 2);
        Assert.Equal((true, CourseEvents.Missed, 1), (clock.HasMissedCheckpoint, clock.Events, clock.NextCheckpoint));

        StepAndPass(clock, 3);
        Assert.Equal((true, CourseEvents.None), (clock.HasMissedCheckpoint, clock.Events));
        Assert.Equal(CourseState.Running, clock.State);

        StepAndPass(clock, 1);
        Assert.Equal((false, 2), (clock.HasMissedCheckpoint, clock.NextCheckpoint));
    }

    [Fact]
    public void TheSameCheckpointTwiceIsNoMistake()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Rounds }, checkpointCount: 4);
        StepAndPass(clock, 0);
        StepAndPass(clock, 1);
        StepAndPass(clock, 1);
        Assert.Equal((false, CourseEvents.None, 1), (clock.HasMissedCheckpoint, clock.Events, clock.LastCheckpoint));
    }

    /// <summary>As with the ball of Marble Run.</summary>
    [Fact]
    public void OnACourseForwardSomeCanBeLeftOutButNobodyGoesBack()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Forward }, checkpointCount: 4);
        StepAndPass(clock, 1);
        Assert.Equal((1, 2, false), (clock.LastCheckpoint, clock.NextCheckpoint, clock.HasMissedCheckpoint));

        StepAndPass(clock, 0);
        Assert.Equal((1, CourseEvents.None), (clock.LastCheckpoint, clock.Events));
        Assert.Equal(0.5, clock.SecondsSinceCheckpoint);

        StepAndPass(clock, 3);
        Assert.Equal((CourseState.Finished, 1.5), (clock.State, clock.FinishSeconds));
    }

    /// <summary>As with the rooms of Spadework.</summary>
    [Fact]
    public void InAnyOrderTheLastOneTouchedIsTheWayBack()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.AnyOrder }, checkpointCount: 4);
        Assert.Null(clock.Return());
        StepAndPass(clock, 2);
        StepAndPass(clock, 0);
        Assert.Equal(0, clock.Return());
        Assert.Equal(2, clock.ReturnCount);

        StepAndPass(clock, 3);
        Assert.Equal(CourseState.Finished, clock.State);
    }

    [Fact]
    public void AClockWithALimitCountsDownAndRunsOut()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Forward, SecondsAllowed = 2f }, checkpointCount: 1);
        List<CourseEvents> events = [];

        for (int step = 0; step < 5; step++)
        {
            clock.Step(StepSeconds);
            events.Add(clock.Events);
        }

        // From 2 seconds on, the clock shows 2, 1, 1, 0 and stays there.
        Assert.Equal(
            [CourseEvents.None, CourseEvents.NewSecond, CourseEvents.None, CourseEvents.NewSecond | CourseEvents.TimeIsUp, CourseEvents.None],
            events);
        Assert.Equal((CourseState.TimeIsUp, 0.0), (clock.State, clock.SecondsLeft));
        clock.Pass(0);
        Assert.Equal(CourseState.TimeIsUp, clock.State);
    }

    [Fact]
    public void AFinishJustBeforeTheEndOfTheTimeCounts()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Forward, SecondsAllowed = 1.25f }, checkpointCount: 1);
        clock.Step(StepSeconds);
        clock.Step(StepSeconds);
        StepAndPass(clock, 0, share: 0.25f);
        Assert.Equal((CourseState.Finished, 1.125), (clock.State, clock.FinishSeconds));
        Assert.False(clock.Events.HasFlag(CourseEvents.TimeIsUp));

        CourseClock late = Start(new CourseRules { Kind = CourseKind.Forward, SecondsAllowed = 1.25f }, checkpointCount: 1);
        late.Step(StepSeconds);
        late.Step(StepSeconds);
        StepAndPass(late, 0, share: 0.75f);
        Assert.Equal(CourseState.TimeIsUp, late.State);
    }

    [Fact]
    public void StartingAgainForgetsEverything()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.Rounds }, checkpointCount: 1);
        StepAndPass(clock, 0);
        StepAndPass(clock, 0);
        clock.Return();
        clock.Restart();
        Assert.Equal((CourseState.Ready, 0.0, 0, 0), (clock.State, clock.Seconds, clock.LapNumber, clock.ReturnCount));
        Assert.Empty(clock.LapTimes);
        Assert.Null(clock.LastLapSeconds);
    }

    [Fact]
    public void AnotherClockGoesOnWhereThisOneIs()
    {
        CourseClock first = Start(new CourseRules { Kind = CourseKind.Rounds, Laps = 3 }, checkpointCount: 2);

        foreach (int checkpoint in (int[])[0, 1, 0])
        {
            StepAndPass(first, checkpoint);
        }

        CourseClock second = new(new CourseRules { Kind = CourseKind.Rounds, Laps = 2 }, checkpointCount: 2);
        second.ContinueFrom(first);
        Assert.Equal((2, 1, 1.5), (second.LapNumber, second.NextCheckpoint, second.Seconds));
        StepAndPass(second, 1);
        StepAndPass(second, 0);
        Assert.Equal(CourseState.Finished, second.State);
        Assert.Equal(2, second.LapTimes.Count);
        Assert.Single(first.LapTimes);

        CourseClock other = new(new CourseRules { Kind = CourseKind.Rounds }, checkpointCount: 5);
        Assert.Throws<ArgumentException>(() => other.ContinueFrom(first));
    }

    /// <summary>Somebody lowers the number of rounds while a game runs that has more of them already.</summary>
    [Fact]
    public void WithFewerRoundsThanThereWereTheCourseEndsAtTheLine()
    {
        CourseClock first = Start(new CourseRules { Kind = CourseKind.Rounds, Laps = 5 }, checkpointCount: 2);

        foreach (int checkpoint in (int[])[0, 1, 0, 1, 0])
        {
            StepAndPass(first, checkpoint);
        }

        CourseClock second = new(new CourseRules { Kind = CourseKind.Rounds, Laps = 1 }, checkpointCount: 2);
        second.ContinueFrom(first);
        Assert.Equal((CourseState.Running, 3), (second.State, second.LapNumber));
        StepAndPass(second, 1);
        Assert.Equal(CourseState.Running, second.State);
        StepAndPass(second, 0);
        Assert.Equal(CourseState.Finished, second.State);
        Assert.Equal(3, second.LapTimes.Count);

        // Without a limit, the rounds still have no end.
        CourseClock endless = new(new CourseRules { Kind = CourseKind.Rounds }, checkpointCount: 2);
        endless.ContinueFrom(first);
        StepAndPass(endless, 1);
        StepAndPass(endless, 0);
        Assert.Equal((CourseState.Running, 4), (endless.State, endless.LapNumber));
    }

    [Fact]
    public void WrongValuesAreFoundAtOnce()
    {
        CourseRules rules = new() { Kind = CourseKind.Rounds };
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseClock(rules, checkpointCount: 0));
        Assert.Throws<ArgumentException>(() => new CourseClock(rules with { Laps = 0 }, checkpointCount: 1));
        Assert.Throws<ArgumentException>(() => new CourseClock(rules with { SecondsAllowed = 0f }, checkpointCount: 1));

        CourseClock clock = Start(rules, checkpointCount: 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Pass(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Pass(0, share: 1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Step(0f));
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        CourseClock clock = Start(new CourseRules { Kind = CourseKind.AnyOrder, SecondsAllowed = 100000f }, checkpointCount: 3);

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 100; step++)
            {
                StepAndPass(clock, step % 2);
            }
        });
    }

    private static CourseClock Start(CourseRules rules, int checkpointCount)
    {
        CourseClock clock = new(rules, checkpointCount);
        clock.Start();
        return clock;
    }

    private static void StepAndPass(CourseClock clock, int checkpoint, float share = 1f)
    {
        clock.Step(StepSeconds);
        clock.Pass(checkpoint, share);
    }
}
