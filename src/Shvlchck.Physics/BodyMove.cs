// 261226_code
// 261226_documentation
namespace Shvlchck.Physics;

/// <summary>What one body does in one small move. It is used again for every move, so that nothing has to be made anew.</summary>
/// <remarks>
/// Every surface shoves a ball of the body just enough that it cannot get inside, and then grips it. What one of them does can
/// disturb another one, so this is repeated until nothing changes any more. Whatever happens, the body never gets energy from it.
/// </remarks>
internal sealed class BodyMove(Body body)
{
    private const int MostRounds = 40;

    /// <summary>A round that changes no speed by more than this, in units per second, is the last one.</summary>
    private const double SmallestChange = 1e-9;

    /// <summary>A hit can turn a body faster than it was. Surfaces are looked for this much farther away than it can move.</summary>
    private const double ExtraReach = 2.0;

    /// <summary>Surfaces are always looked for a little farther away than the body can move, as a part of the radius.</summary>
    private const double LeastReach = 0.02;

    /// <summary>A ball that would come farther inside something, as a part of its radius, has not found a way out.</summary>
    private const double DeepestOverlap = 0.0002;

    private readonly List<NearPoint> nearPoints = [];
    private readonly List<BodyGrip> grips = [];

    public Body Body { get; } = body;

    /// <summary>The highest speed that a ball of the body can have now.</summary>
    public double GetFastestBallSpeed()
    {
        return Body.ExactVelocity.Length + (Body.ExactSpin.Length * Body.FarthestBall);
    }

    /// <summary>Slows the body down when a game or gravity made it too fast.</summary>
    public void LimitSpeed()
    {
        Body.ExactVelocity = Body.ExactVelocity.LimitLength(Body.HighestSpeed);

        // The radius counts too, so that a body with a single ball in the middle has a limit.
        Body.ExactSpin = Body.ExactSpin.LimitLength(Body.HighestSpeed / (Body.FarthestBall + Body.SmallestRadius));
    }

    /// <summary>Moves the body a small part of a step.</summary>
    /// <param name="surfaces">All fixed surfaces.</param>
    /// <param name="finder">Finds the places on them.</param>
    /// <param name="gravity">How strongly everything falls, and in which direction.</param>
    /// <param name="seconds">How long the move is.</param>
    /// <param name="slowestBounce">The slowest hit that makes the body bounce.</param>
    public void Move(List<Surface> surfaces, NearPointFinder finder, PreciseVector gravity, double seconds, double slowestBounce)
    {
        double energyBefore = Body.Energy;
        PreciseVector pull = gravity * seconds;
        Body.ExactVelocity += pull;
        LimitSpeed();

        double reach = (GetFastestBallSpeed() * seconds * ExtraReach) + (Body.SmallestRadius * LeastReach);
        FindGrips(surfaces, finder, reach, seconds, slowestBounce);

        if (grips.Count == 0)
        {
            Body.Move(seconds, PreciseVector.Zero);
            return;
        }

        Solve(energyBefore, pull, reach, seconds);
        AddContacts();
        Body.Move(seconds, FindWayOut());
    }

    private void FindGrips(List<Surface> surfaces, NearPointFinder finder, double reach, double seconds, double slowestBounce)
    {
        grips.Clear();

        // The number of balls never changes, and going through a list by its interface would make garbage.
        for (int index = 0; index < Body.Shape.Balls.Count; index++)
        {
            BodyBall ball = Body.Shape.Balls[index];
            PreciseVector center = Body.ExactPosition + Body.ExactRotation.Rotate(PreciseVector.From(ball.Position));
            nearPoints.Clear();

            foreach (Surface surface in surfaces)
            {
                finder.Find(surface, center, ball.Radius, reach, nearPoints);
            }

            if (surfaces.Count > 1)
            {
                NearPointFinder.RemoveCovered(nearPoints, ball.Radius, seconds);
            }

            foreach (NearPoint point in nearPoints)
            {
                grips.Add(new BodyGrip(Body, point, seconds, slowestBounce));
            }
        }
    }

