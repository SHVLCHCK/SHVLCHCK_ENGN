// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Particles;

/// <summary>What a <see cref="Particle"/> does besides flying and falling: bounce, circle, follow the wind or burst. Each can be left out.</summary>
public readonly record struct ParticleHabits
{
    /// <summary>Gets how much of its speed it keeps when it hits <see cref="Particle.Ground"/>, from 0 for staying there to 1.</summary>
    public float Bounce { get; init; }

    /// <summary>Gets the point that <see cref="Circling"/> and <see cref="Pull"/> are about.</summary>
    public Vector3 Center { get; init; }

    /// <summary>Gets the axis around which it circles. Its length is how fast, in radians each second.</summary>
    public Vector3 Circling { get; init; }

    /// <summary>Gets how fast its circle gets wider while it circles, in units each second. Below 0, it gets narrower and ends at the axis.</summary>
    public float CircleWidening { get; init; }

    /// <summary>Gets how much faster it flies toward the center each second, in units each second. Below 0, it is pushed away.</summary>
    public float Pull { get; init; }

    /// <summary>
    /// Gets how much of the wind of its cloud takes it along: 0 for none and 1 for all of it. More than 1 pushes it harder, and below 0
    /// blows it the other way. See <see cref="ParticleCloud.UseWind(Vector3, float)"/>.
    /// </summary>
    public float WindShare { get; init; }

    /// <summary>Gets what it bursts into, or null. <see cref="ParticleMaker.Step"/> does it.</summary>
    public ParticleBurst? Burst { get; init; }

    /// <summary>Gets after how many seconds it bursts, or null for when its time is over.</summary>
    public float? BurstAfter { get; init; }

    /// <summary>Gives the speed after a pull of one step.</summary>
    internal Vector3 PullOn(Vector3 velocity, Vector3 position, float seconds)
    {
        const float NearestSquaredDistance = 1e-6f;
        Vector3 way = Center - position;

        return Pull == 0f || way.LengthSquared() < NearestSquaredDistance
            ? velocity
            : velocity + (Vector3.Normalize(way) * (Pull * seconds));
    }

    /// <summary>Gives the place after a circle around the center went on for one step. The way there gets longer only with <see cref="CircleWidening"/>.</summary>
    internal Vector3 CircleOn(Vector3 position, float seconds)
    {
        float speed = Circling.Length();

        if (speed == 0f)
        {
            return position;
        }

        Vector3 axis = Circling / speed;
        Vector3 way = CircleWidening == 0f ? position - Center : Widen(position - Center, axis, seconds);
        return Center + Vector3.Transform(way, Quaternion.CreateFromAxisAngle(axis, speed * seconds));
    }

    /// <summary>Moves a way from the center away from the axis, and leaves its height along the axis as it is.</summary>
    private Vector3 Widen(Vector3 way, Vector3 axis, float seconds)
    {
        Vector3 along = axis * Vector3.Dot(way, axis);
        Vector3 aside = way - along;
        float radius = aside.Length();
        return radius == 0f ? way : along + (aside * (MathF.Max(radius + (CircleWidening * seconds), 0f) / radius));
    }

    internal void ThrowIfWrong()
    {
        NumberCheck.ThrowIfNotPart(Bounce, nameof(Bounce));
        NumberCheck.ThrowIfNotFinite(Center, nameof(Center));
        NumberCheck.ThrowIfNotFinite(Circling, nameof(Circling));
        NumberCheck.ThrowIfNotFinite(CircleWidening, nameof(CircleWidening));
        NumberCheck.ThrowIfNotFinite(Pull, nameof(Pull));
        NumberCheck.ThrowIfNotFinite(WindShare, nameof(WindShare));
        NumberCheck.ThrowIfBelowZero(BurstAfter ?? 0f, nameof(BurstAfter));
    }
}
