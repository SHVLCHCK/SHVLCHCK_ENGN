// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Roads;

namespace Shvlchck.Races;

/// <summary>How fast a driver of a level can be at each place of a track, and still get through every corner that comes.</summary>
internal sealed class SpeedPlan
{
    /// <summary>A road that bends less than this, as a part of a circle for each meter, is straight.</summary>
    private const float StraightBend = 0.0001f;

    private readonly RoadLine line;

    /// <summary>The speed at each of the <see cref="RoadLine.Places"/>.</summary>
    private readonly float[] speeds;

    public SpeedPlan(RaceTrack track, DriverLevel level)
    {
        line = track.Line;
        speeds = new float[line.Places.Count];

        for (int place = 0; place < speeds.Length; place++)
        {
            // In a corner, the push to the side is the speed times itself, times how much the road bends.
            float push = level.Cornering * track.GetFriction(place);
            speeds[place] = MathF.Min(MathF.Sqrt(push / GetBend(place)), level.TopSpeed);
        }

        // From the last place to the first, each speed gets so low that the brakes reach the next one. The road goes around, so a second
        // round carries the corners after the first place over to the last ones.
        for (int round = 0; round < 2; round++)
        {
            for (int place = speeds.Length - 1; place >= 0; place--)
            {
                float next = speeds[(place + 1) % speeds.Length];
                float slowing = level.Braking * track.GetFriction(place) * line.PieceLength;
                speeds[place] = MathF.Min(speeds[place], MathF.Sqrt((next * next) + (2f * slowing)));
            }
        }
    }

    /// <summary>Gives the planned speed at a distance along the road, in meters per second.</summary>
    public float GetSpeed(float distance)
    {
        float place = line.Wrap(distance) / line.PieceLength;
        int first = Math.Min((int)place, speeds.Length - 1);
        return float.Lerp(speeds[first], speeds[(first + 1) % speeds.Length], place - first);
    }

    private float GetBend(int place)
    {
        Vector3 before = line.Places[(place + speeds.Length - 1) % speeds.Length].Forward;
        Vector3 after = line.Places[(place + 1) % speeds.Length].Forward;

        // The share to the side is as good as the angle for such a small turn.
        float turn = MathF.Abs(FlatWays.GetShare(after, FlatWays.GetRight(before)));
        return MathF.Max(turn / (2f * line.PieceLength), StraightBend);
    }
}