    private void Solve(double energyBefore, PreciseVector pull, double reach, double seconds)
    {
        PreciseVector velocity = Body.ExactVelocity;
        PreciseVector spin = Body.ExactSpin;
        PlayRounds();

        if (FindDeepestOverlap(seconds) > DeepestOverlap * Body.SmallestRadius)
        {
            // Bounces and friction against each other in a narrow place may have no solution. Without them there nearly always is one.
            Body.ExactVelocity = velocity;
            Body.ExactSpin = spin;

            for (int index = 0; index < grips.Count; index++)
            {
                grips[index] = grips[index].CalmDown();
            }

            PlayRounds();
        }

        LimitEnergy(energyBefore, pull);
        LimitWay(reach, seconds);
    }

    private void PlayRounds()
    {
        double change = double.PositiveInfinity;

        for (int round = 0; round < MostRounds && change > SmallestChange; round++)
        {
            PreciseVector velocity = Body.ExactVelocity;
            PreciseVector spin = Body.ExactSpin;

            for (int index = 0; index < grips.Count; index++)
            {
                grips[index] = grips[index].Apply(Body);
            }

            change = (Body.ExactVelocity - velocity).Length + ((Body.ExactSpin - spin).Length * Body.FarthestBall);
        }
    }

    /// <summary>
    /// The body must not have more energy than before, except for what gravity really gives it on its way. Slowed down by a factor
    /// f, it has the energy f * f * energy and gets f * received, so the largest f is the solution of a quadratic equation.
    /// </summary>
    private void LimitEnergy(double energyBefore, PreciseVector pull)
    {
        double energy = Body.Energy;
        double received = PreciseVector.Dot(pull, Body.ExactVelocity) * Body.Shape.Mass;

        if (energy > energyBefore + received)
        {
            SlowDown((received + Math.Sqrt((received * received) + (4.0 * energy * energyBefore))) / (2.0 * energy));
        }
    }

    /// <summary>
    /// Nothing may go farther than surfaces were looked for, and no ball may end inside one. A body for which there was no other
    /// way is slowed down until both are true, which never makes anything worse.
    /// </summary>
    private void LimitWay(double reach, double seconds)
    {
        double way = GetFastestBallSpeed() * seconds;

        if (way > reach)
        {
            SlowDown(reach / way);
        }

        double tolerance = DeepestOverlap * Body.SmallestRadius;

        foreach (BodyGrip grip in grips)
        {
            double overlap = grip.FindOverlap(Body, seconds);

            if (overlap > tolerance)
            {
                double free = Math.Max(grip.Gap, 0.0) + tolerance;
                SlowDown(free / (free - tolerance + overlap));
            }
        }
    }

    private void SlowDown(double factor)
    {
        Body.ExactVelocity *= factor;
        Body.ExactSpin *= factor;
    }

    private double FindDeepestOverlap(double seconds)
    {
        double deepest = 0.0;

        foreach (BodyGrip grip in grips)
        {
            deepest = Math.Max(deepest, grip.FindOverlap(Body, seconds));
        }

        return deepest;
    }

    /// <summary>
    /// Finds the way out of every surface that a ball is inside of. That happens because a ball that turns with the body moves
    /// on a curve, and is far less than anyone can see. It changes the place but not the speed.
    /// </summary>
    private PreciseVector FindWayOut()
    {
        PreciseVector way = PreciseVector.Zero;

        foreach (BodyGrip grip in grips)
        {
            double depth = -grip.Gap - PreciseVector.Dot(way, grip.Normal);

            if (grip.Gap < 0.0 && depth > 0.0)
            {
                way += grip.Normal * depth;
            }
        }

        return way;
    }

    private void AddContacts()
    {
        foreach (BodyGrip grip in grips)
        {
            if (grip.Strength > 0.0)
            {
                Body.AddContact(grip.ToContact(Body.Shape.Mass));
            }
        }
    }
}
