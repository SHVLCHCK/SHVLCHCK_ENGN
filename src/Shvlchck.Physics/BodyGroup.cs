// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>Bodies that can push each other in one step, also over other bodies between them. A body on its own is a group too.</summary>
/// <remarks>
/// Every surface shoves a ball of a body just enough that it cannot get inside, and then grips it. Two bodies shove each other in the
/// same way. What one of them does can disturb another one, so this is repeated until nothing changes any more. Whatever happens, all
/// bodies together never get energy from it.
/// </remarks>
internal sealed class BodyGroup
{
    private const int MostRounds = 40;

    /// <summary>A shove has to get through a whole row of bodies, one more with each round, and back again.</summary>
    private const int MostRoundsForSeveralBodies = 80;

    /// <summary>A round that changes no speed by more than this, in units per second, is the last one.</summary>
    private const double SmallestChange = 1e-9;

    /// <summary>A body that would come farther inside something, as a part of its radius, has not found a way out.</summary>
    private const double DeepestOverlap = 0.0002;

    public List<BodyMove> Bodies { get; } = [];

    public List<BodyPair> Pairs { get; } = [];

    /// <summary>Finds how many small moves the step needs, so that no body gets too far in one of them.</summary>
    public int CountMoves(PreciseVector gravity, double seconds)
    {
        int count = 1;

        foreach (BodyMove body in Bodies)
        {
            count = Math.Max(count, body.CountMoves(gravity, seconds));
        }

        return count;
    }

    /// <summary>Moves all bodies of the group a small part of a step.</summary>
    /// <param name="surfaces">All fixed surfaces.</param>
    /// <param name="finder">Finds the places on them.</param>
    /// <param name="rules">What is the same for all bodies.</param>
    public void Move(List<Surface> surfaces, NearPointFinder finder, in BodyRules rules)
    {
        double energyBefore = GetEnergy();
        double speedFromOthers = FindSpeedFromOthers();

        foreach (BodyMove body in Bodies)
        {
            body.Begin(surfaces, finder, rules, speedFromOthers);
        }

        foreach (BodyPair pair in Pairs)
        {
            pair.FindGrips(rules);
        }

        if (TouchesSomething())
        {
            Solve(energyBefore, rules.Seconds);
        }

        foreach (BodyMove body in Bodies)
        {
            body.Finish(rules.Seconds);
        }
    }

    /// <summary>Finds how much faster any body can get in this move because another one hits it.</summary>
    private double FindSpeedFromOthers()
    {
        double fastest = 0.0;

        for (int index = 0; index < Bodies.Count && Pairs.Count > 0; index++)
        {
            fastest = Math.Max(fastest, Bodies[index].GetFastestSpeed());
        }

        return fastest * BodyGroups.FastestAfterHit;
    }

    private bool TouchesSomething()
    {
        foreach (BodyMove body in Bodies)
        {
            if (body.GripCount > 0)
            {
                return true;
            }
        }

        foreach (BodyPair pair in Pairs)
        {
            if (pair.GripCount > 0)
            {
                return true;
            }
        }

        return false;
    }

    private void Solve(double energyBefore, double seconds)
    {
        PlayRounds();

        if (HasOverlap(seconds))
        {
            // Bounces and friction against each other in a narrow place may have no solution. Without them there nearly always is one.
            CalmDown();
            PlayRounds();
        }

        LimitEnergy(energyBefore);

        foreach (BodyMove body in Bodies)
        {
            body.LimitWay(seconds);
            body.AddContacts();
        }

        foreach (BodyPair pair in Pairs)
        {
            pair.AddContacts();
            pair.AddWayOut();
        }
    }

    private void PlayRounds()
    {
        int mostRounds = Pairs.Count == 0 ? MostRounds : MostRoundsForSeveralBodies;
        double change = double.PositiveInfinity;

        for (int round = 0; round < mostRounds && change > SmallestChange; round++)
        {
            foreach (BodyMove body in Bodies)
            {
                body.BeginRound();
                body.ApplyGrips();
            }

            foreach (BodyPair pair in Pairs)
            {
                pair.Apply();
            }

            change = 0.0;

            foreach (BodyMove body in Bodies)
            {
                change = Math.Max(change, body.FindChangeInRound());
            }
        }
    }

    private bool HasOverlap(double seconds)
    {
        foreach (BodyMove body in Bodies)
        {
            if (body.HasOverlap(seconds, DeepestOverlap))
            {
                return true;
            }
        }

        foreach (BodyPair pair in Pairs)
        {
            if (pair.HasOverlap(seconds, DeepestOverlap))
            {
                return true;
            }
        }

        return false;
    }

    private void CalmDown()
    {
        foreach (BodyMove body in Bodies)
        {
            body.CalmDown();
        }

        foreach (BodyPair pair in Pairs)
        {
            pair.CalmDown();
        }
    }

    /// <summary>
    /// All bodies together must not have more energy than before, except for what gravity really gives them on their way. Slowed down by
    /// a factor f, they have the energy f * f * energy and get f * received, so the largest f is the solution of a quadratic equation.
    /// </summary>
    private void LimitEnergy(double energyBefore)
    {
        double energy = GetEnergy();
        double received = 0.0;

        foreach (BodyMove body in Bodies)
        {
            received += body.FindReceivedEnergy();
        }

        if (energy > energyBefore + received)
        {
            double factor = (received + Math.Sqrt((received * received) + (4.0 * energy * energyBefore))) / (2.0 * energy);

            foreach (BodyMove body in Bodies)
            {
                body.SlowDown(factor);
            }
        }
    }

    private double GetEnergy()
    {
        double energy = 0.0;

        foreach (BodyMove body in Bodies)
        {
            energy += body.Body.Energy;
        }

        return energy;
    }
}
