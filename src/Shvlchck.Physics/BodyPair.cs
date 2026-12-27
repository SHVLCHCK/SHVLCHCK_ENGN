// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>Two bodies that can meet in this step. It finds the places where they touch, and shoves them apart there.</summary>
internal sealed class BodyPair
{
    /// <summary>
    /// Two bodies that are inside each other move apart by at most this part of a radius in one small move. If they jumped apart, one
    /// of them could land behind a wall or below the ground.
    /// </summary>
    public const double LongestWayOut = 1.0 / 8.0;

    /// <summary>
    /// Bars that are inside each other by more than this part of both radii did not get there by themselves: a game put one body into
    /// the other. The bars no longer say then on which side each body belongs.
    /// </summary>
    private const double DeepInside = 0.5;

    /// <summary>Two places on a bar that are closer to each other than this part of its radius count as one.</summary>
    private const double SamePlace = 0.01;

    private readonly List<BodyPairGrip> grips = [];

    /// <summary>The first grip of the two bars that are looked at now.</summary>
    private int firstGripOfBars;

    public BodyMove First { get; private set; } = null!;

    public BodyMove Second { get; private set; } = null!;

    public int GripCount => grips.Count;

    /// <summary>Uses this pair for two bodies.</summary>
    public void Begin(BodyMove first, BodyMove second)
    {
        First = first;
        Second = second;
        grips.Clear();
    }

    /// <summary>Finds every place where the two can touch in this small move. Both must have begun it.</summary>
    public void FindGrips(in BodyRules rules)
    {
        grips.Clear();
        double reach = First.Reach + Second.Reach;
        double farthest = First.Body.OuterRadius + Second.Body.OuterRadius + reach;

        if ((First.Body.ExactPosition - Second.Body.ExactPosition).LengthSquared > farthest * farthest)
        {
            return;
        }

        foreach (WorldBar firstBar in First.Bars)
        {
            foreach (WorldBar secondBar in Second.Bars)
            {
                if (!AddGrips(firstBar, secondBar, reach, rules))
                {
                    grips.Clear();
                    grips.Add(CreateGripBetweenMiddles(rules));
                    return;
                }
            }
        }
    }

    public void CalmDown()
    {
        for (int index = 0; index < grips.Count; index++)
        {
            grips[index] = grips[index].CalmDown();
        }
    }

    public void Apply()
    {
        for (int index = 0; index < grips.Count; index++)
        {
            grips[index] = grips[index].Apply(First.Body, Second.Body);
        }
    }

    /// <summary>Tells whether the two would still come inside each other.</summary>
    /// <param name="seconds">How long the move is.</param>
    /// <param name="tolerance">How far does not matter, as a part of the radius.</param>
    public bool HasOverlap(double seconds, double tolerance)
    {
        double deepest = tolerance * Math.Min(First.Body.SmallestRadius, Second.Body.SmallestRadius);

        foreach (BodyPairGrip grip in grips)
        {
            if (grip.FindOverlap(First.Body, Second.Body, seconds) > deepest)
            {
                return true;
            }
        }

        return false;
    }

    public void AddContacts()
    {
        foreach (BodyPairGrip grip in grips)
        {
            grip.AddContacts(First.Body, Second.Body);
        }
    }

    /// <summary>Moves two bodies apart that are inside each other. The lighter one gives way more. It changes no speed.</summary>
    public void AddWayOut()
    {
        double masses = First.Body.Shape.Mass + (double)Second.Body.Shape.Mass;
        PreciseVector way = PreciseVector.Zero;

        foreach (BodyPairGrip grip in grips)
        {
            double depth = -grip.Gap - PreciseVector.Dot(way, grip.Normal);

            if (grip.Gap < 0.0 && depth > 0.0)
            {
                way += grip.Normal * depth;
            }
        }

        way = way.LimitLength(LongestWayOut * Math.Min(First.Body.SmallestRadius, Second.Body.SmallestRadius));
        First.WayOutOfBodies += way * (Second.Body.Shape.Mass / masses);
        Second.WayOutOfBodies -= way * (First.Body.Shape.Mass / masses);
    }

    /// <summary>
    /// Adds the place where two bars are closest, and each end of one that lies beside the other. Bars that lie along each other touch
    /// at two places that way, and do not swing around a single one.
    /// </summary>
    /// <returns>False when the bars are so deep inside each other that no direction can be trusted.</returns>
    private bool AddGrips(in WorldBar first, in WorldBar second, double reach, in BodyRules rules)
    {
        double radii = first.Radius + second.Radius;
        (double firstShare, double secondShare) = WorldBar.FindClosest(first, second);
        PreciseVector way = first.GetPlace(firstShare) - second.GetPlace(secondShare);
        double farthest = radii + reach;

        if (way.LengthSquared > farthest * farthest)
        {
            return true;
        }

        if (way.LengthSquared < radii * radii * DeepInside * DeepInside)
        {
            return false;
        }

        firstGripOfBars = grips.Count;
        AddGrip(first, firstShare, second, secondShare, farthest, rules);

        for (int end = 0; end <= 1; end++)
        {
            double besideSecond = second.FindShare(first.GetPlace(end));
            double besideFirst = first.FindShare(second.GetPlace(end));

            if (besideSecond is > 0.0 and < 1.0)
            {
                AddGrip(first, end, second, besideSecond, farthest, rules);
            }

            if (besideFirst is > 0.0 and < 1.0)
            {
                AddGrip(first, besideFirst, second, end, farthest, rules);
            }
        }

        return true;
    }

    private void AddGrip(
        in WorldBar first, double firstShare, in WorldBar second, double secondShare, double farthest, in BodyRules rules)
    {
        PreciseVector onFirst = first.GetPlace(firstShare);
        PreciseVector onSecond = second.GetPlace(secondShare);
        PreciseVector way = onFirst - onSecond;
        double distance = way.Length;

        if (distance > farthest)
        {
            return;
        }

        PreciseVector normal = way / distance;
        double gap = distance - first.Radius - second.Radius;
        PreciseVector place = onSecond + (normal * (second.Radius + (gap / 2.0)));
        double samePlace = SamePlace * Math.Min(first.Radius, second.Radius);

        for (int index = firstGripOfBars; index < grips.Count; index++)
        {
            if (grips[index].IsAt(place, samePlace))
            {
                return;
            }
        }

        grips.Add(new BodyPairGrip(First.Body, Second.Body, place, normal, gap, rules));
    }

    /// <summary>For a body that a game put into another one: both go apart on the line between their middles.</summary>
    private BodyPairGrip CreateGripBetweenMiddles(in BodyRules rules)
    {
        PreciseVector way = First.Body.ExactPosition - Second.Body.ExactPosition;
        double distance = way.Length;

        // In the same place there is no direction between them, so the first one goes up.
        PreciseVector normal = distance > 0.0 ? way / distance : new PreciseVector(0.0, 1.0, 0.0);
        PreciseVector middle = Second.Body.ExactPosition + (way / 2.0);
        double wayOut = LongestWayOut * Math.Min(First.Body.SmallestRadius, Second.Body.SmallestRadius);
        return new BodyPairGrip(First.Body, Second.Body, middle, normal, -wayOut, rules with { BodyBounciness = 0.0 });
    }
}
