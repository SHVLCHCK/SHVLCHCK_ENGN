// 261226_code
// 261226_documentation
using System.Numerics;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;

namespace Shvlchck.Games.Roadworks.Tracks;

/// <summary>Follows a car around a track: its laps, its times, missed checkpoints and driving the wrong way.</summary>
/// <remarks>It only looks at where the car is. So it is the same for a player, a recorded drive and a car that drives by itself.</remarks>
internal sealed class LapRun(Track track, RulesFile rules)
{
    private LapState state;

    /// <summary>The number of the lap that the car is in. It is 0 until the car drives over the start line.</summary>
    public int LapNumber => state.LapNumber;

    /// <summary>How long this lap has taken so far.</summary>
    public double LapSeconds => state.LapNumber == 0 ? 0.0 : state.Seconds - state.LapStartSeconds;

    /// <summary>The time of the last lap that counted, or null when there is none.</summary>
    public double? LastLapSeconds => state.LastLapSeconds;

    /// <summary>The checkpoint that the car has to go through next. The start line is number 0.</summary>
    public int NextGate => state.NextGate;

    /// <summary>Whether the car went through a later checkpoint before the next one. The lap cannot end until it goes back.</summary>
    public bool HasMissedGate => state.HasMissedGate;

    /// <summary>Whether the car has been driving against the direction of the road for a while.</summary>
    public bool IsWrongWay => state.SecondsWrongWay > rules.WrongWaySeconds;

    /// <summary>Whether a lap ended in the last step. Its time is in <see cref="LastLapSeconds"/>.</summary>
    public bool HasFinishedLap { get; private set; }

    /// <summary>How far along the road a car goes on after it left the road, or null when no lap has begun.</summary>
    /// <remarks>It is the last place on the road from which the car had not skipped anything.</remarks>
    public float? ReturnDistance => state.LapNumber == 0 ? null : state.ReturnDistance;

    /// <summary>Looks at one step of the car.</summary>
    /// <param name="before">Where the car was before the step.</param>
    /// <param name="after">Where it is now.</param>
    /// <param name="forward">The direction in which the car points.</param>
    /// <param name="seconds">How long the step was.</param>
    public void Step(Vector3 before, Vector3 after, Vector3 forward, float seconds)
    {
        HasFinishedLap = false;

        for (int number = 0; number < track.Gates.Count; number++)
        {
            if (track.Gates[number].IsCrossed(before, after, out float share))
            {
                GoThroughGate(number, state.Seconds + (share * seconds));
            }
        }

        RoadPosition position = track.Line.FindNearest(after);
        state.Seconds += seconds;
        state.SecondsWrongWay = IsGoingBack(position.Place, after - before, forward, seconds) ? state.SecondsWrongWay + seconds : 0f;

        if (position.IsOnRoad && IsBeforeNextGate(position.Place.Distance))
        {
            state.ReturnDistance = position.Place.Distance;
        }
    }

    /// <summary>Forgets this lap, because the car is back at the start. The last lap time stays.</summary>
    public void StartAgain()
    {
        HasFinishedLap = false;
        state = new LapState { LastLapSeconds = state.LastLapSeconds };
    }

    /// <summary>Goes on where another run on a track with the same shape is now.</summary>
    public void TakeOver(LapRun other)
    {
        state = other.state;
    }

    private void GoThroughGate(int number, double seconds)
    {
        if (number != state.NextGate)
        {
            // Going back and through the last one again is no shortcut.
            state.HasMissedGate |= state.LapNumber > 0 && number != GetLastGate();
            return;
        }

        if (number == 0)
        {
            HasFinishedLap = state.LapNumber > 0;
            state.LastLapSeconds = HasFinishedLap ? seconds - state.LapStartSeconds : state.LastLapSeconds;
            state.LapNumber++;
            state.LapStartSeconds = seconds;
        }

        state.HasMissedGate = false;
        state.ReturnDistance = track.Gates[number].Place.Distance;
        state.NextGate = (number + 1) % track.Gates.Count;
    }

    private int GetLastGate()
    {
        return (state.NextGate + track.Gates.Count - 1) % track.Gates.Count;
    }

    private bool IsBeforeNextGate(float distance)
    {
        float last = track.Gates[GetLastGate()].Place.Distance;
        return track.Line.GetWayAhead(last, distance) < track.Line.GetWayAhead(last, track.Gates[state.NextGate].Place.Distance);
    }

    /// <summary>A car that drives in reverse for a moment still points the right way, and does not need to be told.</summary>
    private bool IsGoingBack(in RoadPlace place, Vector3 way, Vector3 forward, float seconds)
    {
        return Vector3.Dot(way, place.Forward) < -rules.WrongWaySpeed * seconds && Vector3.Dot(forward, place.Forward) < 0f;
    }

    /// <summary>Everything that changes while driving, so that another run can take it over in one go.</summary>
    private record struct LapState
    {
        /// <summary>The time since the run began.</summary>
        public double Seconds { get; set; }

        public double LapStartSeconds { get; set; }

        public double? LastLapSeconds { get; set; }

        public int LapNumber { get; set; }

        public int NextGate { get; set; }

        public bool HasMissedGate { get; set; }

        public float SecondsWrongWay { get; set; }

        public float ReturnDistance { get; set; }
    }
}
