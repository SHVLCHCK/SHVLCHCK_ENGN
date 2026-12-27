// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>
/// Puts the bodies that can push each other in one step into groups. Each group is worked out for itself, so a body on its own moves
/// exactly as if it were alone in the world.
/// </summary>
internal sealed class BodyGroups
{
    /// <summary>
    /// What is hit by something much heavier can get up to twice as fast as that. Usually it gets less, and this decides only how far
    /// away another body may be to belong to the same group.
    /// </summary>
    public const double FastestAfterHit = 2.0;

    private readonly List<BodyGroup> groups = [];
    private readonly List<BodyPair> pairs = [];

    /// <summary>Gets how many groups there are.</summary>
    public int Count { get; private set; }

    public BodyGroup this[int index] => groups[index];

    /// <summary>Forms the groups anew. Their order, and the order within them, follows only from the order of the bodies.</summary>
    public void Form(List<BodyMove> bodies, PreciseVector gravity, double seconds)
    {
        int pairCount = FindPairs(bodies, FindLongestWay(bodies, gravity, seconds));
        Count = 0;

        for (int index = 0; index < bodies.Count; index++)
        {
            BodyMove body = bodies[index];

            // The first body of a group gives it its number, which then changes from a body's number to a group's.
            body.Group = body.Group == index ? AddGroup() : bodies[body.Group].Group;
            groups[body.Group].Bodies.Add(body);
        }

        for (int index = 0; index < pairCount; index++)
        {
            groups[pairs[index].First.Group].Pairs.Add(pairs[index]);
        }
    }

    /// <summary>Finds how far any body can get in the step, also when another one hits it.</summary>
    private static double FindLongestWay(List<BodyMove> bodies, PreciseVector gravity, double seconds)
    {
        double fastest = 0.0;

        foreach (BodyMove body in bodies)
        {
            fastest = Math.Max(fastest, body.GetFastestSpeed());
        }

        return FastestAfterHit * (fastest + (gravity.Length * seconds)) * seconds;
    }

    private int FindPairs(List<BodyMove> bodies, double longestWay)
    {
        int count = 0;

        for (int index = 0; index < bodies.Count; index++)
        {
            bodies[index].Group = index;
        }

        for (int first = 0; first < bodies.Count; first++)
        {
            for (int second = first + 1; second < bodies.Count; second++)
            {
                double farthest = bodies[first].Body.OuterRadius + bodies[second].Body.OuterRadius + (2.0 * longestWay);
                PreciseVector way = bodies[first].Body.ExactPosition - bodies[second].Body.ExactPosition;

                if (way.LengthSquared <= farthest * farthest)
                {
                    UsePair(count, bodies[first], bodies[second]);
                    count++;
                    Connect(bodies, bodies[first].Group, bodies[second].Group);
                }
            }
        }

        return count;
    }

    private void UsePair(int number, BodyMove first, BodyMove second)
    {
        if (number == pairs.Count)
        {
            pairs.Add(new BodyPair());
        }

        pairs[number].Begin(first, second);
    }

    /// <summary>Until all pairs are found, each body has the number of the first body in its group.</summary>
    private static void Connect(List<BodyMove> bodies, int oneGroup, int otherGroup)
    {
        int kept = Math.Min(oneGroup, otherGroup);
        int dissolved = Math.Max(oneGroup, otherGroup);

        for (int index = dissolved; index < bodies.Count && kept != dissolved; index++)
        {
            bodies[index].Group = bodies[index].Group == dissolved ? kept : bodies[index].Group;
        }
    }

    private int AddGroup()
    {
        if (Count == groups.Count)
        {
            groups.Add(new BodyGroup());
        }

        groups[Count].Bodies.Clear();
        groups[Count].Pairs.Clear();
        Count++;
        return Count - 1;
    }
}
