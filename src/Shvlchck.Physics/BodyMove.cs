// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>What one body does in one small move. It is used again for every move, so that nothing has to be made anew.</summary>
/// <remarks>A <see cref="BodyGroup"/> says when, because bodies that touch each other have to be worked out together.</remarks>
internal sealed class BodyMove(Body body)
{
    /// <summary>
    /// In one small move, no ball of a body goes farther than this part of its radius. Its center can therefore never jump over a
    /// surface.
    /// </summary>
    private const double LongestMove = 1.0 / 8.0;

    /// <summary>A hit can turn a body faster than it was. Things to touch are looked for this much farther away than it can move.</summary>
    private const double ExtraReach = 2.0;

    /// <summary>Things to touch are always looked for a little farther away than the body can move, as a part of the radius.</summary>
    private const double LeastReach = 0.02;

    /// <summary>A ball that would come farther inside a surface, as a part of its radius, is slowed down.</summary>
    private const double DeepestOverlap = 0.0002;

    private readonly List<NearPoint> nearPoints = [];
    private readonly List<BodyGrip> grips = [];
    private readonly WorldBar[] bars = new WorldBar[body.BarCount];

    /// <summary>The speed that gravity adds in this move.</summary>
    private PreciseVector pull;

    // The speed before the grips did anything, to begin again.
    private PreciseVector startVelocity;
    private PreciseVector startSpin;

    private PreciseVector velocityBeforeRound;
    private PreciseVector spinBeforeRound;

    public Body Body { get; } = body;

    /// <summary>The number of the group that the body belongs to in this step.</summary>
    public int Group { get; set; }

    /// <summary>How far away things to touch were looked for. No part of the body goes farther in this move.</summary>
    public double Reach { get; private set; }

    /// <summary>Where the bars of the body are. Other bodies touch these.</summary>
    public ReadOnlySpan<WorldBar> Bars => bars;

    /// <summary>In how many places the body can touch surfaces in this move.</summary>
    public int GripCount => grips.Count;

    /// <summary>A small correction of the place for a body that is inside another one.</summary>
    public PreciseVector WayOutOfBodies { get; set; }

    /// <summary>The highest speed that a part of the body can have now, whether it touches surfaces or other bodies.</summary>
    public double GetFastestSpeed()
    {
        return Body.ExactVelocity.Length + (Body.ExactSpin.Length * Math.Max(Body.FarthestBall, Body.FarthestBarEnd));
    }

    /// <summary>Slows the body down when a game or gravity made it too fast.</summary>
    public void LimitSpeed()
    {
        Body.ExactVelocity = Body.ExactVelocity.LimitLength(Body.HighestSpeed);

        // The radius counts too, so that a body with a single ball in the middle has a limit.
        Body.ExactSpin = Body.ExactSpin.LimitLength(Body.HighestSpeed / (Body.FarthestBall + Body.SmallestRadius));
    }

    /// <summary>Finds how many small moves this body needs in a step.</summary>
    public int CountMoves(PreciseVector gravity, double seconds)
    {
        // A slow body makes a single move, so that what a game shoves against gravity in a step cancels it exactly.
        double longest = Body.SmallestRadius * LongestMove;
        double way = (GetFastestSpeed() + (gravity.Length * seconds)) * seconds;
        return (int)Math.Max(Math.Ceiling(way / longest), 1.0);
    }

    /// <summary>Lets gravity pull, and finds everything that the body can touch in this move.</summary>
    /// <param name="surfaces">All fixed surfaces.</param>
    /// <param name="finder">Finds the places on them.</param>
    /// <param name="rules">What is the same for all bodies.</param>
    /// <param name="speedFromOthers">How much faster the body can get because another one hits it.</param>
    public void Begin(List<Surface> surfaces, NearPointFinder finder, in BodyRules rules, double speedFromOthers)
    {
        pull = rules.Gravity * rules.Seconds;
        Body.ExactVelocity += pull;
        LimitSpeed();
        startVelocity = Body.ExactVelocity;
        startSpin = Body.ExactSpin;
        WayOutOfBodies = PreciseVector.Zero;
        double fastest = (GetFastestSpeed() * ExtraReach) + speedFromOthers;
        Reach = (fastest * rules.Seconds) + (Body.SmallestRadius * LeastReach);
        FindGrips(surfaces, finder, rules);
        Body.FindBars(bars);
    }

