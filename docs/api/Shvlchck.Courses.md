❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Courses</h1>

</div>

Times a run through checkpoints. The clock tracks progress independently of the way the player moves. It uses [Shvlchck.Core](Shvlchck.Core.md).

| Type | What it does |
| --- | --- |
| [CourseClock](#courseclock) | A clock with laps and checkpoints for anything that moves along a course: a car on a track, a ball on a course, or somebody who runs through a cave. |
| [CourseEvents](#courseevents) | What happened on a course in one step of the game, such as for a sound or a message. |
| [CourseKind](#coursekind) | How the checkpoints of a course lead to its finish. |
| [CourseRules](#courserules) | The rules of a course with checkpoints, for data files. |
| [CourseState](#coursestate) | Where somebody is between the start and the end of a course. |

## CourseClock

[Source](../../src/Shvlchck.Courses/CourseClock.cs) · [AI guide](../man/AI-Guide.md#a-clock-with-checkpoints-for-any-game)

`sealed class CourseClock`

A clock with laps and checkpoints for anything that moves along a course: a car on a track, a ball on a course, or somebody who runs through a cave. It knows checkpoints only by their numbers, from 0. The game finds out who touched which one. In each step of the game, call `Step` once, and then `Pass` for each checkpoint that was touched in this step. What happened is in `Events` until the next step.

Use the constructor below.

| Member | What it does |
| --- | --- |
| `CourseClock(CourseRules rules, int checkpointCount)` | Creates a clock that waits for the start. `rules` — The rules of the course. `checkpointCount` — How many checkpoints there are. In a course with rounds, number 0 is the start line. In every other one, the last number is the finish, and the start has no number. `ArgumentException` — Thrown when there is no checkpoint, or a rule is outside of its range. `ArgumentNullException` if `rules` is null. `ArgumentOutOfRangeException` if `checkpointCount` is below 1. |
| `CourseState State { get; }` | Gets whether the clock waits, runs or has ended. |
| `CourseEvents Events { get; }` | Gets what happened in this step of the game. |
| `double Seconds { get; }` | Gets how long the clock has been running. After the finish, it is the exact time of the finish, also within a step. |
| `double? SecondsLeft { get; }` | Gets how much time is left, or null when there is no limit. |
| `int LapNumber { get; }` | Gets the number of the round, from 1. It is 0 before the start line, and in a course without rounds. |
| `double LapSeconds { get; }` | Gets how long this round has taken so far. It is 0 before the start line, and in a course without rounds. |
| `IReadOnlyList<double> LapTimes { get; }` | Gets the times of all rounds that ended, from the first to the last. |
| `double? LastLapSeconds { get; }` | Gets the time of the last round that ended, or null when there is none. |
| `double? FinishSeconds { get; }` | Gets the time of the whole course, or null until the finish. |
| `int? LastCheckpoint { get; }` | Gets the last checkpoint that counted, or null when there is none. Somebody who falls goes back to it. |
| `int NextCheckpoint { get; }` | Gets the checkpoint that comes next. Where some can be left out, it is the next one that counts. |
| `double SecondsSinceCheckpoint { get; }` | Gets how long ago the last checkpoint counted. Without one, it is the time since the start. |
| `bool HasMissedCheckpoint { get; }` | Gets whether a checkpoint was left out that has to come first. It is so until somebody goes back to it. |
| `int ReturnCount { get; }` | Gets how often somebody went back to a checkpoint with `Return`. |
| `void Start()` | Lets the clock run, such as when a race begins or a ball gets its first push. A clock that runs already is not changed. |
| `void Step(float stepSeconds)` | Goes on by one step of the game, and forgets what happened in the one before. `stepSeconds` — How long the step is. `ArgumentOutOfRangeException` — Thrown when the time is not above 0. |
| `void Pass(int checkpoint, float share = 1f)` | Says that a checkpoint was touched in this step. Touching the last one again changes nothing. One that has to wait for others does not count, and then `HasMissedCheckpoint` says that something was left out. `checkpoint` — The number of the checkpoint, from 0. `share` — When in the step it was touched, from 0 at the beginning to 1 at the end. With it, a time is exact also within a step. `ArgumentOutOfRangeException` — Thrown when there is no such checkpoint, or the share is not from 0 to 1. |
| `int? Return()` | Counts that somebody goes back to the last checkpoint, such as after a fall. The clock goes on. **Returns** The number of the checkpoint, or null for the start. |
| `void Restart()` | Forgets everything, and waits for the start again. |
| `void ContinueFrom(CourseClock other)` | Goes on where another clock is now. Use it to try out changed rules while the game runs. With fewer rounds than there were already, the course ends at the start line the next time. `other` — The clock to go on from. `ArgumentException` — Thrown when the other one has another number of checkpoints. `ArgumentNullException` if `other` is null. |
| `void ReportState(GameState state)` | Writes down where the clock is, for the state report of the game. `state` — The group to write into, such as `state.AddGroup("course")`. `ArgumentNullException` if `state` is null. |

Given `CourseRules rules, int checkpointCount`.

```csharp
var clock = new CourseClock(rules, checkpointCount);
clock.Start();
clock.Step(1f / 60f);
```

## CourseEvents

[Source](../../src/Shvlchck.Courses/CourseEvents.cs) · [AI guide](../man/AI-Guide.md#a-clock-with-checkpoints-for-any-game)

`enum CourseEvents`

What happened on a course in one step of the game, such as for a sound or a message. Several things can happen at once.

Use `CourseEvents.None` or another value below.

| Value | What it does |
| --- | --- |
| `None = 0` | Nothing. |
| `Checkpoint = 1` | A checkpoint counted that was not the finish of a round or of the course. |
| `Lap = 2` | A round ended. `CourseClock.LastLapSeconds` has its time. |
| `Finish = 4` | The course ended at its finish. |
| `Missed = 8` | A checkpoint was left out that has to come first. |
| `TimeIsUp = 16` | The time ran out. |
| `NewSecond = 32` | A clock with a limit shows another whole second, such as for a sound near the end. |

## CourseKind

[Source](../../src/Shvlchck.Courses/CourseKind.cs) · [AI guide](../man/AI-Guide.md#a-clock-with-checkpoints-for-any-game)

`enum CourseKind`

How the checkpoints of a course lead to its finish.

Use `CourseKind.Rounds` or another value below.

| Value | What it does |
| --- | --- |
| `Rounds = 0` | Rounds, such as on a race track. Checkpoint 0 is the start line and the finish, and every checkpoint counts in turn. |
| `EachInTurn = 1` | A way from a start to the last checkpoint, which is the finish. Every checkpoint counts in turn, and none can be left out. |
| `Forward = 2` | A way from a start to the last checkpoint, which is the finish. Others can be left out, but nobody can go back to one. |
| `AnyOrder = 3` | A place where the checkpoints can be touched in any order, such as a cave. The last one is the finish. |

## CourseRules

[Source](../../src/Shvlchck.Courses/CourseRules.cs) · [AI guide](../man/AI-Guide.md#a-clock-with-checkpoints-for-any-game)

`sealed record CourseRules`

The rules of a course with checkpoints, for data files. A game puts them into a file of its own.

Create it with `new CourseRules { … }` and set all required properties.

| Member | What it does |
| --- | --- |
| `required CourseKind Kind { get; init; }` | Gets how the checkpoints lead to the finish. "forward": some can be left out. |
| `int? Laps { get; init; }` | Gets how many rounds lead to the finish, or null for rounds without an end. Left out, the rounds have no end. In a data file, minimum `1`, maximum `1000`. |
| `float? SecondsAllowed { get; init; }` | Gets how long the course may take, or null for no limit. Left out, there is no limit. In a data file, minimum `1`, maximum `100000`. |

## CourseState

[Source](../../src/Shvlchck.Courses/CourseState.cs) · [AI guide](../man/AI-Guide.md#a-clock-with-checkpoints-for-any-game)

`enum CourseState`

Where somebody is between the start and the end of a course.

Use `CourseState.Ready` or another value below.

| Value | What it does |
| --- | --- |
| `Ready = 0` | The clock stands still and waits for `CourseClock.Start`. |
| `Running = 1` | The clock runs. |
| `Finished = 2` | The finish was reached. |
| `TimeIsUp = 3` | The time ran out before the finish. |

***

❰ [Back to the API reference](README.md)
