// 261226_code
// 261226_documentation
namespace Shvlchck.Physics;

/// <summary>How a place on a surface holds one ball of a body in one small move.</summary>
internal readonly record struct BodyGrip
{
    private readonly NearPoint point;

    /// <summary>The place, seen from the middle of the body.</summary>
    private readonly PreciseVector lever;

    private readonly double massAlongNormal;

    public BodyGrip(Body body, in NearPoint point, double seconds, double slowestBounce)
    {
        this.point = point;
        lever = point.Place - body.ExactPosition;
        massAlongNormal = body.GetMassAt(lever, point.Normal);
        Friction = (double)point.Material.Friction * body.Shape.Roughness;

        double speed = PreciseVector.Dot(body.GetVelocityAt(lever), point.Normal);
        double speedToTouch = -Math.Max(point.Gap, 0.0) / seconds;
        bool bounces = speed < -slowestBounce && speed < speedToTouch;
        LowestSpeed = bounces
            ? Math.Max(-speed * point.Material.Bounciness * body.Shape.Springiness, speedToTouch)
            : speedToTouch;
    }

    /// <summary>The direction from the surface to the ball.</summary>
    public PreciseVector Normal => point.Normal;

    /// <summary>How far the ball is from the surface. Below 0, it is a little inside.</summary>
    public double Gap => point.Gap;

    /// <summary>What the surface has shoved the ball away so far.</summary>
    public double Strength { get; private init; }

    /// <summary>The speed away from the surface that the ball must have at least. It is below 0 while there is still a gap.</summary>
    private double LowestSpeed { get; init; }

    private double Friction { get; init; }

    /// <summary>What the surface has shoved sideways so far.</summary>
    private PreciseVector SideShove { get; init; }

    /// <summary>Takes away the bounce, the friction and everything that was shoved so far.</summary>
    public BodyGrip CalmDown()
    {
        return this with { LowestSpeed = Math.Min(LowestSpeed, 0.0), Friction = 0.0, Strength = 0.0, SideShove = PreciseVector.Zero };
    }

    /// <summary>Shoves the body until this place holds it. It can also take back what it shoved before, but it never pulls.</summary>
    /// <returns>The grip with what it has shoved now.</returns>
    public BodyGrip Apply(Body body)
    {
        double speed = PreciseVector.Dot(body.GetVelocityAt(lever), point.Normal);
        double strength = Math.Max(Strength + ((LowestSpeed - speed) * massAlongNormal), 0.0);
        body.Shove(point.Normal * (strength - Strength), lever);

        if (Friction == 0.0)
        {
            return this with { Strength = strength };
        }

        PreciseVector sliding = body.GetVelocityAt(lever).RemoveAlong(point.Normal);
        double slidingSpeed = sliding.Length;
        PreciseVector newSideShove = SideShove;

        if (slidingSpeed > 0.0)
        {
            newSideShove -= sliding * body.GetMassAt(lever, sliding / slidingSpeed);
        }

        newSideShove = newSideShove.LimitLength(strength * Friction);
        body.Shove(newSideShove - SideShove, lever);
        return this with { Strength = strength, SideShove = newSideShove };
    }

    /// <summary>How far the ball would come inside the surface, beyond where it already is.</summary>
    public double FindOverlap(Body body, double seconds)
    {
        double speed = PreciseVector.Dot(body.GetVelocityAt(lever), point.Normal);
        return (-speed * seconds) - Math.Max(point.Gap, 0.0);
    }

    public Contact ToContact(double mass)
    {
        return new Contact(
            point.Place.ToVector3(),
            point.Normal.ToVector3(),
            (float)(Strength / mass),
            point.Surface,
            MovingSurface: null,
            OtherBall: null);
    }
}
