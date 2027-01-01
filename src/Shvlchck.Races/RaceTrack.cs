// 270101_code
// 270101_documentation
using Shvlchck.Cars;
using Shvlchck.Core;
using Shvlchck.Roads;

namespace Shvlchck.Races;

/// <summary>A road to drive laps on, with its start line and its checkpoints.</summary>
public sealed class RaceTrack
{
    private readonly float[] frictions;

    /// <summary>Puts a start line and checkpoints on a road.</summary>
    /// <param name="land">The road with the land beside it, from <see cref="RoadBuilder.Build"/>.</param>
    /// <param name="settings">Where the start line is, and how many checkpoints there are.</param>
    /// <param name="getFriction">
    /// Gives how well tires hold on a surface, from its name. Computer drivers need it to know how fast a corner can be. Give the same number
    /// that the physics gets.
    /// </param>
    /// <exception cref="ShvlchckException">Thrown when the road has no point with the name of <see cref="TrackSettings.StartPoint"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when a number is outside of its range.</exception>
    public RaceTrack(Land land, TrackSettings settings, Func<string, float> getFriction)
    {
        ArgumentNullException.ThrowIfNull(land);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(getFriction);
        settings.ThrowIfWrong();
        Land = land;
        Settings = settings;
        LineDistance = land.Line.Wrap(FindPoint(land, settings.StartPoint) + settings.StartMeters);
        Checkpoints = RoadGate.CreateEvenly(land.Line, LineDistance, settings.Checkpoints, settings.CheckpointReach);
        frictions = [.. land.Line.Places.Select(place => getFriction(land.GetSurfaceAt(place.Distance)))];
    }

    /// <summary>Gets the road with the land beside it.</summary>
    public Land Land { get; }

    /// <summary>Gets the middle line of the road.</summary>
    public RoadLine Line => Land.Line;

    /// <summary>Gets how far along the road the start line is.</summary>
    public float LineDistance { get; }

    /// <summary>Gets the checkpoints in the direction of driving. The first one is the start line.</summary>
    public IReadOnlyList<RoadGate> Checkpoints { get; }

    internal TrackSettings Settings { get; }

    /// <summary>Gives a place on the road where a car can stand, in the direction of driving.</summary>
    /// <param name="distance">How far it is along the road.</param>
    /// <param name="toRight">How far it is to the right of the middle of the road. Below 0, it is to the left.</param>
    public StandingPlace GetStandingPlace(float distance, float toRight = 0f)
    {
        RoadPlace place = Line.GetPlace(distance);
        return new StandingPlace(place.Center + (place.ToRight * toRight), Line.GetRotation(distance));
    }

    /// <summary>How well tires hold at one of the <see cref="RoadLine.Places"/>.</summary>
    internal float GetFriction(int place)
    {
        return frictions[place];
    }

    private static float FindPoint(Land land, string name)
    {
        try
        {
            return land.GetDistanceOf(name);
        }
        catch (ArgumentException)
        {
            throw new ShvlchckException(
                RaceErrorCodes.WrongRace,
                $"The start line comes after the point '{name}', but the road has no point with this name. Write the name of one of its points "
                    + "into 'startPoint', or give a point this name.");
        }
    }
}
