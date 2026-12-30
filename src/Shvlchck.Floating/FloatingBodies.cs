// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Graphics;
using Shvlchck.Physics;

namespace Shvlchck.Floating;

/// <summary>Lets bodies of a <see cref="PhysicsWorld"/> float on water. The water lifts them, slows them down, turns them and takes them along.</summary>
/// <remarks>
/// Call <see cref="Step(float)"/> in every step, just before the step of the world. The same steps always give the same result, and nothing here
/// makes garbage. The gravity of the world must point down, against Y.
/// </remarks>
public sealed class FloatingBodies
{
    /// <summary>What moves through water has to push some of it along, about half of what its own room could hold.</summary>
    private const float WaterThatMovesAlong = 0.5f;

    /// <summary>Something that is slower than this makes no splash when it touches the water.</summary>
    private const float SlowestSplash = 0.6f;

    private readonly PhysicsWorld world;
    private readonly Func<Vector2, WaterPoint?> findWater;
    private readonly List<Entry> entries = [];
    private readonly List<Splash> splashes = [];

    /// <param name="world">The world with the bodies.</param>
    /// <param name="findWater">
    /// Gives the water at an X and Z in the world, or null where there is none. <see cref="SeaWaves.FindPoint"/> and
    /// <see cref="River.FindPoint"/> work it out.
    /// </param>
    public FloatingBodies(PhysicsWorld world, Func<Vector2, WaterPoint?> findWater)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(findWater);
        this.world = world;
        this.findWater = findWater;
    }

    /// <summary>Gets or sets how strongly the water holds on to what is in it: which part of the difference in speed goes away each second.</summary>
    /// <remarks>With more, bodies follow the water at once and hardly bob. Fast bodies are held more strongly.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Drag
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Drag));
            field = value;
        }
    } = 1.6f;

    /// <summary>Gets what fell into the water in the last step, such as to start a ring and an effect there.</summary>
    public IReadOnlyList<Splash> Splashes => splashes;

    /// <summary>Lets a body float. It must be in the world too.</summary>
    /// <param name="body">The body.</param>
    /// <param name="shape">Where it takes up room in the water.</param>
    /// <param name="density">
    /// How heavy it is compared with the same room full of water. With 0.5, half of it is below the water, and with more than 1 it sinks. Wood
    /// has about 0.6 and a ball full of air 0.1.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the density is not an ordinary number above 0.</exception>
    /// <exception cref="ArgumentException">Thrown when the body floats already.</exception>
    public void Add(Body body, FloatShape shape, float density)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentNullException.ThrowIfNull(shape);
        NumberCheck.ThrowIfNotAboveZero(density, nameof(density));

        if (FindIndex(body) >= 0)
        {
            throw new ArgumentException("This body floats already. Remove it before adding it with another shape.", nameof(body));
        }

        entries.Add(new Entry { Body = body, Shape = shape, Density = density });
    }

    /// <summary>Lets a body no longer float. Nothing happens when it did not.</summary>
    /// <param name="body">The body.</param>
    /// <returns>Whether it floated.</returns>
    public bool Remove(Body body)
    {
        ArgumentNullException.ThrowIfNull(body);
        int index = FindIndex(body);

        if (index < 0)
        {
            return false;
        }

        entries.RemoveAt(index);
        return true;
    }

    /// <summary>Gets which part of a body was below the water in the last step, from 0 to 1. For a body that does not float, it is 0.</summary>
    /// <param name="body">The body.</param>
    public float GetShareInWater(Body body)
    {
        ArgumentNullException.ThrowIfNull(body);
        int index = FindIndex(body);
        return index < 0 ? 0f : entries[index].ShareInWater;
    }

    /// <summary>Lets the water act on all bodies. Call it once in every step, before <see cref="PhysicsWorld.Step"/>.</summary>
    /// <param name="stepSeconds">The length of the step, the same as for the world.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        splashes.Clear();

        if (stepSeconds == 0f)
        {
            return;
        }

        float gravity = world.Gravity.Length();

        foreach (ref Entry entry in CollectionsMarshal.AsSpan(entries))
        {
            Step(ref entry, gravity, stepSeconds);
        }
    }

    private void Step(ref Entry entry, float gravity, float stepSeconds)
    {
        Body body = entry.Body;
        ReadOnlySpan<FloatPart> parts = entry.Shape.Parts;
        Span<PartInWater> found = stackalloc PartInWater[parts.Length];
        float before = entry.ShareInWater;
        entry.ShareInWater = FindParts(entry, found);

        if (entry.ShareInWater <= 0f)
        {
            return;
        }

        if (before <= 0f)
        {
            NoteSplash(body, found);
        }

        // The body moves some water along, so it is as if it were heavier. It falls and rises more slowly, but rests at the same height.
        float mass = body.Shape.Mass;
        float fullMass = mass / entry.Density;
        float share = mass / (mass + (WaterThatMovesAlong * fullMass * entry.ShareInWater));
        body.Shove(new Vector3(0f, (1f - share) * mass * gravity * stepSeconds, 0f), body.Position);

        for (int index = 0; index < parts.Length; index++)
        {
            if (found[index].Share > 0f)
            {
                float part = parts[index].Volume / entry.Shape.Volume;
                Vector3 lift = found[index].Water.Normal * (share * fullMass * part * found[index].Share * gravity * stepSeconds);
                Vector3 drag = FindDrag(found[index], entry.Density, stepSeconds) * (mass * part);
                body.Shove(lift + drag, found[index].Place);
            }
        }

        // A ball has only one part, in its middle, so nothing else would ever stop its spin.
        body.Spin *= MathF.Exp(-Drag * entry.ShareInWater / entry.Density * stepSeconds);
    }

    /// <summary>Finds how much of each part is in the water, and gives how much that is of the whole.</summary>
    private float FindParts(in Entry entry, Span<PartInWater> found)
    {
        ReadOnlySpan<FloatPart> parts = entry.Shape.Parts;
        float volume = 0f;

        for (int index = 0; index < parts.Length; index++)
        {
            Vector3 place = entry.Body.GetPlace(parts[index].Place);
            found[index] = default;

            if (findWater(new Vector2(place.X, place.Z)) is WaterPoint water)
            {
                float share = parts[index].FindShareInWater(water.Height - place.Y);
                found[index] = new PartInWater(place, entry.Body.GetVelocityAt(place), water, share);
                volume += share * parts[index].Volume;
            }
        }

        return volume / entry.Shape.Volume;
    }

    /// <summary>
    /// The water takes a part along. Something light follows it sooner. It never goes farther than to the speed of the water, however long a
    /// step is.
    /// </summary>
    private Vector3 FindDrag(in PartInWater part, float density, float stepSeconds)
    {
        Vector3 missing = part.Water.Velocity - part.Velocity;
        float held = 1f - MathF.Exp(-Drag * (1f + missing.Length()) * part.Share / density * stepSeconds);
        return missing * held;
    }

    private void NoteSplash(Body body, ReadOnlySpan<PartInWater> found)
    {
        foreach (ref readonly PartInWater part in found)
        {
            float speed = part.Share > 0f ? part.Water.Velocity.Y - part.Velocity.Y : 0f;

            if (speed > SlowestSplash)
            {
                splashes.Add(new Splash(body, part.Place with { Y = part.Water.Height }, speed));
                return;
            }
        }
    }

    private int FindIndex(Body body)
    {
        for (int index = 0; index < entries.Count; index++)
        {
            if (ReferenceEquals(entries[index].Body, body))
            {
                return index;
            }
        }

        return -1;
    }

    private struct Entry
    {
        public Body Body;
        public FloatShape Shape;
        public float Density;
        public float ShareInWater;
    }

    /// <summary>What a part of a body meets in a step, before the water has changed anything.</summary>
    private readonly record struct PartInWater(Vector3 Place, Vector3 Velocity, WaterPoint Water, float Share);
}

/// <summary>Something that just fell into the water.</summary>
/// <param name="Body">What it was.</param>
/// <param name="Place">Where it touched the surface.</param>
/// <param name="Speed">How fast it came down on the water, in units each second.</param>
public readonly record struct Splash(Body Body, Vector3 Place, float Speed);
