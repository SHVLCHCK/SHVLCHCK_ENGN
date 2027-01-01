// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Courses;
using Shvlchck.Roads;

namespace Shvlchck.Races;

/// <summary>Follows one car around a track: its laps and times, how far it has come, missed checkpoints, and driving the wrong way.</summary>
/// <remarks>
/// A <see cref="Race"/> has one for each car. Use it alone for a game in which somebody drives against the clock. It only looks at where
/// something is, so it does not have to be a car.
/// </remarks>
public sealed class TrackRun
{
    private readonly RaceTrack track;

    /// <summary>The last place on the road up to which nothing was left out.</summary>
    private float goodDistance;

    private int? rememberedCheckpoint;
    private float secondsWrongWay;

    /// <summary>Creates a run that waits at the start.</summary>
    /// <param name="track">The track.</param>
    /// <param name="laps">How many laps lead to the finish, or null for laps without an end.</param>
    public TrackRun(RaceTrack track, int? laps = null)
    {
        ArgumentNullException.ThrowIfNull(track);
        this.track = track;
        Clock = new CourseClock(new CourseRules { Kind = CourseKind.Rounds, Laps = laps }, track.Checkpoints.Count);
        Place = new RoadPosition(track.Checkpoints[0].Place, 0f);
        goodDistance = track.LineDistance;
    }

    /// <summary>Gets the laps, the times and the checkpoints.</summary>
    public CourseClock Clock { get; }

    /// <summary>Gets where the car is, compared with the road.</summary>
    public RoadPosition Place { get; private set; }

    /// <summary>
    /// Gets how far the car has come since it first drove over the start line, in meters along the road. Before the line, it is below 0.
    /// </summary>
    /// <remarks>It grows only on the road, and not after a checkpoint was left out. So no shortcut brings a car ahead of others.</remarks>
    public float Progress => Clock.LapNumber == 0
        ? -track.Line.GetWayAhead(goodDistance, track.LineDistance)
        : ((Clock.LapNumber - 1) * track.Line.Length) + track.Line.GetWayAhead(track.LineDistance, goodDistance);

    /// <summary>Gets whether the car has been driving against the direction of the road for a while.</summary>
    public bool IsWrongWay => secondsWrongWay > track.Settings.WrongWaySeconds;

    /// <summary>
    /// Gets how far along the road a car goes on after it left the road, or null when it has not reached the start line. It is the last place
    /// up to which it left nothing out.
    /// </summary>
    public float? ReturnDistance => Clock.LapNumber == 0 ? null : goodDistance;

    /// <summary>Looks at one step of the car. The first step starts the clock.</summary>
    /// <param name="before">Where the car was before the step.</param>
    /// <param name="after">Where it is now.</param>
    /// <param name="forward">Which way the car points.</param>
    /// <param name="stepSeconds">How long the step is.</param>
    public void Step(Vector3 before, Vector3 after, Vector3 forward, float stepSeconds)
    {
        Clock.Start();
        Clock.Step(stepSeconds);

        for (int number = 0; number < track.Checkpoints.Count; number++)
        {
            if (track.Checkpoints[number].IsCrossed(before, after, out float share))
            {
                Clock.Pass(number, Math.Clamp(share, 0f, 1f));
            }
        }

        Place = track.Line.FindNearest(after);
        RememberGoodPlace();

        // A car that backs up for a moment still points the right way, and does not need to be told.
        bool isGoingBack = FlatWays.GetShare(after - before, Place.Place.Forward) < -track.Settings.WrongWaySpeed * stepSeconds
            && FlatWays.GetShare(forward, Place.Place.Forward) < 0f;
        secondsWrongWay = isGoingBack ? secondsWrongWay + stepSeconds : 0f;
    }

    /// <summary>Forgets all laps, and waits for the start again.</summary>
    /// <param name="position">Where the car is now.</param>
    public void Restart(Vector3 position)
    {
        Clock.Restart();
        rememberedCheckpoint = null;
        goodDistance = track.LineDistance;
        MoveTo(position);
    }

    /// <summary>Says that the car was put somewhere else, such as back on the road. This is no step, so it goes through no checkpoint.</summary>
    /// <param name="position">Where the car is now.</param>
    public void MoveTo(Vector3 position)
    {
        Place = track.Line.FindNearest(position);
        secondsWrongWay = 0f;
        RememberGoodPlace();
    }

    /// <summary>Goes on where another run on a track with the same road is now.</summary>
    internal void ContinueFrom(TrackRun other)
    {
        Clock.ContinueFrom(other.Clock);
        (Place, goodDistance, secondsWrongWay) = (other.Place, other.goodDistance, other.secondsWrongWay);
        rememberedCheckpoint = other.rememberedCheckpoint;
    }

    /// <summary>Begins at the start line, for a car that has just driven over it.</summary>
    internal void StartAtLine(Vector3 position)
    {
        Restart(position);
        Clock.Start();
        Clock.Pass(0);
        RememberGoodPlace();
    }

    private void RememberGoodPlace()
    {
        int last = Clock.LastCheckpoint ?? track.Checkpoints.Count - 1;
        float from = track.Checkpoints[last].Place.Distance;
        float distance = Place.Place.Distance;

        if (Clock.LastCheckpoint != rememberedCheckpoint)
        {
            // It counts also for a car that goes through the checkpoint beside the road.
            rememberedCheckpoint = Clock.LastCheckpoint;
            goodDistance = from;
        }

        float wayToNext = track.Line.GetWayAhead(from, track.Checkpoints[Clock.NextCheckpoint].Place.Distance);

        if (Place.IsOnRoad && track.Line.GetWayAhead(from, distance) < wayToNext)
        {
            goodDistance = distance;
        }
    }
}
