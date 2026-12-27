// 261226_code
// 261226_documentation
namespace Shvlchck.Physics;

/// <summary>Moves bodies over the fixed surfaces of a world. Each body moves alone, because bodies do not notice each other.</summary>
internal sealed class BodyMover
{
    /// <summary>
    /// In one small move, no ball of a body goes farther than this part of its radius. Its center can therefore never jump over a
    /// surface.
    /// </summary>
    private const double LongestMove = 1.0 / 8.0;

    private readonly List<Surface> surfaces = [];
    private readonly List<BodyMove> bodies = [];
    private readonly NearPointFinder finder = new();

    public void Add(Surface surface)
    {
        surfaces.Add(surface);
    }

    public void Add(Body body)
    {
        bodies.Add(new BodyMove(body));
    }

    /// <summary>Moves every body for one step.</summary>
    /// <param name="gravity">How strongly everything falls, and in which direction.</param>
    /// <param name="seconds">How long the step is.</param>
    /// <param name="slowestBounce">The slowest hit that makes a body bounce.</param>
    public void Step(PreciseVector gravity, double seconds, double slowestBounce)
    {
        foreach (BodyMove move in bodies)
        {
            move.Body.BeginStep();
            move.LimitSpeed();

            // A slow body makes a single move, so that what a game shoves against gravity in a step cancels it exactly.
            double longest = move.Body.SmallestRadius * LongestMove;
            double way = (move.GetFastestBallSpeed() + (gravity.Length * seconds)) * seconds;
            int moveCount = (int)Math.Max(Math.Ceiling(way / longest), 1.0);

            for (int index = 0; index < moveCount; index++)
            {
                move.Move(surfaces, finder, gravity, seconds / moveCount, slowestBounce);
            }
        }
    }
}
