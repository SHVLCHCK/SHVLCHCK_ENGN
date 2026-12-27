// 261227_code
// 261227_documentation
namespace Shvlchck.Physics;

/// <summary>How two bodies hold each other at one place in one small move. What the one gets, the other one loses.</summary>
internal readonly record struct BodyPairGrip
{
    private readonly PreciseVector place;
    private readonly PreciseVector firstLever;
    private readonly PreciseVector secondLever;
    private readonly double massAlongNormal;

    /// <param name="first">The one body.</param>
    /// <param name="second">The other one.</param>
    /// <param name="place">Where they touch, or will touch.</param>
    /// <param name="normal">The direction from the second body to the first one. Its length is 1.</param>
    /// <param name="gap">How far they are from each other there. Below 0, they are a little inside each other.</param>
    /// <param name="rules">How they bounce and grip.</param>
    public BodyPairGrip(Body first, Body second, PreciseVector place, PreciseVector normal, double gap, in BodyRules rules)
    {
        this.place = place;
        Normal = normal;
        Gap = gap;
        firstLever = place - first.ExactPosition;
        secondLever = place - second.ExactPosition;
        massAlongNormal = GetMassTogether(first, second, normal);
        Friction = rules.BodyFriction;

        double speed = PreciseVector.Dot(GetSpeedBetween(first, second), normal);
        double speedToTouch = -Math.Max(gap, 0.0) / rules.Seconds;
        bool bounces = speed < -rules.SlowestBounce && speed < speedToTouch;
        LowestSpeed = bounces ? Math.Max(-speed * rules.BodyBounciness, speedToTouch) : speedToTouch;
    }

    /// <summary>The direction from the second body to the first one.</summary>
    public PreciseVector Normal { get; }

    public double Gap { get; }

    /// <summary>What the two have shoved each other apart so far.</summary>
    public double Strength { get; private init; }

    /// <summary>The speed apart from each other that they must have at least. It is below 0 while there is still a gap.</summary>
    private double LowestSpeed { get; init; }

    private double Friction { get; init; }

    /// <summary>What the first one was shoved sideways so far.</summary>
    private PreciseVector SideShove { get; init; }

    /// <summary>Takes away the bounce, the friction and everything that was shoved so far.</summary>
    public BodyPairGrip CalmDown()
    {
        return this with { LowestSpeed = Math.Min(LowestSpeed, 0.0), Friction = 0.0, Strength = 0.0, SideShove = PreciseVector.Zero };
    }

    /// <summary>Shoves both bodies until this place holds them apart. It can take back what it shoved before, but it never pulls.</summary>
    /// <returns>The grip with what it has shoved now.</returns>
    public BodyPairGrip Apply(Body first, Body second)
    {
        double speed = PreciseVector.Dot(GetSpeedBetween(first, second), Normal);
        double strength = Math.Max(Strength + ((LowestSpeed - speed) * massAlongNormal), 0.0);
        ShoveBoth(first, second, Normal * (strength - Strength));

        if (Friction == 0.0)
        {
            return this with { Strength = strength };
        }

        PreciseVector sliding = GetSpeedBetween(first, second).RemoveAlong(Normal);
        double slidingSpeed = sliding.Length;
        PreciseVector newSideShove = SideShove;

        if (slidingSpeed > 0.0)
        {
            newSideShove -= sliding * GetMassTogether(first, second, sliding / slidingSpeed);
        }

        newSideShove = newSideShove.LimitLength(strength * Friction);
        ShoveBoth(first, second, newSideShove - SideShove);
        return this with { Strength = strength, SideShove = newSideShove };
    }

    /// <summary>Tells whether this grip is at a place, or closer to it than a distance.</summary>
    public bool IsAt(PreciseVector otherPlace, double distance)
    {
        return (place - otherPlace).LengthSquared < distance * distance;
    }

    /// <summary>How far the two would come inside each other, beyond where they already are.</summary>
    public double FindOverlap(Body first, Body second, double seconds)
    {
        double speed = PreciseVector.Dot(GetSpeedBetween(first, second), Normal);
        return (-speed * seconds) - Math.Max(Gap, 0.0);
    }

    public void AddContacts(Body first, Body second)
    {
        if (Strength > 0.0)
        {
            first.AddContact(CreateContact(Normal, first, second));
            second.AddContact(CreateContact(-Normal, second, first));
        }
    }

    private Contact CreateContact(PreciseVector direction, Body body, Body other)
    {
        return new Contact(
            place.ToVector3(),
            direction.ToVector3(),
            (float)(Strength / body.Shape.Mass),
            Surface: null,
            MovingSurface: null,
            OtherBall: null,
            OtherBody: other);
    }

    private void ShoveBoth(Body first, Body second, PreciseVector shove)
    {
        first.Shove(shove, firstLever);
        second.Shove(-shove, secondLever);
    }

    /// <summary>How the first body moves at this place, as the second one sees it.</summary>
    private PreciseVector GetSpeedBetween(Body first, Body second)
    {
        return first.GetVelocityAt(firstLever) - second.GetVelocityAt(secondLever);
    }

    /// <summary>How heavy the two are for a shove between them. It is less than the lighter one, because both give way.</summary>
    private double GetMassTogether(Body first, Body second, PreciseVector direction)
    {
        return 1.0 / ((1.0 / first.GetMassAt(firstLever, direction)) + (1.0 / second.GetMassAt(secondLever, direction)));
    }
}
