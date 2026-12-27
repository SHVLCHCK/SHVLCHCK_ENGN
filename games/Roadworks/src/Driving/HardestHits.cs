// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Physics;

namespace Shvlchck.Games.Roadworks.Driving;

/// <summary>What a car can hit with its body. Its wheels only roll, and hit nothing.</summary>
internal enum HitKind
{
    Car,
    Wall,
    Ground,
}

/// <summary>How hard something pushed a car.</summary>
/// <param name="Strength">How much it changed the speed of the car, in meters per second. 0 means that there was no hit.</param>
/// <param name="Push">The direction in which it pushed the car, with the length 1.</param>
internal readonly record struct Hit(float Strength, Vector3 Push);

/// <summary>
/// Keeps the hardest hit of each kind in a step of the game. The physics makes several small steps in it, and forgets what a car
/// touched in the one before.
/// </summary>
internal sealed class HardestHits
{
    /// <summary>Something that pushes the car up more than sideways is the ground.</summary>
    private const float LeastUpwardPushOfGround = 0.5f;

    private readonly Hit[] hits = new Hit[Enum.GetValues<HitKind>().Length];

    /// <summary>What all touches of each kind did together in the small step that is looked at.</summary>
    private readonly Vector3[] pushes = new Vector3[Enum.GetValues<HitKind>().Length];

    /// <summary>Gives the hardest hit of a kind in this step of the game. Its strength is 0 when there was none.</summary>
    public Hit Get(HitKind kind)
    {
        return hits[(int)kind];
    }

    /// <summary>Forgets everything. Call it at the start of each step of the game.</summary>
    public void Clear()
    {
        Array.Clear(hits);
    }

    /// <summary>Looks at what a car touched in a small step.</summary>
    /// <remarks>
    /// Something flat touches the car in several places at once, and each of them has only its part of the hit. So the pushes of a
    /// small step are added up.
    /// </remarks>
    public void Add(IReadOnlyList<Contact> contacts)
    {
        Array.Clear(pushes);

        for (int index = 0; index < contacts.Count; index++)
        {
            Contact contact = contacts[index];
            pushes[(int)GetKind(contact)] += contact.Normal * contact.Strength;
        }

        for (int kind = 0; kind < pushes.Length; kind++)
        {
            float strength = pushes[kind].Length();

            if (strength > hits[kind].Strength)
            {
                hits[kind] = new Hit(strength, pushes[kind] / strength);
            }
        }
    }

    private static HitKind GetKind(in Contact contact)
    {
        if (contact.OtherBody is not null)
        {
            return HitKind.Car;
        }

        return contact.Normal.Y >= LeastUpwardPushOfGround ? HitKind.Ground : HitKind.Wall;
    }
}