    public void BeginRound()
    {
        velocityBeforeRound = Body.ExactVelocity;
        spinBeforeRound = Body.ExactSpin;
    }

    public void ApplyGrips()
    {
        for (int index = 0; index < grips.Count; index++)
        {
            grips[index] = grips[index].Apply(Body);
        }
    }

    /// <summary>How much the round has changed the speed of the body and of its farthest ball.</summary>
    public double FindChangeInRound()
    {
        return (Body.ExactVelocity - velocityBeforeRound).Length + ((Body.ExactSpin - spinBeforeRound).Length * Body.FarthestBall);
    }

    /// <summary>Tells whether a ball would still come inside a surface.</summary>
    /// <param name="seconds">How long the move is.</param>
    /// <param name="tolerance">How far does not matter, as a part of the radius.</param>
    public bool HasOverlap(double seconds, double tolerance)
    {
        double deepest = 0.0;

        foreach (BodyGrip grip in grips)
        {
            deepest = Math.Max(deepest, grip.FindOverlap(Body, seconds));
        }

        return deepest > tolerance * Body.SmallestRadius;
    }

    /// <summary>Begins again with the speed from before the grips, and takes away their bounce and their friction.</summary>
    public void CalmDown()
    {
        Body.ExactVelocity = startVelocity;
        Body.ExactSpin = startSpin;

        for (int index = 0; index < grips.Count; index++)
        {
            grips[index] = grips[index].CalmDown();
        }
    }

    /// <summary>The energy that gravity gives the body on its way in this move.</summary>
    public double FindReceivedEnergy()
    {
        return PreciseVector.Dot(pull, Body.ExactVelocity) * Body.Shape.Mass;
    }

    /// <summary>
    /// Nothing may go farther than surfaces were looked for, and no ball may end inside one. A body for which there was no other
    /// way is slowed down until both are true. Another body may then come a little inside this one, and finds its way out again.
    /// </summary>
    public void LimitWay(double seconds)
    {
        double way = GetFastestSpeed() * seconds;

        if (way > Reach)
        {
            SlowDown(Reach / way);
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

    public void SlowDown(double factor)
    {
        Body.ExactVelocity *= factor;
        Body.ExactSpin *= factor;
    }

    public void AddContacts()
    {
        foreach (BodyGrip grip in grips)
        {
            if (grip.Strength > 0.0)
            {
                Body.AddContact(grip.ToContact(Body.Shape.Mass));
            }
        }
    }

    /// <summary>Moves the body with the speed that it has now.</summary>
    public void Finish(double seconds)
    {
        Body.Move(seconds, FindWayOut());
    }

    private void FindGrips(List<Surface> surfaces, NearPointFinder finder, in BodyRules rules)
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
                finder.Find(surface, center, ball.Radius, Reach, nearPoints);
            }

            if (surfaces.Count > 1)
            {
                NearPointFinder.RemoveCovered(nearPoints, ball.Radius, rules.Seconds);
            }

            foreach (NearPoint point in nearPoints)
            {
                grips.Add(new BodyGrip(Body, point, rules.Seconds, rules.SlowestBounce));
            }
        }
    }

    /// <summary>
    /// Finds the way out of every surface that a ball is inside of. That happens because a ball that turns with the body moves
    /// on a curve, and is far less than anyone can see. It changes the place but not the speed.
    /// </summary>
    private PreciseVector FindWayOut()
    {
        PreciseVector way = WayOutOfBodies;
        bool isPushedByBodies = way != PreciseVector.Zero;

        foreach (BodyGrip grip in grips)
        {
            double depth = -grip.Gap - PreciseVector.Dot(way, grip.Normal);

            // The way out of another body must not lead into a wall that this one does not touch yet.
            if ((grip.Gap < 0.0 || isPushedByBodies) && depth > 0.0)
            {
                way += grip.Normal * depth;
            }
        }

        return way;
    }
}
