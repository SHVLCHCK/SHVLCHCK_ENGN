// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>Moves bodies over the fixed surfaces of a world, and lets them push each other.</summary>
internal sealed class BodyMover
{
    private readonly List<Surface> surfaces = [];
    private readonly List<BodyMove> bodies = [];
    private readonly BodyGroups groups = new();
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
    /// <param name="stepRules">What is the same for all bodies. Its time is that of the whole step.</param>
    public void Step(in BodyRules stepRules)
    {
        foreach (BodyMove move in bodies)
        {
            move.Body.BeginStep();
            move.LimitSpeed();
        }

        groups.Form(bodies, stepRules.Gravity, stepRules.Seconds);

        for (int index = 0; index < groups.Count; index++)
        {
            BodyGroup group = groups[index];
            int moveCount = group.CountMoves(stepRules.Gravity, stepRules.Seconds);
            BodyRules moveRules = stepRules with { Seconds = stepRules.Seconds / moveCount };

            for (int move = 0; move < moveCount; move++)
            {
                group.Move(surfaces, finder, moveRules);
            }
        }
    }
}
